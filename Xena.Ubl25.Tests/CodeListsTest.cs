using Xena.Ubl25.CodeLists;

namespace Xena.Ubl25.Tests;

[TestClass]
public sealed class CodeListsTest
{
    [TestMethod]
    public void EveryListLoads()
    {
        Assert.AreEqual(11, Ubl25CodeLists.All.Count);
        foreach (var list in Ubl25CodeLists.All)
        {
            Assert.IsTrue(list.Entries.Count > 0, list.Info.ShortName);
            Assert.AreEqual("code", list.Columns.First(c => c == "code"));
            Assert.IsTrue(list.Entries.All(e => e.Code.Length > 0), list.Info.ShortName);
        }
    }

    [TestMethod]
    public void Currency()
    {
        Assert.AreEqual("EUR", CurrencyCode.EUR.GetCode());
        Assert.AreEqual("Euro", CurrencyCode.EUR.GetName());
        Assert.AreEqual(CurrencyCode.CZK, CurrencyCodes.FromCodeOrNull("CZK"));
        Assert.IsNull(CurrencyCodes.FromCodeOrNull("XXX1"));
        Assert.IsNull(CurrencyCodes.FromCodeOrNull(null));
        Assert.AreEqual("CurrencyCode", CurrencyCodes.List.Info.ShortName);
        Assert.AreEqual("5", CurrencyCodes.List.Info.AgencyId);
        Assert.IsTrue(Ubl25CodeLists.CurrencyCode.Contains("USD"));
    }

    [TestMethod]
    public void EveryEnumValueHasItsCode()
    {
        foreach (var value in Enum.GetValues<UnitOfMeasureCode>())
        {
            Assert.AreEqual(value, UnitOfMeasureCodes.FromCodeOrNull(value.GetCode()));
        }

        foreach (var value in Enum.GetValues<LanguageCode>())
        {
            Assert.AreEqual(value, LanguageCodes.FromCodeOrNull(value.GetCode()));
        }

        Assert.AreEqual(Ubl25CodeLists.UnitOfMeasureCode.Entries.Select(e => e.Code).Distinct().Count(), Enum.GetValues<UnitOfMeasureCode>().Length);
    }

    [TestMethod]
    public void OtherColumns()
    {
        var unit = Ubl25CodeLists.UnitOfMeasureCode.Find("KGM")!;
        Assert.AreEqual("kilogram", unit.Name);
        Assert.AreEqual("kg", unit["symbol"]);
        Assert.IsNull(unit["no such column"]);
        Assert.AreEqual("application/pdf", BinaryObjectMimeCode.application_pdf.GetCode());
        Assert.AreEqual("AA", LanguageCode.AA.GetCode());
    }

}
