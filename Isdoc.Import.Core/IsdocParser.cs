using System.Globalization;
using System.Xml.Linq;

namespace Isdoc.Import.Core;

public static class IsdocParser
{
    public static ParsedInvoice Parse(XDocument doc)
    {
        var root = doc.Root ?? throw new InvalidOperationException("XML root missing");
        var p = new ParsedInvoice
        {
            DocumentType = GetInt(root, "DocumentType"),
            DocumentId = GetSingle(root, "ID"),
            Uuid = GetSingle(root, "UUID"),
            IssuingSystem = GetSingle(root, "IssuingSystem"),
            IssueDate = GetDate(root, "IssueDate"),
            TaxPointDate = GetDate(root, "TaxPointDate"),
            Currency = GetSingle(root, "LocalCurrencyCode"),
            ProfileId = GetSingle(root, "ProfileID"),
            Version = GetSingle(root, "Attribute:version") ?? GetSingle(root, "Version"),

            // Exchange rates
            CurrRate = GetDec(root, "CurrRate"),
            RefCurrRate = GetDec(root, "RefCurrRate"),
        };

        // LegalMonetaryTotal for both Documents (subset) and separate table (full)
        var lmt = GetFirst(root, "LegalMonetaryTotal");
        if (lmt != null)
        {
            p.TaxExclusiveAmount = p.LegalMonetaryTotal.TaxExclusiveAmount = GetDec(lmt, "TaxExclusiveAmount");
            p.TaxInclusiveAmount = p.LegalMonetaryTotal.TaxInclusiveAmount = GetDec(lmt, "TaxInclusiveAmount");
            p.PayableAmount = p.LegalMonetaryTotal.PayableAmount = GetDec(lmt, "PayableAmount");

            p.LegalMonetaryTotal.AlreadyClaimedTaxExclusiveAmount = GetDec(lmt, "AlreadyClaimedTaxExclusiveAmount");
            p.LegalMonetaryTotal.AlreadyClaimedTaxInclusiveAmount = GetDec(lmt, "AlreadyClaimedTaxInclusiveAmount");
            p.LegalMonetaryTotal.DifferenceTaxExclusiveAmount = GetDec(lmt, "DifferenceTaxExclusiveAmount");
            p.LegalMonetaryTotal.DifferenceTaxInclusiveAmount = GetDec(lmt, "DifferenceTaxInclusiveAmount");
            p.LegalMonetaryTotal.PayableRoundingAmount = GetDec(lmt, "PayableRoundingAmount");
            p.LegalMonetaryTotal.PaidDepositsAmount = GetDec(lmt, "PaidDepositsAmount");
        }

        // PaymentMeans (global)
        var paymentMeans = GetFirst(root, "PaymentMeans");
        if (paymentMeans != null)
        {
            p.PaidAmount = GetDec(paymentMeans, "PaidAmount");
            p.PaymentMeansCode = GetSingle(paymentMeans, "PaymentMeansCode");

            foreach (var pay in DescendantsLocal(paymentMeans, "Payment"))
            {
                var details = GetFirst(pay, "Details");
                p.Payments.Add(new Payment
                {
                    PaymentDueDate = GetDate(details ?? pay, "PaymentDueDate"),
                    PaymentId = GetSingle(details ?? pay, "ID"),
                    BankCode = GetSingle(details ?? pay, "BankCode"),
                    AccountName = GetSingle(details ?? pay, "Name"),
                    Iban = GetSingle(details ?? pay, "IBAN"),
                    Bic = GetSingle(details ?? pay, "BIC"),
                    VariableSymbol = GetSingle(details ?? pay, "VariableSymbol"),
                    ConstantSymbol = GetSingle(details ?? pay, "ConstantSymbol"),
                });
            }
        }

        // Parties
        foreach (var role in new[] { "AccountingSupplierParty", "SellerSupplierParty", "AccountingCustomerParty", "BuyerCustomerParty" })
        {
            var node = GetFirst(root, role);
            if (node == null) continue;
            var partyNode = GetFirst(node, "Party") ?? node;
            p.Parties[role] = ParseParty(partyNode);
        }

        // Lines
        var invoiceLines = GetFirst(root, "InvoiceLines");
        if (invoiceLines != null)
        {
            foreach (var line in DescendantsLocal(invoiceLines, "InvoiceLine"))
            {
                var q = GetFirst(line, "InvoicedQuantity");
                p.Lines.Add(new Line
                {
                    LineNumber = GetInt(line, "ID"),
                    ItemDescription = GetSingle(GetFirst(line, "Item"), "Description"),
                    UnitCode = q?.Attributes().FirstOrDefault(a => a.Name.LocalName.Equals("unitCode", StringComparison.OrdinalIgnoreCase))?.Value,
                    Quantity = GetDec(q),

                    UnitPrice = GetDec(line, "UnitPrice"),
                    UnitPriceTaxInclusive = GetDec(line, "UnitPriceTaxInclusive"),
                    LineExtensionAmount = GetDec(line, "LineExtensionAmount"),
                    LineExtensionAmountTaxInclusive = GetDec(line, "LineExtensionAmountTaxInclusive"),
                    LineExtensionTaxAmount = GetDec(line, "LineExtensionTaxAmount"),

                    Percent = GetInt(GetFirst(line, "ClassifiedTaxCategory"), "Percent"),
                    VatCalculationMethod = GetInt(GetFirst(line, "ClassifiedTaxCategory"), "VATCalculationMethod")
                });
            }
        }

        // Taxes
        var taxTotal = GetFirst(root, "TaxTotal");
        if (taxTotal != null)
        {
            foreach (var st in DescendantsLocal(taxTotal, "TaxSubTotal"))
            {
                p.Taxes.Add(new Tax
                {
                    TaxPercent = GetInt(GetFirst(st, "TaxCategory"), "Percent"),
                    TaxableAmount = GetDec(st, "TaxableAmount"),
                    TaxAmount = GetDec(st, "TaxAmount"),
                    TaxInclusiveAmount = GetDec(st, "TaxInclusiveAmount"),

                    AlreadyClaimedTaxableAmount = GetDec(st, "AlreadyClaimedTaxableAmount"),
                    AlreadyClaimedTaxAmount = GetDec(st, "AlreadyClaimedTaxAmount"),
                    AlreadyClaimedTaxInclusiveAmount = GetDec(st, "AlreadyClaimedTaxInclusiveAmount"),

                    DifferenceTaxableAmount = GetDec(st, "DifferenceTaxableAmount"),
                    DifferenceTaxAmount = GetDec(st, "DifferenceTaxAmount"),
                    DifferenceTaxInclusiveAmount = GetDec(st, "DifferenceTaxInclusiveAmount"),
                });
            }
        }

        return p;
    }

