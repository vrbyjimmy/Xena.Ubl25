using System.Xml;
using Xena.Ubl25;
using Xena.Ubl25.CodeLists;
using Xena.Ubl25.CommonAggregateComponents;
using Xena.Ubl25.CommonBasicComponents;
using Xena.Ubl25.CommonExtensionComponents;
using Xena.Ubl25.Documents;
using Xena.Ubl25.Helpers;

namespace Xena.Ubl25.Examples;

/// <summary>The examples of the README: each one runs on its own (Program runs them all; the tests check them).</summary>
public static class Examples
{
    /// <summary>The OASIS example invoice copied next to the program.</summary>
    public static string ExampleInvoice => Path.Combine(AppContext.BaseDirectory, "UBL-Invoice-2.1-Example.xml");

    /// <summary>Reads an invoice and returns its number, date, total and line count.</summary>
    public static string ReadInvoice(string path)
    {
        InvoiceType invoice = Ubl25Marshaller.Invoice().Read(path);
        var total = invoice.LegalMonetaryTotal!.PayableAmount!;
        return $"Invoice {invoice.ID!.Value} of {invoice.IssueDate!.Value}: {total.Value} {total.CurrencyID}, {invoice.InvoiceLine.Count} lines";
    }

    /// <summary>Makes a valid invoice from nothing and writes it (a port of CreateInvoiceFromScratchFuncTest of ph-ubl).</summary>
    public static string CreateInvoiceFromScratch()
    {
        const string currency = "EUR";
        var invoice = new InvoiceType
        {
            ID = "Dummy Invoice number",
            IssueDate = new IssueDateType(DateOnly.FromDateTime(DateTime.UtcNow)),
            AccountingSupplierParty = new SupplierPartyType(),
            AccountingCustomerParty = new CustomerPartyType(),
            LegalMonetaryTotal = new MonetaryTotalType
            {
                PayableAmount = new PayableAmountType(10m) { CurrencyID = currency },
            },
        };

        invoice.InvoiceLine.Add(new InvoiceLineType
        {
            ID = "1",
            Item = new ItemType(),
            LineExtensionAmount = new LineExtensionAmountType(10m) { CurrencyID = currency },
        });

        var taxTotal = new TaxTotalType { TaxAmount = new TaxAmountType(10m) { CurrencyID = currency } };
        taxTotal.TaxSubtotal.Add(new TaxSubtotalType
        {
            TaxableAmount = new TaxableAmountType(10m) { CurrencyID = currency },
            TaxAmount = new TaxAmountType(10m) { CurrencyID = currency },
            TaxCategory = new TaxCategoryType
            {
                ID = new IDType("Z") { SchemeID = "UNCL5305", SchemeAgencyID = "6" },
                Percent = 10m,
                TaxScheme = new TaxSchemeType { ID = new IDType("VAT") { SchemeID = "UNCL5305", SchemeAgencyID = "6" } },
            },
        });
        invoice.TaxTotal.Add(taxTotal);

        // Validated by the schema of the invoice before it is written
        return Ubl25Marshaller.Invoice().WriteToString(invoice);
    }

    /// <summary>Adds an extension of an own namespace to an invoice (issue #10 of ph-ubl).</summary>
    public static string CreateInvoiceWithExtension()
    {
        var invoice = Ubl25Marshaller.Invoice().ReadString(CreateInvoiceFromScratch());

        const string ns = "urn:AIFE:Facture:Extension";
        var document = new XmlDocument();
        var root = document.CreateElement("aife", "FactureExtension", ns);
        var categoryCode = document.CreateElement("aife", "CategoryCode", ns);
        categoryCode.InnerText = "XX";
        root.AppendChild(categoryCode);

        var extensions = new UBLExtensionsType();
        extensions.UBLExtension.Add(new UBLExtensionType { ExtensionContent = new ExtensionContentType { Any = root } });
        invoice.UBLExtensions = extensions;

        var marshaller = Ubl25Marshaller.Invoice();
        marshaller.Namespaces.Add(new("aife", ns));
        return marshaller.WriteToString(invoice);
    }

    /// <summary>
    /// Validates XML by the schema of the invoice and returns the errors (the warnings, such as of an extension of a namespace the
    /// schemas do not know, are left out).
    /// </summary>
    public static IReadOnlyList<UblValidationError> Validate(string xml) =>
        Ubl25Marshaller.Invoice().Validate(new MemoryStream(System.Text.Encoding.UTF8.GetBytes(xml)))
            .Where(e => e.Severity == System.Xml.Schema.XmlSeverityType.Error)
            .ToList();

    /// <summary>Reads a UBL 2.5 document of a type not known beforehand.</summary>
    public static string ReadAnyDocument(string path) => Ubl25Marshaller.ReadAny(path) switch
    {
        InvoiceType invoice => $"an invoice {invoice.ID!.Value}",
        CreditNoteType creditNote => $"a credit note {creditNote.ID!.Value}",
        OrderType order => $"an order {order.ID!.Value}",
        var other => $"a {other.GetType().Name}",
    };

    /// <summary>Makes a credit note of an invoice.</summary>
    public static CreditNoteType InvoiceToCreditNote(string path)
    {
        var invoice = Ubl25Marshaller.Invoice().Read(path);
        var creditNote = Ubl25InvoiceHelper.CloneToCreditNote(invoice);
        creditNote.CreditNoteTypeCode = "381";
        return creditNote;
    }

    /// <summary>Looks codes up in the code lists.</summary>
    public static string CodeLists()
    {
        var currency = CurrencyCodes.FromCodeOrNull("CZK");
        var unit = Ubl25CodeLists.UnitOfMeasureCode.Find("KGM");
        var paymentMeans = Ubl25CodeLists.PaymentMeansCode.Find("58")?.Name;
        return $"{currency?.GetName()}; {unit?.Name} ({unit?["symbol"]}); {paymentMeans}";
    }
}
