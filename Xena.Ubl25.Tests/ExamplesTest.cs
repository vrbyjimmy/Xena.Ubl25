using Xena.Ubl25.Examples;

namespace Xena.Ubl25.Tests;

/// <summary>Runs the examples of the README.</summary>
[TestClass]
public sealed class ExamplesTest
{
    [TestMethod]
    public void ReadInvoice() =>
        Assert.AreEqual("Invoice TOSL108 of 2009-12-15: 729 EUR, 5 lines", Examples.Examples.ReadInvoice(Examples.Examples.ExampleInvoice));

    [TestMethod]
    public void CreateInvoiceFromScratch()
    {
        var xml = Examples.Examples.CreateInvoiceFromScratch();
        StringAssert.Contains(xml, "<cbc:ID>Dummy Invoice number</cbc:ID>");
        Assert.AreEqual(0, Examples.Examples.Validate(xml).Count);
    }

    [TestMethod]
    public void CreateInvoiceWithExtension()
    {
        var xml = Examples.Examples.CreateInvoiceWithExtension();
        StringAssert.Contains(xml, "<aife:CategoryCode>XX</aife:CategoryCode>");
        StringAssert.Contains(xml, "xmlns:aife=\"urn:AIFE:Facture:Extension\"");
        Assert.AreEqual(0, Examples.Examples.Validate(xml).Count);
    }

    [TestMethod]
    public void Validate() =>
        Assert.IsTrue(Examples.Examples.Validate("<Invoice xmlns=\"urn:oasis:names:specification:ubl:schema:xsd:Invoice-2\"/>").Count > 0);

    [TestMethod]
    public void ReadAnyDocument() =>
        Assert.AreEqual("an invoice TOSL108", Examples.Examples.ReadAnyDocument(Examples.Examples.ExampleInvoice));

    [TestMethod]
    public void InvoiceToCreditNote()
    {
        var creditNote = Examples.Examples.InvoiceToCreditNote(Examples.Examples.ExampleInvoice);
        Assert.AreEqual(0, Ubl25Marshaller.CreditNote().Validate(creditNote).Count);
    }

    [TestMethod]
    public void CodeLists() => StringAssert.StartsWith(Examples.Examples.CodeLists(), "Czech Koruna; kilogram (kg); ");

    [TestMethod]
    public void ProgramRuns()
    {
        var output = new StringWriter();
        var previous = Console.Out;
        Console.SetOut(output);
        try
        {
            typeof(Examples.Examples).Assembly.EntryPoint!.Invoke(null, [Array.Empty<string>()]);
        }
        finally
        {
            Console.SetOut(previous);
        }

        StringAssert.Contains(output.ToString(), "Invoice TOSL108");
    }
}
