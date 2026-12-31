using System.Xml;

namespace Xena.Ubl25.Tests;

/// <summary>
/// Reads, writes and reads again every example of the OASIS UBL 2.5 distribution (Resources/oasis) and every UBL test file of
/// ph-ubl (Resources/phax).
/// </summary>
[TestClass]
public sealed class ExampleFilesTest
{
    private static readonly string Resources = Path.Combine(AppContext.BaseDirectory, "Resources");

    public static IEnumerable<object[]> Files() =>
        Directory.GetFiles(Path.Combine(Resources, "oasis"), "*.xml")
            .Concat(Directory.GetFiles(Path.Combine(Resources, "phax"), "*.xml", SearchOption.AllDirectories))
            .Select(f => Path.GetRelativePath(Resources, f).Replace('\\', '/'))
            .Order(StringComparer.Ordinal)
            .Select(f => new object[] { f });

    [TestMethod]
    [DynamicData(nameof(Files))]
    public void RoundTrip(string file)
    {
        var path = Path.Combine(Resources, file);
        if (file.Contains("Detached-Signature", StringComparison.Ordinal))
        {
            RoundTrip(Ubl25Marshaller.XmlSignature(), path);
            return;
        }

        var document = Ubl25Marshaller.ReadAny(path);

        var written = new MemoryStream();
        Ubl25Marshaller.WriteAny(document, written);

        var original = new XmlDocument();
        original.Load(path);
        var rewritten = new XmlDocument();
        rewritten.Load(new MemoryStream(written.ToArray()));
        XmlAssert.AreEquivalent(original.DocumentElement!, rewritten.DocumentElement!);

        written.Position = 0;
        var again = Ubl25Marshaller.ReadAny(written);
        Assert.AreEqual(document, again);
        Assert.AreEqual(document.GetHashCode(), again.GetHashCode());

        var copy = document.CloneObject();
        Assert.AreEqual(document, copy);
        Assert.AreNotSame(document, copy);
    }

    private static void RoundTrip<T>(UblMarshaller<T> marshaller, string path)
        where T : UblObject
    {
        var document = marshaller.Read(path);
        var written = marshaller.WriteToBytes(document);
        var original = new XmlDocument();
        original.Load(path);
        var rewritten = new XmlDocument();
        rewritten.Load(new MemoryStream(written));
        XmlAssert.AreEquivalent(original.DocumentElement!, rewritten.DocumentElement!);
        Assert.AreEqual(document, marshaller.Read(written));
    }
}
