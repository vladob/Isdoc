using Isdoc.Import.Core;
using Microsoft.Data.SqlClient;
using System;
using System.Data;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Isdoc.WinForms;

public partial class MainForm : Form
{
    private readonly string _connectionString;
    private CancellationTokenSource? _cts;
    private readonly Importer _importer = new Importer();

    public MainForm()
    {
        InitializeComponent();
        _connectionString = "Server=10.0.0.182;Database=VirtualOfficeDB;Trusted_Connection=False;User ID=vb;Password=vb;Encrypt=False;";
        _importer.OnLog += s => BeginInvoke(new Action(() => AppendLog(s)));
        this.Load += MainForm_Load;
    }

    private async void MainForm_Load(object? sender, EventArgs e)
    {
        dtFrom.Value = new DateTime(DateTime.Today.Year, DateTime.Today.Month-1, 1);
        await LoadIssuerDropdownAsync();
    }

    private void AppendLog(string s)
    {
        if (txtLog.InvokeRequired)
        {
            txtLog.Invoke(new Action<string>(AppendLog), s);
            return;
        }
        txtLog.AppendText(s + Environment.NewLine);
    }

    private void btnBrowse_Click(object sender, EventArgs e)
    {
        using var fbd = new FolderBrowserDialog();
        fbd.Description = "Select folder with ISDOC/XML/PDF files";
        if (fbd.ShowDialog(this) == DialogResult.OK)
            txtFolder.Text = fbd.SelectedPath;
    }

