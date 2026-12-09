using System;

namespace KingdomZombies.Core.Content;

/// <summary>
/// Lists the exact ordered definition selectors of every required obligation, by obligation domain.
/// </summary>
internal static class ObligationSelectors
{
    internal static string[] CompletedSelectors(string id)
    {
        return id.Split(separator: '-')[0] switch
        {
            "DT" => CompletedSelectorsDT(id: id),
            "AU" => CompletedSelectorsAU(id: id),
            "CH" => CompletedSelectorsCH(id: id),
            "BL" => CompletedSelectorsBL(id: id),
            "IT" => CompletedSelectorsIT(id: id),
            "TXT" => CompletedSelectorsTXT(id: id),
            "AN" => CompletedSelectorsAN(id: id),
            "EN" => CompletedSelectorsEN(id: id),
            "FX" => CompletedSelectorsFX(id: id),
            "UI" => CompletedSelectorsUI(id: id),
            _ => throw new FormatException(message: "unknown completed selector identity"),
        };
    }

    private static string[] CompletedSelectorsDT(string id)
    {
        return id switch
        {
            "DT-01" => [""],
            "DT-02" => [""],
            "DT-03" => [""],
            "DT-04" => [""],
            "DT-05" => [""],
            "DT-06" => [""],
            "DT-07" => [""],
            "DT-08" => [""],
            "DT-09" => [""],
            "DT-10" => [""],
            "DT-11" => [""],
            "DT-12" => [""],
            "DT-13" => [""],
            "DT-14" => [""],
            "DT-15" => [""],
            "DT-16" => [""],
            "DT-17" => [""],
            "DT-18" => ["/documentation", "/bindings"],
            "DT-19" => ["/fixtureCatalog", "/application"],
            "DT-20" => ["/clips", "/bindings"],
            "DT-21" => [""],
            "DT-22" => [""],
            "DT-23" => ["/events"],
            "DT-24" => ["/obligations/0"],
            "DT-25" => [""],
            "DT-26" => ["/fixtureCatalog", "/fixtureResources"],
            "DT-27" => ["/guides", "/application", "/platformRecords"],
            _ => throw new FormatException(message: "unknown finite completed selectors"),
        };
    }

    private static string[] CompletedSelectorsAU(string id)
    {
        return id switch
        {
            "AU-01" => ["/categories/0"],
            "AU-02" => ["/categories/1"],
            "AU-03" => ["/categories/2"],
            "AU-04" => ["/categories/3"],
            "AU-05" => ["/categories/4"],
            "AU-06" => ["/categories/5"],
            "AU-07" => ["/categories/6"],
            "AU-08" => ["/categories/7"],
            "AU-09" => ["/categories/8"],
            "AU-10" => ["/categories/9"],
            "AU-11" => ["/categories/10"],
            "AU-12" => ["/categories/11"],
            "AU-13" => ["/categories/12"],
            "AU-14" => ["/categories/13"],
            "AU-15" => ["/categories/14"],
            "AU-16" => ["/events"],
            "AU-17" => ["/events"],
            "AU-18" => ["/events"],
            "AU-19" => ["/events"],
            "AU-20" => ["/events"],
            "AU-21" => ["/events"],
            "AU-22" => ["/events"],
            "AU-23" => ["/events"],
            "AU-24" => ["/events"],
            "AU-25" => ["/events"],
            "AU-26" => ["/events"],
            "AU-27" => ["/events"],
            "AU-28" => ["/events"],
            "AU-29" => ["/events"],
            "AU-30" => ["/events"],
            _ => throw new FormatException(message: "unknown finite completed selectors"),
        };
    }

    private static string[] CompletedSelectorsCH(string id)
    {
        return id switch
        {
            "CH-01" => ["/bodies/0"],
            "CH-02" => ["/bodies/1"],
            "CH-03" => ["/bodies/2"],
            "CH-04" => ["/bodies/0"],
            "CH-05" => ["/bodies/1"],
            "CH-06" => ["/bodies/0"],
            "CH-07" => ["/bodies/1"],
            "CH-08" => ["/bodies/2"],
            "CH-09" => ["/obligations/0"],
            "CH-10" => ["/obligations/0"],
            "CH-11" => ["/obligations/1"],
            "CH-12" => ["/players", "/shapePolygons", "/controlTransfer"],
            "CH-13" => ["/obligations/2"],
            _ => throw new FormatException(message: "unknown finite completed selectors"),
        };
    }

    private static string[] CompletedSelectorsBL(string id)
    {
        return id switch
        {
            "BL-01" => ["/tiers/0"],
            "BL-02" => ["/tiers/1"],
            "BL-03" => ["/tiers/2"],
            "BL-04" => ["/tiers/0"],
            "BL-05" => ["/tiers/1"],
            "BL-06" => ["/tiers/2"],
            "BL-07" => ["/tiers/3"],
            "BL-08" => ["/tiers/4"],
            "BL-09" => ["/tiers/5"],
            "BL-10" => ["/walls", "/towers"],
            "BL-11" => ["/frames", "/parts"],
            "BL-12" => ["/frames", "/parts"],
            "BL-13" => ["/stash"],
            "BL-14" => ["/layouts"],
            "BL-15" => ["/obligations/0"],
            "BL-16" => ["/obligations/0"],
            _ => throw new FormatException(message: "unknown finite completed selectors"),
        };
    }