    public static Party ParseParty(XElement party)
    {
        var p = new Party
        {
            Name = GetSingle(GetFirst(party, "PartyName"), "Name"),
        };

        var addr = GetFirst(party, "PostalAddress");
        if (addr != null)
        {
            p.StreetName = GetSingle(addr, "StreetName");
            p.BuildingNumber = GetSingle(addr, "BuildingNumber");
            p.CityName = GetSingle(addr, "CityName");
            p.PostalZone = GetSingle(addr, "PostalZone");

            var country = GetFirst(addr, "Country");
            if (country != null)
            {
                p.CountryCode = GetSingle(country, "IdentificationCode");
                p.CountryName = GetSingle(country, "Name");
            }
        }

        // Flattened IDs
        var pi = GetFirst(party, "PartyIdentification");
        if (pi != null) p.CompanyCin = GetSingle(pi, "ID");

        foreach (var pts in DescendantsLocal(party, "PartyTaxScheme"))
        {
            var companyId = GetSingle(pts, "CompanyID");
            var taxScheme = GetSingle(pts, "TaxScheme");
            if (string.IsNullOrWhiteSpace(companyId) || string.IsNullOrWhiteSpace(taxScheme)) continue;

            switch (taxScheme.Trim().ToUpperInvariant())
            {
                case "VAT": p.CompanyVat = companyId; break;
                case "TIN": p.CompanyTin = companyId; break;
            }
        }

        return p;
    }

    // --- XML helpers (namespace-agnostic) ---
    public static IEnumerable<XElement> DescendantsLocal(XElement parent, string localName) =>
        parent.Descendants().Where(e => e.Name.LocalName.Equals(localName, StringComparison.OrdinalIgnoreCase));

    private static XElement? GetFirst(XElement parent, string localName) =>
        parent.Elements().FirstOrDefault(e => e.Name.LocalName.Equals(localName, StringComparison.OrdinalIgnoreCase));

    public static string? GetSingle(XElement? parent, string localName) =>
        parent?.Elements().FirstOrDefault(e => e.Name.LocalName.Equals(localName, StringComparison.OrdinalIgnoreCase))?.Value?.Trim();

    private static decimal? GetDec(XElement? parent, string localName) => TryParseDec(GetSingle(parent, localName));
    private static decimal? GetDec(XElement? element) => TryParseDec(element?.Value);

    private static decimal? TryParseDec(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) return null;
        if (decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out var d)) return d;
        if (decimal.TryParse(s, NumberStyles.Number, new CultureInfo("sk-SK"), out d)) return d;
        return null;
    }

    private static DateTime? GetDate(XElement? parent, string localName)
    {
        var s = GetSingle(parent, localName);
        if (DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var dt)) return dt.Date;
        if (DateTime.TryParse(s, new CultureInfo("sk-SK"), DateTimeStyles.AssumeLocal, out dt)) return dt.Date;
        return null;
    }

    private static int? GetInt(XElement? parent, string localName)
    {
        var s = GetSingle(parent, localName);
        if (int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v)) return v;
        return null;
    }
}