    private async void btnImport_Click(object sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(txtFolder.Text) || !Directory.Exists(txtFolder.Text))
        {
            MessageBox.Show(this, "Please choose a valid folder.", "Import", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        btnImport.Enabled = false;
        btnCancel.Enabled = true;
        _cts = new CancellationTokenSource();

        if (!int.TryParse(txtLoadedBy.Text.Trim(), out var loadedBy))
        {
            MessageBox.Show(this, "LoadedBy must be an integer.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            var opt = new ImportOptions(txtFolder.Text, _connectionString, loadedBy);

            var result = await _importer.ImportFolderAsync(opt, _cts.Token);
            AppendLog($"Import finished: OK={result.Ok}, Skipped={result.Skipped}, Failed={result.Failed}");
            LoadIssuerDropdownAsync();
        }
        catch (OperationCanceledException)
        {
            AppendLog("Import cancelled.");
        }
        catch (Exception ex)
        {
            AppendLog("Import error: " + ex.Message);
        }
        finally
        {
            btnImport.Enabled = true;
            btnCancel.Enabled = false;
            _cts?.Dispose();
            _cts = null;
        }
    }

    private void btnCancel_Click(object sender, EventArgs e)
    {
        _cts?.Cancel();
    }

    private async Task LoadIssuerDropdownAsync()
    {
        try
        {
            using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync();

            // Take latest supplier name per IssuerCIN (for nicer display)
            var sql = @"
;WITH ranked AS (
  SELECT
    d.IssuerCIN,
    p.Name,
    ROW_NUMBER() OVER (PARTITION BY d.IssuerCIN ORDER BY d.IssueDate DESC, d.Id DESC) rn
  FROM isdoc.Documents d
  JOIN isdoc.DocumentParties dp
    ON dp.DocumentId = d.Id AND dp.Role = N'AccountingSupplierParty'
  JOIN isdoc.Parties p
    ON p.Id = dp.PartyId
  WHERE d.IssuerCIN IS NOT NULL
)
SELECT IssuerCIN, Name
FROM ranked
WHERE rn = 1
ORDER BY IssuerCIN;";

            using var cmd = new SqlCommand(sql, conn);
            using var rdr = await cmd.ExecuteReaderAsync();
            var items = new List<(string cin, string name)>();
            while (await rdr.ReadAsync())
            {
                var cin = rdr.GetString(0);
                var name = rdr.IsDBNull(1) ? "" : rdr.GetString(1);
                items.Add((cin, name));
            }

            cboIssuer.DisplayMember = nameof(DisplayItem.Text);
            cboIssuer.ValueMember = nameof(DisplayItem.Value);
            cboIssuer.DataSource = items.Select(x => new DisplayItem
            {
                Text = string.IsNullOrWhiteSpace(x.name) ? x.cin : $"{x.cin} — {x.name}",
                Value = x.cin
            }).ToList();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Failed to load issuers: " + ex.Message, "Export", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private sealed class DisplayItem
    {
        public string Text { get; set; } = "";
        public string Value { get; set; } = "";
    }

    private void btnExportBrowse_Click(object sender, EventArgs e)
    {
        using var sfd = new SaveFileDialog();
        sfd.Filter = "XML files (*.xml)|*.xml|All files (*.*)|*.*";
        string from = dtFrom.Value.ToString("yyyyMMdd");
        var cin = (cboIssuer.SelectedItem as DisplayItem)?.Value ?? "CIN";
        sfd.FileName = $"MkSoft_{cin}_{from}.xml";
        if (sfd.ShowDialog(this) == DialogResult.OK)
            txtExportPath.Text = sfd.FileName;
    }

    private async void btnExport_Click(object sender, EventArgs e)
    {
        var item = cboIssuer.SelectedItem as DisplayItem;
        if (item == null)
        {
            MessageBox.Show(this, "Please select @CompanyId.", "Export", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (string.IsNullOrWhiteSpace(txtExportPath.Text))
        {
            MessageBox.Show(this, "Please choose export file path.", "Export", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        btnExport.Enabled = false;
        try
        {
            var xml = await RunExportAsync(
                companyId: item.Value,
                exportFrom: dtFrom.Value.Date,
                exportTill: dtTill.Value.Date,
//                ks: txtKs.Text,
//                spuhrady: txtSpUhrady.Text,
//                spdopravy: txtSpDopravy.Text,
//                kodbezdph: txtKodBezdph.Text,
                defucet: txtDefUcet.Text);

            // Ensure XML prolog (UTF-8, no BOM in file)
            var encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
            var body = xml ?? string.Empty;
            var hasProlog = body.TrimStart().StartsWith("<?xml", StringComparison.Ordinal);

            using (var fs = File.Create(txtExportPath.Text))
            using (var sw = new StreamWriter(fs, encoding))
            {
                if (!hasProlog)
                    await sw.WriteLineAsync(@"<?xml version=""1.0"" encoding=""UTF-8""?>");
                await sw.WriteAsync(body);
                await sw.FlushAsync();
            }

            MessageBox.Show(this, "Export finished.", "Export", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Export failed: " + ex.Message, "Export", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            btnExport.Enabled = true;
        }
    }

//    private async Task<string> RunExportAsync(string companyId, DateTime exportFrom, DateTime exportTill, string ks, string spuhrady, string spdopravy, string kodbezdph, string defucet)
    private async Task<string> RunExportAsync(string companyId, DateTime exportFrom, DateTime exportTill, string defucet)
    {
        using var conn = new SqlConnection(_connectionString);
        await conn.OpenAsync();

//        using var cmd = new SqlCommand("[isdoc].[Export_MkSoft]", conn)
        using var cmd = new SqlCommand("[isdoc].[Export_MkSoftType2]", conn)
        {
            CommandType = CommandType.StoredProcedure,
            CommandTimeout = 120
        };

        cmd.Parameters.AddWithValue("@CompanyId", companyId);
        cmd.Parameters.AddWithValue("@ExportFrom", exportFrom);

        // Leave @ExportTill out to use the default '2050-01-01' from your proc
        //cmd.Parameters.AddWithValue("@Ks", ks ?? "0008");
        //cmd.Parameters.AddWithValue("@spuhrady", spuhrady ?? "PP");
        //cmd.Parameters.AddWithValue("@spdopravy", spdopravy ?? "OS");
        //cmd.Parameters.AddWithValue("@kodbezdph", kodbezdph ?? "TN");
        cmd.Parameters.AddWithValue("@defucet", defucet ?? "60210");

        // Read the single XML result
        using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
            throw new InvalidOperationException("Export returned no rows.");

        string xml;
        var ft = reader.GetFieldType(0);
        if (ft == typeof(string))
            xml = reader.GetString(0);
        else
            xml = reader.GetSqlXml(0).Value; // System.Data.SqlTypes

        return xml;
    }

    private void ToggleUi(bool importing)
    {
        btnImport.Enabled = !importing;
        btnBrowse.Enabled = !importing;
        btnCancel.Enabled = importing;
    }

    private void btnClearLog_Click(object sender, EventArgs e)
    {
        txtLog.Text = string.Empty;
    }
}
