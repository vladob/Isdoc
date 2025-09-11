using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;
using Microsoft.Data.SqlClient;
using System.Data;

namespace Isdoc.Import.Core;

public sealed class Importer
{
    public event Action<string>? OnLog;

    public async Task<ImportSummary> ImportFolderAsync(ImportOptions opt, CancellationToken ct = default)
    {
        var files = Directory.EnumerateFiles(opt.Folder, "*.*", SearchOption.TopDirectoryOnly)
                             .Where(f => f.EndsWith(".xml", StringComparison.OrdinalIgnoreCase)
                                      || f.EndsWith(".isdoc", StringComparison.OrdinalIgnoreCase)
                                      || f.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
                             .ToList();

        Log($"Found {files.Count} file(s).");
        int ok = 0, skipped = 0, failed = 0;

        await using var conn = new SqlConnection(opt.ConnectionString);
        await conn.OpenAsync(ct);

        foreach (var path in files)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                byte[]? xmlBytes = path.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)
                    ? PdfIsdocExtractor.TryExtract(path)
                    : await File.ReadAllBytesAsync(path, ct);

                if (xmlBytes == null || xmlBytes.Length == 0)
                {
                    Log($"[SKIP] {Path.GetFileName(path)} (no embedded ISDOC).");
                    skipped++;
                    continue;
                }

                string xmlText = DetectAndDecode(xmlBytes);
                var xdoc = XDocument.Parse(xmlText, LoadOptions.PreserveWhitespace);
                byte[] fileSha = SHA256.HashData(Encoding.UTF8.GetBytes(xmlText));

                await using var tx = (SqlTransaction)await conn.BeginTransactionAsync(ct);
                try
                {
                    _ = await UpsertRawAsync(conn, tx, xdoc, path, fileSha, opt.LoadedBy, ct);

                    var parsed = IsdocParser.Parse(xdoc);
                    int documentId = await UpsertDocumentAsync(conn, tx, parsed, path, fileSha, opt.LoadedBy, ct);

                    // Link parties (dedup by snapshot hash)
                    foreach (var (role, party) in parsed.Parties)
                    {
                        int pid = await UpsertPartyByShaAsync(conn, tx, party, opt.LoadedBy, ct);
                        await LinkDocumentPartyAsync(conn, tx, documentId, pid, role, ct);
                    }

                    // Persist CINs on the document (from parsed roles)
                    string? issuerCin = parsed.Parties.TryGetValue("AccountingSupplierParty", out var sup) ? sup.CompanyCin : null;
                    string? customerCin = parsed.Parties.TryGetValue("AccountingCustomerParty", out var cust) ? cust.CompanyCin : null;
                    await UpdateDocumentCINsAsync(conn, tx, documentId, issuerCin, customerCin, ct);

                    // Recreate children
                    await ExecNonQueryAsync(conn, tx, "DELETE FROM [isdoc].[Lines] WHERE [DocumentId]=@d", ct, ("@d", documentId));
                    await ExecNonQueryAsync(conn, tx, "DELETE FROM [isdoc].[Taxes] WHERE [DocumentId]=@d", ct, ("@d", documentId));
                    await ExecNonQueryAsync(conn, tx, "DELETE FROM [isdoc].[Payments] WHERE [DocumentId]=@d", ct, ("@d", documentId));
                    await ExecNonQueryAsync(conn, tx, "DELETE FROM [isdoc].[LegalMonetaryTotal] WHERE [DocumentId]=@d", ct, ("@d", documentId));

                    // Lines
                    foreach (var line in parsed.Lines)
                        await InsertLineAsync(conn, tx, documentId, line, ct);

                    // Taxes
                    foreach (var tax in parsed.Taxes)
                        await InsertTaxAsync(conn, tx, documentId, tax, ct);

                    // Payments
                    foreach (var pay in parsed.Payments)
                        await InsertPaymentAsync(conn, tx, documentId, parsed, pay, ct);

                    // LegalMonetaryTotal (single row)
                    await InsertLegalMonetaryTotalAsync(conn, tx, documentId, parsed.LegalMonetaryTotal, ct);

                    await tx.CommitAsync(ct);
                    Log($"[OK] {Path.GetFileName(path)} (UUID: {parsed.Uuid ?? "n/a"})");
                    ok++;
                }
                catch (Exception exTx)
                {
                    await tx.RollbackAsync(ct);
                    throw new InvalidOperationException($"DB import failed: {exTx.Message}", exTx);
                }
            }
            catch (Exception ex)
            {
                Log($"[ERR] {Path.GetFileName(path)} -> {ex.Message}");
                failed++;
            }
        }

        Log($"Done. OK={ok}, Skipped={skipped}, Failed={failed}");
        return new ImportSummary(ok, skipped, failed);
    }

    // ---- Helpers ----
    private void Log(string msg) => OnLog?.Invoke(msg);

    private static string DetectAndDecode(byte[] bytes)
    {
        if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
            return Encoding.UTF8.GetString(bytes);

        try { return Encoding.UTF8.GetString(bytes); }
        catch { return Encoding.GetEncoding(1250).GetString(bytes); }
    }

    // Staging upsert (schema: isdoc_staging.IsdocRaw)
    private static async Task<int> UpsertRawAsync(SqlConnection conn, SqlTransaction tx, XDocument xdoc, string path, byte[] sha, int loadedBy, CancellationToken ct)
    {
        string? uuid = IsdocParser.GetSingle(xdoc.Root, "UUID");
        string? profile = IsdocParser.GetSingle(xdoc.Root, "ProfileID");
        string? version = IsdocParser.GetSingle(xdoc.Root, "Attribute:version") ?? IsdocParser.GetSingle(xdoc.Root, "Version");

        using var cmd = new SqlCommand(@"
IF NOT EXISTS (SELECT 1 FROM [isdoc_staging].[IsdocRaw] WHERE [Sha256]=@Sha)
BEGIN
  INSERT INTO [isdoc_staging].[IsdocRaw]
    ([Uuid],[ProfileId],[Version],[SourceFileName],[SourceFolderPath],[Sha256],[RawXml],[LoadedBy])
  VALUES (@Uuid,@Profile,@Version,@Name,@Folder,@Sha,@Raw,@By);
  SELECT SCOPE_IDENTITY();
END
ELSE
BEGIN
  SELECT CAST([Id] AS INT) FROM [isdoc_staging].[IsdocRaw] WHERE [Sha256]=@Sha;
END
", conn, tx);
        cmd.Parameters.AddWithValue("@Uuid", (object?)uuid ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Profile", (object?)profile ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Version", (object?)version ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Name", Path.GetFileName(path));
        cmd.Parameters.AddWithValue("@Folder", Path.GetDirectoryName(path) ?? "");
        cmd.Parameters.Add("@Sha", SqlDbType.VarBinary, 32).Value = sha;
        cmd.Parameters.Add("@Raw", SqlDbType.Xml).Value = xdoc.ToString(SaveOptions.DisableFormatting);
        cmd.Parameters.AddWithValue("@By", loadedBy);
        var o = await cmd.ExecuteScalarAsync(ct);
        return Convert.ToInt32(o);
    }

    // Documents upsert (same as before; IssuerCIN/CustomerCIN set later)
    private static async Task<int> UpsertDocumentAsync(SqlConnection conn, SqlTransaction tx, ParsedInvoice p, string path, byte[] sha, int by, CancellationToken ct)
    {
        using (var check = new SqlCommand("SELECT [Id] FROM [isdoc].[Documents] WHERE [Uuid]=@u", conn, tx))
        {
            check.Parameters.AddWithValue("@u", p.Uuid ?? (object)DBNull.Value);
            var existing = await check.ExecuteScalarAsync(ct);
            if (existing != null) return Convert.ToInt32(existing);
        }

        var sql = @"
INSERT INTO [isdoc].[Documents](
  [Uuid],[DocumentType],[DocumentId],[IssuingSystem],[IssueDate],[TaxPointDate],[LocalCurrencyCode],
  [CurrRate],[RefCurrRate],
  [LegalMonetaryTotal_TaxExclusiveAmount],[LegalMonetaryTotal_TaxInclusiveAmount],[LegalMonetaryTotal_PayableAmount],
  [PaidAmount],[PaymentMeansCode],[Profile],[Version],[SourceFileName],[SourceFolderPath],[Sha256],[ModifiedBy]
) VALUES (
  @Uuid,@DocumentType,@DocumentId,@IssuingSystem,@IssueDate,@TaxPointDate,@Currency,
  @CurrRate,@RefCurrRate,
  @Net,@Gross,@Payable,
  @Paid,@PayCode,@Profile,@Version,@Name,@Folder,@Sha,@By
);
SELECT SCOPE_IDENTITY();";
        using var cmd = new SqlCommand(sql, conn, tx);
        cmd.Parameters.AddWithValue("@Uuid", p.Uuid ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@DocumentType", p.DocumentType ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@DocumentId", p.DocumentId ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@IssuingSystem", p.IssuingSystem ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@IssueDate", (object?)p.IssueDate ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@TaxPointDate", (object?)p.TaxPointDate ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Currency", p.Currency ?? (object)DBNull.Value);

        var pCurr = cmd.Parameters.Add("@CurrRate", SqlDbType.Decimal); pCurr.Precision = 19; pCurr.Scale = 8; pCurr.Value = (object?)p.CurrRate ?? DBNull.Value;
        var pRef = cmd.Parameters.Add("@RefCurrRate", SqlDbType.Decimal); pRef.Precision = 19; pRef.Scale = 8; pRef.Value = (object?)p.RefCurrRate ?? DBNull.Value;

        AddMoney(cmd, "@Net", p.TaxExclusiveAmount);
        AddMoney(cmd, "@Gross", p.TaxInclusiveAmount);
        AddMoney(cmd, "@Payable", p.PayableAmount);
        AddMoney(cmd, "@Paid", p.PaidAmount);

        cmd.Parameters.AddWithValue("@PayCode", (object?)p.PaymentMeansCode ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Profile", p.ProfileId ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@Version", p.Version ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("@Name", Path.GetFileName(path));
        cmd.Parameters.AddWithValue("@Folder", Path.GetDirectoryName(path) ?? "");
        cmd.Parameters.Add("@Sha", SqlDbType.VarBinary, 32).Value = sha;
        cmd.Parameters.AddWithValue("@By", by);

        var id = await cmd.ExecuteScalarAsync(ct);
        return Convert.ToInt32(id);
    }

    private static void AddMoney(SqlCommand cmd, string name, decimal? val)
    {
        var p = cmd.Parameters.Add(name, SqlDbType.Money);
        p.Value = (object?)val ?? DBNull.Value;
    }

    // NEW: Party snapshot upsert by SHA-256 of normalized fields
    private static async Task<int> UpsertPartyByShaAsync(SqlConnection conn, SqlTransaction tx, Party p, int by, CancellationToken ct)
    {
        byte[] sha = ComputePartySha256(p);

        // Find by SHA (locks row/key to avoid race)
        using (var find = new SqlCommand(@"
SELECT TOP (1) [Id]
FROM [isdoc].[Parties] WITH (UPDLOCK, HOLDLOCK)
WHERE [Sha256] = @sha;", conn, tx))
        {
            find.Parameters.Add("@sha", SqlDbType.VarBinary, 32).Value = sha;
            var existing = await find.ExecuteScalarAsync(ct);
            if (existing != null) return Convert.ToInt32(existing);
        }

        // Insert new snapshot
        using var ins = new SqlCommand(@"
INSERT INTO [isdoc].[Parties]
 ([Name],[StreetName],[BuildingNumber],[CityName],[PostalZone],[CountryCode],[CountryName],
  [CompanyCin],[CompanyTin],[CompanyVat],[ModifiedBy],[Sha256])
VALUES (@n,@st,@bn,@cty,@pz,@cc,@cn,@cin,@tin,@vat,@by,@sha);
SELECT SCOPE_IDENTITY();
", conn, tx);

        ins.Parameters.AddWithValue("@n", (object?)p.Name ?? DBNull.Value);
        ins.Parameters.AddWithValue("@st", (object?)p.StreetName ?? DBNull.Value);
        ins.Parameters.AddWithValue("@bn", (object?)p.BuildingNumber ?? DBNull.Value);
        ins.Parameters.AddWithValue("@cty", (object?)p.CityName ?? DBNull.Value);
        ins.Parameters.AddWithValue("@pz", (object?)NormalizePostal(p.PostalZone) ?? DBNull.Value);
        ins.Parameters.AddWithValue("@cc", (object?)NormalizeUpper(p.CountryCode) ?? DBNull.Value);
        ins.Parameters.AddWithValue("@cn", (object?)p.CountryName ?? DBNull.Value);
        ins.Parameters.AddWithValue("@cin", (object?)p.CompanyCin ?? DBNull.Value);
        ins.Parameters.AddWithValue("@tin", (object?)p.CompanyTin ?? DBNull.Value);
        ins.Parameters.AddWithValue("@vat", (object?)p.CompanyVat ?? DBNull.Value);
        ins.Parameters.AddWithValue("@by", by);
        ins.Parameters.Add("@sha", SqlDbType.VarBinary, 32).Value = sha;

        int partyId = Convert.ToInt32(await ins.ExecuteScalarAsync(ct));
        return partyId;
    }

    private static async Task UpdateDocumentCINsAsync(SqlConnection conn, SqlTransaction tx, int docId, string? issuerCin, string? customerCin, CancellationToken ct)
    {
        using var cmd = new SqlCommand(@"
UPDATE [isdoc].[Documents]
SET [IssuerCIN] = @iss, [CustomerCIN] = @cust
WHERE [Id] = @id;", conn, tx);

        cmd.Parameters.AddWithValue("@iss", (object?)issuerCin ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@cust", (object?)customerCin ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@id", docId);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    // Consistent, culture-agnostic party fingerprint (matches DB content rules)
    private static byte[] ComputePartySha256(Party p)
    {
        string normalized = string.Join("|", new[]
        {
            NormalizeUpper(p.Name),
            NormalizeUpper(p.StreetName),
            NormalizeUpper(p.BuildingNumber),
            NormalizeUpper(p.CityName),
            NormalizePostal(p.PostalZone),     // spaces/NBSP removed
            NormalizeUpper(p.CountryCode),
            NormalizeUpper(p.CountryName),
            NormalizeUpper(p.CompanyCin),
            NormalizeUpper(p.CompanyTin),
            NormalizeUpper(p.CompanyVat)
        });

        return SHA256.HashData(Encoding.UTF8.GetBytes(normalized));
    }

    private static string NormalizeUpper(string? s) =>
        (s ?? string.Empty).Trim().ToUpperInvariant();

    private static string NormalizePostal(string? s)
    {
        if (string.IsNullOrEmpty(s)) return string.Empty;
        var noNbsp = s.Replace('\u00A0', ' ');
        var compact = new string(noNbsp.Where(ch => !char.IsWhiteSpace(ch)).ToArray());
        return compact.ToUpperInvariant();
    }

    private static async Task LinkDocumentPartyAsync(SqlConnection conn, SqlTransaction tx, int docId, int partyId, string role, CancellationToken ct)
    {
        using var check = new SqlCommand(@"
IF NOT EXISTS (SELECT 1 FROM [isdoc].[DocumentParties] WHERE [DocumentId]=@d AND [PartyId]=@p AND [Role]=@r)
INSERT INTO [isdoc].[DocumentParties]([DocumentId],[PartyId],[Role]) VALUES (@d,@p,@r);", conn, tx);
        check.Parameters.AddWithValue("@d", docId);
        check.Parameters.AddWithValue("@p", partyId);
        check.Parameters.AddWithValue("@r", role);
        await check.ExecuteNonQueryAsync(ct);
    }

    private static async Task InsertLineAsync(SqlConnection conn, SqlTransaction tx, int docId, Line line, CancellationToken ct)
    {
        using var cmd = new SqlCommand(@"
INSERT INTO [isdoc].[Lines](
 [DocumentId],[LineNumber],[ItemDescription],[UnitCode],[Quantity],
 [UnitPrice],[UnitPriceTaxInclusive],[LineExtensionAmount],[LineExtensionAmountTaxInclusive],[LineExtensionTaxAmount],
 [Percent],[VatCalculationMethod]
) VALUES (
 @d,@no,@desc,@uc,@qty,
 @u,@uti,@lea,@leati,@leta,
 @pct,@vcm
);", conn, tx);

        cmd.Parameters.AddWithValue("@d", docId);
        cmd.Parameters.AddWithValue("@no", (object?)line.LineNumber ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@desc", (object?)line.ItemDescription ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@uc", (object?)line.UnitCode ?? DBNull.Value);

        var pQty = cmd.Parameters.Add("@qty", SqlDbType.Decimal);
        pQty.Precision = 19; pQty.Scale = 6; pQty.Value = (object?)line.Quantity ?? DBNull.Value;

        AddMoney(cmd, "@u", line.UnitPrice);
        AddMoney(cmd, "@uti", line.UnitPriceTaxInclusive);
        AddMoney(cmd, "@lea", line.LineExtensionAmount);
        AddMoney(cmd, "@leati", line.LineExtensionAmountTaxInclusive);
        AddMoney(cmd, "@leta", line.LineExtensionTaxAmount);

        cmd.Parameters.AddWithValue("@pct", (object?)line.Percent ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@vcm", (object?)line.VatCalculationMethod ?? DBNull.Value);

        await cmd.ExecuteNonQueryAsync(ct);
    }

    private static async Task InsertTaxAsync(SqlConnection conn, SqlTransaction tx, int docId, Tax t, CancellationToken ct)
    {
        using var cmd = new SqlCommand(@"
INSERT INTO [isdoc].[Taxes](
 [DocumentId],[TaxPercent],[TaxableAmount],[TaxAmount],[TaxInclusiveAmount],
 [AlreadyClaimedTaxableAmount],[AlreadyClaimedTaxAmount],[AlreadyClaimedTaxInclusiveAmount],
 [DifferenceTaxableAmount],[DifferenceTaxAmount],[DifferenceTaxInclusiveAmount]
) VALUES (@d,@p,@ta,@t,@tia,@acta,@act,@actia,@dta,@dt,@dtia);", conn, tx);

        cmd.Parameters.AddWithValue("@d", docId);
        cmd.Parameters.AddWithValue("@p", (object?)t.TaxPercent ?? DBNull.Value);
        AddMoney(cmd, "@ta", t.TaxableAmount);
        AddMoney(cmd, "@t", t.TaxAmount);
        AddMoney(cmd, "@tia", t.TaxInclusiveAmount);

        AddMoney(cmd, "@acta", t.AlreadyClaimedTaxableAmount);
        AddMoney(cmd, "@act", t.AlreadyClaimedTaxAmount);
        AddMoney(cmd, "@actia", t.AlreadyClaimedTaxInclusiveAmount);

        AddMoney(cmd, "@dta", t.DifferenceTaxableAmount);
        AddMoney(cmd, "@dt", t.DifferenceTaxAmount);
        AddMoney(cmd, "@dtia", t.DifferenceTaxInclusiveAmount);

        await cmd.ExecuteNonQueryAsync(ct);
    }

    private static async Task InsertPaymentAsync(SqlConnection conn, SqlTransaction tx, int docId, ParsedInvoice doc, Payment pay, CancellationToken ct)
    {
        using var cmd = new SqlCommand(@"
INSERT INTO [isdoc].[Payments](
 [DocumentId],[PaidAmount],[PaymentMeansCode],
 [PaymentDueDate],[PaymentId],[BankCode],[AccountName],[IBAN],[BIC],[VariableSymbol],[ConstantSymbol]
) VALUES (@d,@paid,@code,@due,@id,@bank,@name,@iban,@bic,@vs,@ks);", conn, tx);

        cmd.Parameters.AddWithValue("@d", docId);
        AddMoney(cmd, "@paid", doc.PaidAmount);
        cmd.Parameters.AddWithValue("@code", (object?)doc.PaymentMeansCode ?? DBNull.Value);

        cmd.Parameters.AddWithValue("@due", (object?)pay.PaymentDueDate ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@id", (object?)pay.PaymentId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@bank", (object?)pay.BankCode ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@name", (object?)pay.AccountName ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@iban", (object?)pay.Iban ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@bic", (object?)pay.Bic ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@vs", (object?)pay.VariableSymbol ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@ks", (object?)pay.ConstantSymbol ?? DBNull.Value);

        await cmd.ExecuteNonQueryAsync(ct);
    }

    private static async Task InsertLegalMonetaryTotalAsync(SqlConnection conn, SqlTransaction tx, int docId, LegalMonetaryTotalData lmt, CancellationToken ct)
    {
        using var cmd = new SqlCommand(@"
INSERT INTO [isdoc].[LegalMonetaryTotal](
 [DocumentId],
 [TaxExclusiveAmount],[TaxInclusiveAmount],
 [AlreadyClaimedTaxExclusiveAmount],[AlreadyClaimedTaxInclusiveAmount],
 [DifferenceTaxExclusiveAmount],[DifferenceTaxInclusiveAmount],
 [PayableRoundingAmount],[PaidDepositsAmount],[PayableAmount]
) VALUES (
 @d,@ex,@inc,@acte,@acti,@dfe,@dfi,@round,@deposits,@payable);", conn, tx);

        cmd.Parameters.AddWithValue("@d", docId);
        AddMoney(cmd, "@ex", lmt.TaxExclusiveAmount);
        AddMoney(cmd, "@inc", lmt.TaxInclusiveAmount);
        AddMoney(cmd, "@acte", lmt.AlreadyClaimedTaxExclusiveAmount);
        AddMoney(cmd, "@acti", lmt.AlreadyClaimedTaxInclusiveAmount);
        AddMoney(cmd, "@dfe", lmt.DifferenceTaxExclusiveAmount);
        AddMoney(cmd, "@dfi", lmt.DifferenceTaxInclusiveAmount);
        AddMoney(cmd, "@round", lmt.PayableRoundingAmount);
        AddMoney(cmd, "@deposits", lmt.PaidDepositsAmount);
        AddMoney(cmd, "@payable", lmt.PayableAmount);

        await cmd.ExecuteNonQueryAsync(ct);
    }

    // Generic helper
    private static async Task ExecNonQueryAsync(SqlConnection conn, SqlTransaction tx, string sql, CancellationToken ct, params (string Name, object? Value)[] parameters)
    {
        using var cmd = new SqlCommand(sql, conn, tx);
        foreach (var (name, value) in parameters)
            cmd.Parameters.AddWithValue(name, value ?? DBNull.Value);
        await cmd.ExecuteNonQueryAsync(ct);
    }
}
