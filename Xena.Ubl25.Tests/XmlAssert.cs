using System.Globalization;
using System.Xml;

namespace Xena.Ubl25.Tests;

/// <summary>Compares two XML trees by their meaning: names, attributes and values (numbers, dates and times by value), not prefixes or layout.</summary>
internal static class XmlAssert
{
    public static void AreEquivalent(XmlElement expected, XmlElement actual) => Compare(expected, actual, "/" + expected.LocalName);

    private static void Compare(XmlElement expected, XmlElement actual, string path)
    {
        Assert.AreEqual(expected.NamespaceURI, actual.NamespaceURI, $"namespace of {path}");
        Assert.AreEqual(expected.LocalName, actual.LocalName, $"name of {path}");

        var expectedAttributes = Attributes(expected);
        var actualAttributes = Attributes(actual);
        Assert.AreEqual(
            string.Join(",", expectedAttributes.Keys.Order(StringComparer.Ordinal)),
            string.Join(",", actualAttributes.Keys.Order(StringComparer.Ordinal)),
            $"attributes of {path}");
        foreach (var (name, value) in expectedAttributes)
        {
            AssertValue(value, actualAttributes[name], $"{path}/@{name}");
        }

        var expectedChildren = expected.ChildNodes.OfType<XmlElement>().ToList();
        var actualChildren = actual.ChildNodes.OfType<XmlElement>().ToList();
        Assert.AreEqual(
            string.Join(",", expectedChildren.Select(e => e.LocalName)),
            string.Join(",", actualChildren.Select(e => e.LocalName)),
            $"children of {path}");
        if (expectedChildren.Count == 0)
        {
            AssertValue(expected.InnerText, actual.InnerText, path);
            return;
        }

        for (var i = 0; i < expectedChildren.Count; i++)
        {
            Compare(expectedChildren[i], actualChildren[i], $"{path}/{expectedChildren[i].LocalName}[{i}]");
        }
    }

    private static Dictionary<string, string> Attributes(XmlElement element) => element.Attributes.Cast<XmlAttribute>()
        .Where(a => a.NamespaceURI != "http://www.w3.org/2000/xmlns/" && a.NamespaceURI != "http://www.w3.org/2001/XMLSchema-instance")
        .ToDictionary(a => "{" + a.NamespaceURI + "}" + a.LocalName, a => a.Value);

    private static bool? Boolean(string value) => value switch
    {
        "true" or "1" => true,
        "false" or "0" => false,
        _ => null,
    };

    private static void AssertValue(string expected, string actual, string path)
    {
        if (expected == actual)
        {
            return;
        }

        var e = expected.Trim();
        var a = actual.Trim();
        if (e == a)
        {
            return;
        }

        if (Boolean(e) is { } eb && Boolean(a) is { } ab && eb == ab)
        {
            return;
        }

        if (decimal.TryParse(e, NumberStyles.Float, CultureInfo.InvariantCulture, out var ed)
            && decimal.TryParse(a, NumberStyles.Float, CultureInfo.InvariantCulture, out var ad) && ed == ad)
        {
            return;
        }

        if (DateTimeOffset.TryParse(e, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var et)
            && DateTimeOffset.TryParse(a, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var at) && et == at)
        {
            return;
        }

        if (string.Concat(e.Where(c => !char.IsWhiteSpace(c))) == string.Concat(a.Where(c => !char.IsWhiteSpace(c))))
        {
            // base64 written in one line
            return;
        }

        Assert.AreEqual(expected, actual, $"value of {path}");
    }
}
