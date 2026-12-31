[![License: Apache 2.0](https://img.shields.io/badge/license-Apache--2.0-blue)](https://www.apache.org/licenses/LICENSE-2.0) [![NuGet: Xena.Ubl25](https://img.shields.io/nuget/v/Xena.Ubl25?label=Xena.Ubl25)](https://www.nuget.org/packages/Xena.Ubl25) [![NuGet: Xena.Ubl25.CodeLists](https://img.shields.io/nuget/v/Xena.Ubl25.CodeLists?label=Xena.Ubl25.CodeLists)](https://www.nuget.org/packages/Xena.Ubl25.CodeLists)

# Xena.Ubl25

**Read, write and validate OASIS UBL 2.5 documents in .NET.**

Xena.Ubl25 gives every one of the 101 documents of [OASIS UBL 2.5](https://docs.oasis-open.org/ubl/os-UBL-2.5/) (Invoice, CreditNote, Order, DespatchAdvice, Catalogue, ApplicationResponse…) a typed C# class, generated from the official schemas, and reads and writes them with validation by those schemas. It is a .NET port of [ph-ubl](https://github.com/phax/ph-ubl) by Philip Helger.

The companion package **Xena.Ubl25.CodeLists** has the 11 code lists that UBL 2.5 distributes (currencies, countries, languages, units of measure, payment means, MIME types, transport modes…) as enums and data.

---

## Key features

*   **All of UBL 2.5:** 101 documents, all 1,773 types of the schemas: the common aggregate and basic components, the extension components, the UBL signature extension (sig, sac, sbc), XML Signature 1.0 / 1.1 and XAdES 1.3.2 / 1.4.1.
*   **Typed values:** amounts and quantities are `decimal` (their scale kept: `1.50` stays `1.50`), dates and times keep their time zone (`XmlOffsetDate`, `XmlOffsetTime`, `XmlOffsetDateTime`), binary objects are `byte[]`, every attribute (`currencyID`, `schemeID`, `unitCode`…) is a property.
*   **Validation by the schemas** when a document is read and when it is written (on by default), or on its own, with line and position of every error. The schemas are embedded; nothing is read from disk or the network.
*   **Value semantics:** every class compares by value (`Equals`, `GetHashCode`) and makes deep copies (`Clone`).
*   **Concise:** implicit conversions from values (`invoice.ID = "INV-1"`, `line.InvoicedQuantity = 2m`), lists ready to add to.
*   **Fast:** generated readers and writers on `XmlReader` / `XmlWriter`, no reflection, no `XmlSerializer`.
*   **Helpers:** an invoice made into a credit note and back (`Ubl25InvoiceHelper`, `Ubl25CreditNoteHelper`), any document read without knowing its type (`Ubl25Marshaller.ReadAny`).
*   **Checked against** every example of the OASIS UBL 2.5 distribution and every UBL test file of ph-ubl: each one is read, written and compared with the original.

---

## Installation

Xena.Ubl25 needs .NET 11.

```bash
dotnet add package Xena.Ubl25 --version 1.0.0
dotnet add package Xena.Ubl25.CodeLists --version 1.0.0   # the code lists, if you need them
```

## Quick start

```csharp
using Xena.Ubl25;
using Xena.Ubl25.Documents;

// Read (validated by the schema of the invoice)
InvoiceType invoice = Ubl25Marshaller.Invoice().Read("invoice.xml");

Console.WriteLine(invoice.ID!.Value);                                    // TOSL108
Console.WriteLine(invoice.IssueDate!.Value);                             // 2009-12-15
Console.WriteLine(invoice.LegalMonetaryTotal!.PayableAmount!.Value);     // 729
Console.WriteLine(invoice.LegalMonetaryTotal.PayableAmount.CurrencyID);  // EUR

foreach (var line in invoice.InvoiceLine)
{
    Console.WriteLine($"{line.ID!.Value}: {line.InvoicedQuantity!.Value} {line.InvoicedQuantity.UnitCode} {line.Item!.Name.FirstOrDefault()?.Value}");
}

// Write (validated again before anything is written)
Ubl25Marshaller.Invoice().Write(invoice, "copy.xml");
string xml = Ubl25Marshaller.Invoice().WriteToString(invoice);
```

## Creating a document

```csharp
using Xena.Ubl25;
using Xena.Ubl25.CommonAggregateComponents;
using Xena.Ubl25.CommonBasicComponents;
using Xena.Ubl25.Documents;

var invoice = new InvoiceType
{
    ID = "INV-2026-001",
    IssueDate = new IssueDateType(new DateOnly(2026, 12, 31)),
    AccountingSupplierParty = new SupplierPartyType(),
    AccountingCustomerParty = new CustomerPartyType(),
    LegalMonetaryTotal = new MonetaryTotalType
    {
        PayableAmount = new PayableAmountType(10m) { CurrencyID = "EUR" },
    },
};

invoice.InvoiceLine.Add(new InvoiceLineType
{
    ID = "1",
    Item = new ItemType { Name = { "Pen" } },
    LineExtensionAmount = new LineExtensionAmountType(10m) { CurrencyID = "EUR" },
});

string xml = Ubl25Marshaller.Invoice().WriteToString(invoice);
```

A document that is not valid by its schema is not written: `UblWriteException` lists the errors. Set `UseSchema = false` on the marshaller to read or write without the schemas.

## Validation

```csharp
var marshaller = Ubl25Marshaller.Invoice();

// The XML of a file, a stream or a DOM node
foreach (var error in marshaller.Validate("invoice.xml"))
{
    Console.WriteLine(error);   // Error at 12:6: The element 'Invoice' ... has invalid child element ...
}

// An object, as it would be written
IReadOnlyList<UblValidationError> errors = marshaller.Validate(invoice);
```

Reading a document that is not valid throws a `UblReadException` whose `Errors` are the errors of the validation.
The schemas are compiled once per document type and shared by all marshallers (`Ubl25Schemas.Instance`).
Warnings (such as of an extension in a namespace the schemas do not know) are in the list too, with `Severity` `Warning`.

## Marshallers

`Ubl25Marshaller` has one method per document (`Invoice()`, `CreditNote()`, `Order()`, `DespatchAdvice()`…) that makes a new marshaller. A marshaller reads from a file, a `Stream`, a `TextReader`, an `XmlReader`, bytes, a string or a DOM node, and writes to the same, to a string or to an `XmlDocument`. Its settings:

| Setting | Default | |
|---|---|---|
| `UseSchema` | `true` | Validate on read and write |
| `Indent` | `true` | Indent the XML written |
| `Encoding` | UTF-8 (no BOM) | Encoding of the bytes and files written |
| `Namespaces` | the document's namespace as default, `cac`, `cbc`, `ext` | Namespaces declared on the root element |

```csharp
var marshaller = Ubl25Marshaller.Invoice();
marshaller.Namespaces.Add(new("aife", "urn:AIFE:Facture:Extension"));   // declare an extension's prefix on the root
```

A document of any type:

```csharp
UblObject document = Ubl25Marshaller.ReadAny("document.xml");
if (document is OrderType order) { /* ... */ }

UblDocumentType? type = Ubl25DocumentTypes.FromRootElement("Invoice", "urn:oasis:names:specification:ubl:schema:xsd:Invoice-2");
foreach (var t in Ubl25DocumentTypes.All) { Console.WriteLine($"{t.LocalName} {t.Schema}"); }
```

An XML Signature on its own (such as a detached signature) and the content of the UBL signature extension have their own marshallers: `Ubl25Marshaller.XmlSignature()` and `Ubl25Marshaller.DocumentSignatures()`.

## Extensions

The content of a UBL extension is an `XmlElement`:

```csharp
var document = new XmlDocument();
var extension = document.CreateElement("aife", "FactureExtension", "urn:AIFE:Facture:Extension");

invoice.UBLExtensions = new UBLExtensionsType();
invoice.UBLExtensions.UBLExtension.Add(new UBLExtensionType { ExtensionContent = new ExtensionContentType { Any = extension } });
```

## Invoice and credit note

```csharp
using Xena.Ubl25.Helpers;

CreditNoteType creditNote = Ubl25InvoiceHelper.CloneToCreditNote(invoice);   // InvoiceLine -> CreditNoteLine, InvoicedQuantity -> CreditedQuantity…
InvoiceType again = Ubl25CreditNoteHelper.CloneToInvoice(creditNote);
```

No value or sign is changed. `UblConverter.Convert<T>` does the same for any two types, member by member of the same name.

## Code lists

```csharp
using Xena.Ubl25.CodeLists;

CurrencyCode? czk = CurrencyCodes.FromCodeOrNull("CZK");
Console.WriteLine(czk?.GetName());                        // Czech Koruna
Console.WriteLine(CurrencyCode.EUR.GetCode());            // EUR

CodeListEntry kg = Ubl25CodeLists.UnitOfMeasureCode.Find("KGM")!;
Console.WriteLine($"{kg.Name} {kg["symbol"]}");           // kilogram kg

bool known = Ubl25CodeLists.PaymentMeansCode.Contains("58");
```

Every list has an enum and a `CodeList` with its identification (`Info`: version, agency, URIs) and every column of every row. The data is read when a list is first used.

## Limits

*   `decimal` holds 28 significant digits: a value with more is rounded. Times keep 7 digits of a second's fraction.
*   Whitespace alone between the elements of a mixed content (some XML Signature and XAdES types) is layout: it is not kept.

## Namespaces of the classes

| XML namespace | Prefix | C# namespace |
|---|---|---|
| the 101 documents (`…:Invoice-2`, `…:Order-2`…) | | `Xena.Ubl25.Documents` |
| CommonAggregateComponents-2 | `cac` | `Xena.Ubl25.CommonAggregateComponents` |
| CommonBasicComponents-2 | `cbc` | `Xena.Ubl25.CommonBasicComponents` |
| CommonExtensionComponents-2 | `ext` | `Xena.Ubl25.CommonExtensionComponents` |
| CommonSignatureComponents-2 | `sig` | `Xena.Ubl25.CommonSignatureComponents` |
| SignatureAggregateComponents-2 | `sac` | `Xena.Ubl25.SignatureAggregateComponents` |
| SignatureBasicComponents-2 | `sbc` | `Xena.Ubl25.SignatureBasicComponents` |
| BDNDR UnqualifiedDataTypes-1, UBL QualifiedDataTypes-2 | `udt`, `qdt` | `Xena.Ubl25.UnqualifiedDataTypes`, `Xena.Ubl25.QualifiedDataTypes` |
| UN/CEFACT core component types | `ccts-cct` | `Xena.Ubl25.CoreComponentTypes` |
| XML Signature, XML Signature 1.1 | `ds`, `dsig11` | `Xena.Ubl25.XmlDsig`, `Xena.Ubl25.XmlDsig11` |
| XAdES 1.3.2, 1.4.1 | `xades`, `xades141` | `Xena.Ubl25.XAdES132`, `Xena.Ubl25.XAdES141` |

A class is named as its schema type (`InvoiceType`, `PartyType`, `IDType`), a property as its element (`AccountingSupplierParty`). A property that would have the name of its class gets `Element` added (`PriceType.PriceTypeElement`). The types of XML Signature and XAdES whose content is a repeated choice or mixed (`KeyInfoType`, `X509DataType`, `TransformType`…) keep their content in order in a list `Content` of `XmlChoiceItem` (name and value), `XmlElement` (wildcards) and text.

## Examples

The project [Xena.Ubl25.Examples](https://github.com/vrbyjimmy/Xena.Ubl25/blob/main/Xena.Ubl25.Examples/Examples.cs) has the examples above as code you can run (`dotnet run --project Xena.Ubl25.Examples`); the tests run each of them.

## Building

```bash
dotnet build
dotnet test
```

The classes and code lists are generated, and committed. To make them again (from the OASIS distribution, downloaded and checked by its SHA-256):

```bash
tools/get-sources.sh
dotnet run --project tools/Xena.Ubl.CodeGen -- tools/ubl25.codegen.json
dotnet run --project tools/Xena.Ubl.CodeGen -- tools/ubl25-codelists.codegen.json
```

## License

Apache License 2.0, see [LICENSE](https://github.com/vrbyjimmy/Xena.Ubl25/blob/main/LICENSE). The UBL schemas and code lists are Copyright OASIS Open, the XML Signature schemas W3C, the XAdES schemas ETSI and the CCTS schema module UN/CEFACT, under their own terms: see [NOTICE](https://github.com/vrbyjimmy/Xena.Ubl25/blob/main/NOTICE) (in the package too).
