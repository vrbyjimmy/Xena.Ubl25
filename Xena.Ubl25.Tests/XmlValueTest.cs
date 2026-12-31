namespace Xena.Ubl25.Tests;

[TestClass]
public sealed class XmlValueTest
{
    [TestMethod]
    [DataRow("2026-12-31")]
    [DataRow("2026-12-31Z")]
    [DataRow("2026-12-31+01:00")]
    [DataRow("2026-12-31-05:30")]
    public void DateRoundTrip(string text) => Assert.AreEqual(text, XmlOffsetDate.Parse(text).ToString());

    [TestMethod]
    [DataRow("10:15:00")]
    [DataRow("10:15:00.5Z")]
    [DataRow("23:59:59.1234567+02:00")]
    public void TimeRoundTrip(string text) => Assert.AreEqual(text, XmlOffsetTime.Parse(text).ToString());

    [TestMethod]
    [DataRow("2026-12-31T10:15:00")]
    [DataRow("2026-12-31T10:15:00.25+01:00")]
    [DataRow("2026-12-31T00:00:00Z")]
    public void DateTimeRoundTrip(string text) => Assert.AreEqual(text, XmlOffsetDateTime.Parse(text).ToString());

    [TestMethod]
    public void OffsetKept()
    {
        var date = XmlOffsetDate.Parse("2026-01-02+01:00");
        Assert.AreEqual(new DateOnly(2026, 1, 2), date.Date);
        Assert.AreEqual(TimeSpan.FromHours(1), date.Offset);
        Assert.IsNull(XmlOffsetDate.Parse("2026-01-02").Offset);
        Assert.AreEqual(TimeSpan.FromMinutes(-330), XmlOffsetTime.Parse("01:00:00-05:30").Offset);
    }

    [TestMethod]
    public void EndOfDay()
    {
        Assert.AreEqual(TimeOnly.MinValue, XmlOffsetTime.Parse("24:00:00").Time);
        Assert.AreEqual(new DateTime(2027, 1, 1), XmlOffsetDateTime.Parse("2026-12-31T24:00:00").DateTime);
    }

    [TestMethod]
    public void MoreThanSevenFractionDigits() =>
        Assert.AreEqual(new TimeOnly(10, 0, 0).Add(TimeSpan.FromTicks(1234567)), XmlOffsetTime.Parse("10:00:00.123456789").Time);

    [TestMethod]
    [DataRow("2026-13-01")]
    [DataRow("31.12.2026")]
    [DataRow("")]
    public void InvalidDate(string text) => Assert.ThrowsExactly<FormatException>(() => XmlOffsetDate.Parse(text));

    [TestMethod]
    public void FromDotNetTypes()
    {
        XmlOffsetDateTime utc = new DateTime(2026, 12, 31, 8, 0, 0, DateTimeKind.Utc);
        Assert.AreEqual("2026-12-31T08:00:00Z", utc.ToString());
        XmlOffsetDateTime local = new DateTimeOffset(2026, 12, 31, 8, 0, 0, TimeSpan.FromHours(1));
        Assert.AreEqual("2026-12-31T08:00:00+01:00", local.ToString());
        Assert.AreEqual(new DateTimeOffset(2026, 12, 31, 7, 0, 0, TimeSpan.Zero), local.ToDateTimeOffset());
        XmlOffsetDate date = new DateOnly(2026, 12, 31);
        Assert.AreEqual("2026-12-31", date.ToString());
        Assert.AreEqual("2026-12-31", XmlOffsetDate.FromDateTime(new DateTime(2026, 12, 31, 23, 0, 0)).ToString());
    }

    [TestMethod]
    public void DecimalKeepsItsScale()
    {
        Assert.AreEqual("1.50", UblXmlValue.Format(UblXmlValue.ParseDecimal(" 1.50 ")));
        Assert.AreEqual("-3", UblXmlValue.Format(UblXmlValue.ParseDecimal("-3")));
        Assert.AreEqual("3", UblXmlValue.Format(UblXmlValue.ParseDecimal("+3")));
        Assert.ThrowsExactly<FormatException>(() => UblXmlValue.ParseDecimal("1e3"));
    }

    [TestMethod]
    public void DecimalDoesNotDependOnTheCulture()
    {
        var culture = Thread.CurrentThread.CurrentCulture;
        try
        {
            Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo("cs-CZ");
            Assert.AreEqual("1234.5", UblXmlValue.Format(UblXmlValue.ParseDecimal("1234.5")));
        }
        finally
        {
            Thread.CurrentThread.CurrentCulture = culture;
        }
    }

    [TestMethod]
    public void Boolean()
    {
        Assert.IsTrue(UblXmlValue.ParseBoolean("1"));
        Assert.IsTrue(UblXmlValue.ParseBoolean(" true "));
        Assert.IsFalse(UblXmlValue.ParseBoolean("0"));
        Assert.ThrowsExactly<FormatException>(() => UblXmlValue.ParseBoolean("yes"));
    }

    [TestMethod]
    public void Binary()
    {
        CollectionAssert.AreEqual(new byte[] { 1, 2, 3 }, UblXmlValue.ParseBase64("AQ\nID"));
        Assert.AreEqual("0A0B", UblXmlValue.FormatHex(UblXmlValue.ParseHex("0a0b")));
    }
}
