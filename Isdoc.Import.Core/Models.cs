using System.Globalization;

namespace Isdoc.Import.Core;

public sealed class ParsedInvoice
{
    public int? DocumentType { get; set; }
    public string? DocumentId { get; set; }
    public string? Uuid { get; set; }
    public string? IssuingSystem { get; set; }
    public DateTime? IssueDate { get; set; }
    public DateTime? TaxPointDate { get; set; }
    public string? Currency { get; set; }
    public string? ProfileId { get; set; }   // still parsed from XML; mapped to [Profile] in DB
    public string? Version { get; set; }

    // Exchange rates (DECIMAL)
    public decimal? CurrRate { get; set; }
    public decimal? RefCurrRate { get; set; }

    // Totals (MONEY in Documents)
    public decimal? TaxExclusiveAmount { get; set; }
    public decimal? TaxInclusiveAmount { get; set; }
    public decimal? PayableAmount { get; set; }
    public decimal? PaidAmount { get; set; }
    public string? PaymentMeansCode { get; set; }

    // Full LegalMonetaryTotal for the separate table
    public LegalMonetaryTotalData LegalMonetaryTotal { get; } = new();

    public Dictionary<string, Party> Parties { get; } = new(StringComparer.OrdinalIgnoreCase);
    public List<Line> Lines { get; } = new();
    public List<Tax> Taxes { get; } = new();
    public List<Payment> Payments { get; } = new();
}

public sealed class LegalMonetaryTotalData
{
    public decimal? TaxExclusiveAmount { get; set; }
    public decimal? TaxInclusiveAmount { get; set; }
    public decimal? AlreadyClaimedTaxExclusiveAmount { get; set; }
    public decimal? AlreadyClaimedTaxInclusiveAmount { get; set; }
    public decimal? DifferenceTaxExclusiveAmount { get; set; }
    public decimal? DifferenceTaxInclusiveAmount { get; set; }
    public decimal? PayableRoundingAmount { get; set; }
    public decimal? PaidDepositsAmount { get; set; }
    public decimal? PayableAmount { get; set; }
}

public sealed class Party
{
    public string? Name { get; set; }
    public string? StreetName { get; set; }
    public string? BuildingNumber { get; set; }
    public string? CityName { get; set; }
    public string? PostalZone { get; set; }
    public string? CountryCode { get; set; }   // expect ISO alpha-2 per your schema
    public string? CountryName { get; set; }

    // Flattened IDs for your [isdoc].[Parties]
    public string? CompanyCin { get; set; }    // PartyIdentification.ID
    public string? CompanyTin { get; set; }    // PartyTaxScheme.CompanyID where TaxScheme='TIN'
    public string? CompanyVat { get; set; }    // PartyTaxScheme.CompanyID where TaxScheme='VAT'
}

public sealed class Line
{
    public int? LineNumber { get; set; }
    public string? ItemDescription { get; set; }
    public string? UnitCode { get; set; }
    public decimal? Quantity { get; set; }                 // DECIMAL(19,6)
    public decimal? UnitPrice { get; set; }                // MONEY
    public decimal? UnitPriceTaxInclusive { get; set; }    // MONEY
    public decimal? LineExtensionAmount { get; set; }      // MONEY
    public decimal? LineExtensionAmountTaxInclusive { get; set; } // MONEY
    public decimal? LineExtensionTaxAmount { get; set; }   // MONEY
    public int? Percent { get; set; }
    public int? VatCalculationMethod { get; set; }
}

public sealed class Tax
{
    public int? TaxPercent { get; set; }
    public decimal? TaxableAmount { get; set; }    // MONEY
    public decimal? TaxAmount { get; set; }        // MONEY
    public decimal? TaxInclusiveAmount { get; set; } // MONEY

    public decimal? AlreadyClaimedTaxableAmount { get; set; }       // MONEY
    public decimal? AlreadyClaimedTaxAmount { get; set; }           // MONEY
    public decimal? AlreadyClaimedTaxInclusiveAmount { get; set; }  // MONEY

    public decimal? DifferenceTaxableAmount { get; set; }           // MONEY
    public decimal? DifferenceTaxAmount { get; set; }               // MONEY
    public decimal? DifferenceTaxInclusiveAmount { get; set; }      // MONEY
}

public sealed class Payment
{
    public DateTime? PaymentDueDate { get; set; }
    public string? PaymentId { get; set; }
    public string? BankCode { get; set; }
    public string? AccountName { get; set; }
    public string? Iban { get; set; }
    public string? Bic { get; set; }
    public string? VariableSymbol { get; set; }
    public string? ConstantSymbol { get; set; }
}

public sealed record ImportOptions(
    string Folder, 
    string ConnectionString, 
    int LoadedBy
);

public sealed record ImportSummary(int Ok, int Skipped, int Failed);
