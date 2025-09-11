using iText.Kernel.Pdf;

internal static class PdfIsdocExtractor
{
    public static byte[]? TryExtract(string pdfPath)
    {
        using var pdf = new PdfDocument(new PdfReader(pdfPath));

        var tree = pdf.GetCatalog().GetNameTree(PdfName.EmbeddedFiles);
        var entries = tree?.GetNames();
        if (entries == null || entries.Count == 0)
            return null;

        foreach (var kv in entries)
        {
            // kv is KeyValuePair<PdfString, PdfObject>
            PdfObject val = kv.Value;

            // Resolve to a FileSpec dictionary (can be direct or indirect)
            PdfDictionary? fs = val as PdfDictionary
                                ?? (val is PdfIndirectReference ir ? ir.GetRefersTo() as PdfDictionary : null);
            if (fs == null) continue;

            // File name (UF preferred, else F)
            string fileName = fs.GetAsString(PdfName.UF)?.ToString()
                           ?? fs.GetAsString(PdfName.F)?.ToString()
                           ?? string.Empty;

            // Embedded file stream (EF/F or EF/UF)
            var ef = fs.GetAsDictionary(PdfName.EF);
            var stream = ef?.GetAsStream(PdfName.F) ?? ef?.GetAsStream(PdfName.UF);
            byte[]? bytes = stream?.GetBytes();

            // MIME (Subtype) if present on the stream
            string mime = stream?.GetAsName(PdfName.Subtype)?.ToString() ?? string.Empty;

            // Accept ISDOC/XML
            if ((bytes?.Length ?? 0) > 0 &&
                (fileName.EndsWith(".isdoc", StringComparison.OrdinalIgnoreCase)
                 || fileName.EndsWith(".xml", StringComparison.OrdinalIgnoreCase)
                 || mime.Contains("xml", StringComparison.OrdinalIgnoreCase)))
            {
                return bytes!;
            }
        }

        return null;
    }
}