    private static string[] CompletedSelectorsIT(string id)
    {
        return id switch
        {
            "IT-01" => ["/items/0"],
            "IT-02" => ["/items/1"],
            "IT-03" => ["/items/2"],
            "IT-04" => ["/items/3"],
            "IT-05" => ["/items/4"],
            "IT-06" => ["/items/5"],
            "IT-07" => ["/items/6"],
            "IT-08" => ["/items/7"],
            "IT-09" => ["/items/8"],
            "IT-10" => ["/items/9"],
            "IT-11" => ["/items/0"],
            "IT-12" => ["/items/1"],
            "IT-13" => ["/items/2"],
            "IT-14" => ["/items/3"],
            "IT-15" => ["/items/4"],
            "IT-16" => ["/items/5"],
            "IT-17" => ["/items/6"],
            "IT-18" => ["/items/7"],
            "IT-19" => ["/items/8"],
            "IT-20" => ["/items/9"],
            "IT-21" => ["/items/10"],
            "IT-22" => ["/items/11"],
            "IT-23" => ["/items/12"],
            "IT-24" => ["/items/13"],
            _ => throw new FormatException(message: "unknown finite completed selectors"),
        };
    }

    private static string[] CompletedSelectorsTXT(string id)
    {
        return id switch
        {
            "TXT-01" => [""],
            "TXT-02" => [""],
            _ => throw new FormatException(message: "unknown finite completed selectors"),
        };
    }

    private static string[] CompletedSelectorsAN(string id)
    {
        return id switch
        {
            "AN-01" => ["/obligations/0"],
            "AN-02" => ["/obligations/1"],
            "AN-03" => ["/obligations/2"],
            "AN-04" => ["/obligations/3"],
            "AN-05" => ["/obligations/4"],
            "AN-06" => ["/obligations/5"],
            "AN-07" => ["/obligations/0"],
            "AN-08" => ["/obligations/1"],
            "AN-09" => ["/obligations/3"],
            "AN-10" => ["/obligations/0"],
            "AN-11" => ["/obligations/1"],
            "AN-12" => ["/obligations/2"],
            "AN-13" => ["/obligations/3"],
            "AN-14" => ["/obligations/4"],
            "AN-15" => ["/obligations/5"],
            "AN-16" => ["/obligations/6"],
            "AN-17" => ["/obligations/4"],
            "AN-18" => ["/obligations/1"],
            _ => throw new FormatException(message: "unknown finite completed selectors"),
        };
    }

    private static string[] CompletedSelectorsEN(string id)
    {
        return id switch
        {
            "EN-01" => ["/obligations/1"],
            "EN-02" => ["/obligations/2"],
            "EN-03" => ["/obligations/3"],
            "EN-04" => ["/obligations/4"],
            "EN-05" => ["/obligations/5"],
            "EN-06" => ["/obligations/6"],
            "EN-07" => ["/obligations/7"],
            "EN-08" => ["/obligations/8"],
            "EN-09" => ["/obligations/9"],
            "EN-10" => ["/obligations/10"],
            "EN-11" => ["/obligations/11"],
            _ => throw new FormatException(message: "unknown finite completed selectors"),
        };
    }

    private static string[] CompletedSelectorsFX(string id)
    {
        return id switch
        {
            "FX-01" => ["/obligations/1"],
            "FX-02" => ["/obligations/2"],
            "FX-03" => ["/obligations/3"],
            "FX-04" => ["/obligations/4"],
            "FX-05" => ["/obligations/5"],
            "FX-06" => ["/obligations/6"],
            "FX-07" => ["/obligations/7"],
            "FX-08" => ["/obligations/8"],
            "FX-09" => ["/obligations/9"],
            "FX-10" => ["/obligations/10"],
            "FX-11" => ["/obligations/11"],
            "FX-12" => ["/obligations/12"],
            _ => throw new FormatException(message: "unknown finite completed selectors"),
        };
    }

    private static string[] CompletedSelectorsUI(string id)
    {
        return id switch
        {
            "UI-01" => ["/obligations/0"],
            "UI-02" => ["/obligations/1"],
            "UI-03" => ["/obligations/0"],
            "UI-04" => ["/obligations/1"],
            "UI-05" => ["/obligations/0"],
            "UI-06" => ["/obligations/0"],
            "UI-07" => ["/obligations/2"],
            "UI-08" => ["/obligations/3"],
            "UI-09" => ["/obligations/0"],
            "UI-10" => ["/obligations/1"],
            "UI-11" => ["/obligations/2"],
            "UI-12" => ["/obligations/1"],
            "UI-13" => ["/obligations/2"],
            "UI-14" => ["/obligations/1"],
            "UI-15" => ["/obligations/2"],
            "UI-16" => ["/obligations/0"],
            "UI-17" => ["/obligations/1"],
            "UI-18" => ["/obligations/2"],
            "UI-19" => ["/obligations/3"],
            "UI-20" => ["/obligations/0"],
            "UI-21" => ["/obligations/1"],
            "UI-22" => ["/obligations/3"],
            "UI-23" => ["/obligations/4"],
            "UI-24" => ["/obligations/5"],
            "UI-25" => ["/obligations/0"],
            "UI-26" => ["/obligations/2"],
            "UI-27" => ["/obligations/1"],
            _ => throw new FormatException(message: "unknown finite completed selectors"),
        };
    }
}
