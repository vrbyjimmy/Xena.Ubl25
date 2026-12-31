using Xena.Ubl25.CommonAggregateComponents;
using Xena.Ubl25.Documents;

namespace Xena.Ubl25.Helpers;

/// <summary>Makes a credit note of an invoice (a port of UBL21InvoiceHelper of ph-ubl). No value or sign is changed.</summary>
public static class Ubl25InvoiceHelper
{
    /// <summary>Invoice member name -> credit note member name.</summary>
    public static IReadOnlyDictionary<string, string> Renames { get; } = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["InvoiceTypeCode"] = "CreditNoteTypeCode",
        ["InvoiceLine"] = "CreditNoteLine",
        ["SubInvoiceLine"] = "SubCreditNoteLine",
        ["InvoicedQuantity"] = "CreditedQuantity",
    };

    /// <summary>A credit note of the members of the invoice (those the credit note has).</summary>
    public static CreditNoteType CloneToCreditNote(InvoiceType invoice) => UblConverter.Convert<CreditNoteType>(invoice, Renames);

    /// <summary>A credit note line of the members of the invoice line (those the credit note line has).</summary>
    public static CreditNoteLineType CloneToCreditNoteLine(InvoiceLineType line) => UblConverter.Convert<CreditNoteLineType>(line, Renames);
}
