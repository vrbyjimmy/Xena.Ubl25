using System.Xml;
using Xena.Ubl25.XmlDsig;

namespace Xena.Ubl25.Tests;

/// <summary>The types of XML Signature whose content is an ordered list (repeated choices, mixed content).</summary>
[TestClass]
public sealed class OrderedContentTest
{
    private const string Signature = """
        <ds:Signature xmlns:ds="http://www.w3.org/2000/09/xmldsig#" Id="s1">
          <ds:SignedInfo>
            <ds:CanonicalizationMethod Algorithm="http://www.w3.org/2001/10/xml-exc-c14n#"/>
            <ds:SignatureMethod Algorithm="http://www.w3.org/2001/04/xmldsig-more#rsa-sha256"/>
            <ds:Reference URI="">
              <ds:Transforms>
                <ds:Transform Algorithm="http://www.w3.org/TR/1999/REC-xpath-19991116">
                  <ds:XPath>not(ancestor-or-self::ext:UBLExtensions)</ds:XPath>
                </ds:Transform>
              </ds:Transforms>
              <ds:DigestMethod Algorithm="http://www.w3.org/2001/04/xmlenc#sha256"/>
              <ds:DigestValue>AQID</ds:DigestValue>
            </ds:Reference>
          </ds:SignedInfo>
          <ds:SignatureValue>BAUG</ds:SignatureValue>
          <ds:KeyInfo>
            <ds:KeyName>key</ds:KeyName>
            <ds:X509Data>
              <ds:X509SubjectName>CN=Test</ds:X509SubjectName>
              <ds:X509Certificate>BwgJ</ds:X509Certificate>
              <ds:X509IssuerSerial>
                <ds:X509IssuerName>CN=CA</ds:X509IssuerName>
                <ds:X509SerialNumber>12345678901234567890</ds:X509SerialNumber>
              </ds:X509IssuerSerial>
            </ds:X509Data>
          </ds:KeyInfo>
          <ds:Object><my:Data xmlns:my="urn:my">mixed <my:b>text</my:b></my:Data></ds:Object>
        </ds:Signature>
        """;

    [TestMethod]
    public void ReadsAndWritesInOrder()
    {
        var marshaller = Ubl25Marshaller.XmlSignature();
        var signature = marshaller.ReadString(Signature);
        Assert.AreEqual("s1", signature.Id);
        CollectionAssert.AreEqual(new byte[] { 1, 2, 3 }, signature.SignedInfo!.Reference[0].DigestValue);
        var transform = signature.SignedInfo.Reference[0].Transforms!.Transform[0];
        var xpath = transform.Content.OfType<XmlChoiceItem>().Single();
        Assert.AreEqual("XPath", xpath.Name.Name);
        Assert.AreEqual("not(ancestor-or-self::ext:UBLExtensions)", xpath.Value);

        var keyInfo = signature.KeyInfo!.Content.OfType<XmlChoiceItem>().ToList();
        Assert.AreEqual("KeyName", keyInfo[0].Name.Name);
        var x509 = (X509DataType)keyInfo[1].Value;
        var items = x509.Content.OfType<XmlChoiceItem>().ToList();
        CollectionAssert.AreEqual(new[] { "X509SubjectName", "X509Certificate", "X509IssuerSerial" }, items.Select(i => i.Name.Name).ToList());
        CollectionAssert.AreEqual(new byte[] { 7, 8, 9 }, (byte[])items[1].Value);
        Assert.AreEqual(System.Numerics.BigInteger.Parse("12345678901234567890", System.Globalization.CultureInfo.InvariantCulture), ((X509IssuerSerialType)items[2].Value).X509SerialNumber);

        var data = (XmlElement)signature.Object[0].Content.OfType<XmlElement>().Single();
        Assert.AreEqual("mixed text", data.InnerText);

        var written = marshaller.WriteToDocument(signature);
        var original = new XmlDocument();
        original.LoadXml(Signature);
        XmlAssert.AreEquivalent(original.DocumentElement!, written.DocumentElement!);
        Assert.AreEqual(signature, marshaller.Read(written));
        Assert.AreEqual(signature, signature.Clone());
    }

    [TestMethod]
    public void WrongItemIsRefused()
    {
        var x509 = new X509DataType();
        x509.Content.Add(new XmlChoiceItem(new XmlQualifiedName("Nope", Ubl25Namespaces.Ds), "x"));
        var signature = new SignatureType { KeyInfo = new KeyInfoType() };
        signature.KeyInfo.Content.Add(new XmlChoiceItem(new XmlQualifiedName("X509Data", Ubl25Namespaces.Ds), x509));
        var marshaller = Ubl25Marshaller.XmlSignature();
        marshaller.UseSchema = false;
        Assert.ThrowsExactly<InvalidOperationException>(() => marshaller.WriteToString(signature));
    }
}
