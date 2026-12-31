using Xena.Ubl25.Examples;

Console.WriteLine(Examples.ReadInvoice(Examples.ExampleInvoice));
Console.WriteLine(Examples.CreateInvoiceFromScratch());
Console.WriteLine(Examples.CreateInvoiceWithExtension());
Console.WriteLine($"{Examples.Validate("<Invoice xmlns=\"urn:oasis:names:specification:ubl:schema:xsd:Invoice-2\"/>").Count} validation errors");
Console.WriteLine(Examples.ReadAnyDocument(Examples.ExampleInvoice));
Console.WriteLine($"Credit note {Examples.InvoiceToCreditNote(Examples.ExampleInvoice).ID!.Value}");
Console.WriteLine(Examples.CodeLists());
