using Xena.Ubl25.Documents;
using Xena.Ubl25.Helpers;

namespace Xena.Ubl25.Tests;

[TestClass]
public sealed class HelperTest
{
    private static readonly string Resources = Path.Combine(AppContext.BaseDirectory, "Resources", "oasis");

    [TestMethod]
    public void InvoiceToCreditNote()
    {
        var invoice = Ubl25Marshaller.Invoice().Read(Path.Combine(Resources, "UBL-Invoice-2.1-Example.xml"));
        var creditNote = Ubl25InvoiceHelper.CloneToCreditNote(invoice);
        Assert.AreEqual(invoice.ID, creditNote.ID);
        Assert.AreEqual(invoice.InvoiceLine.Count, creditNote.CreditNoteLine.Count);
        Assert.AreEqual(invoice.InvoiceLine[0].InvoicedQuantity!.Value, creditNote.CreditNoteLine[0].CreditedQuantity!.Value);
        Assert.AreEqual(invoice.InvoiceLine[0].InvoicedQuantity!.UnitCode, creditNote.CreditNoteLine[0].CreditedQuantity!.UnitCode);
        Assert.AreEqual(invoice.LegalMonetaryTotal, creditNote.LegalMonetaryTotal);
        Assert.AreNotSame(invoice.LegalMonetaryTotal, creditNote.LegalMonetaryTotal);
        Assert.AreEqual(0, Ubl25Marshaller.CreditNote().Validate(creditNote).Count);

        var back = Ubl25CreditNoteHelper.CloneToInvoice(creditNote);
        CollectionAssert.AreEqual(invoice.InvoiceLine, back.InvoiceLine);
        Assert.AreEqual(0, Ubl25Marshaller.Invoice().Validate(back).Count);
    }

    [TestMethod]
    public void SubLines()
    {
        var line = new Xena.Ubl25.CommonAggregateComponents.InvoiceLineType { ID = "1" };
        line.SubInvoiceLine.Add(new Xena.Ubl25.CommonAggregateComponents.InvoiceLineType { ID = "1.1", InvoicedQuantity = 3m });
        var creditNoteLine = Ubl25InvoiceHelper.CloneToCreditNoteLine(line);
        Assert.AreEqual(1, creditNoteLine.SubCreditNoteLine.Count);
        Assert.AreEqual(3m, creditNoteLine.SubCreditNoteLine[0].CreditedQuantity!.Value);
        Assert.AreEqual(line, Ubl25CreditNoteHelper.CloneToInvoiceLine(creditNoteLine));
    }

    [TestMethod]
    public void BinaryBetweenTypes()
    {
        var picture = new Xena.Ubl25.UnqualifiedDataTypes.PictureType([1, 2]) { MimeCode = "image/png" };
        var graphic = UblConverter.Convert<Xena.Ubl25.UnqualifiedDataTypes.GraphicType>(picture);
        CollectionAssert.AreEqual(new byte[] { 1, 2 }, graphic.Value);
        Assert.AreEqual("image/png", graphic.MimeCode);
    }

    [TestMethod]
    public void Lines()
    {
        var creditNote = Ubl25Marshaller.CreditNote().Read(Path.Combine(Resources, "UBL-CreditNote-2.1-Example.xml"));
        var line = Ubl25CreditNoteHelper.CloneToInvoiceLine(creditNote.CreditNoteLine[0]);
        Assert.AreEqual(creditNote.CreditNoteLine[0].CreditedQuantity!.Value, line.InvoicedQuantity!.Value);
        Assert.AreEqual(creditNote.CreditNoteLine[0], Ubl25InvoiceHelper.CloneToCreditNoteLine(line));
    }
}
