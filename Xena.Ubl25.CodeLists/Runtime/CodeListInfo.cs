namespace Xena.Ubl25.CodeLists;

/// <summary>The identification of a genericode code list.</summary>
/// <param name="ShortName">The short name (e.g. CurrencyCode).</param>
/// <param name="LongName">The long name.</param>
/// <param name="Version">The version of the list.</param>
/// <param name="CanonicalUri">The URI of the list, of all its versions.</param>
/// <param name="CanonicalVersionUri">The URI of this version of the list.</param>
/// <param name="LocationUri">Where the list was published.</param>
/// <param name="AgencyId">The identifier of the agency of the list (e.g. 6 for UN/ECE).</param>
/// <param name="AgencyName">The name of the agency of the list.</param>
public sealed record CodeListInfo(
    string ShortName,
    string LongName,
    string? Version,
    string? CanonicalUri,
    string? CanonicalVersionUri,
    string? LocationUri,
    string? AgencyId,
    string? AgencyName);
