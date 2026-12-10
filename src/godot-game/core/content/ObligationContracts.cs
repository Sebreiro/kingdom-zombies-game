using System;

namespace KingdomZombies.Core.Content;

/// <summary>
/// Names the typed source contract of every required obligation, by obligation domain.
/// </summary>
internal static class ObligationContracts
{
    internal static string CompletedKind(string id)
    {
        return id.Split(separator: '-')[0] switch
        {
            "CH" or "AN" or "IT" => CompletedKindActors(id: id),
            "BL" or "EN" or "FX" => CompletedKindWorld(id: id),
            "UI" => CompletedKindUi(id: id),
            "AU" => CompletedKindAudio(id: id),
            "DT" or "TXT" => CompletedKindData(id: id),
            _ => throw new FormatException(message: "unknown completed obligation domain"),
        };
    }

    private static string CompletedKindActors(string id)
    {
        return id switch
        {
            "CH-01" => "body-parts-v1",
            "CH-02" => "body-parts-v1",
            "CH-03" => "body-parts-v1",
            "CH-04" => "body-parts-v1",
            "CH-05" => "body-parts-v1",
            "CH-08" => "body-parts-v1",
            "CH-06" => "body-parts-v1",
            "CH-07" => "body-parts-v1",
            "IT-01" => "item-parts-v1",
            "IT-02" => "item-parts-v1",
            "IT-03" => "item-parts-v1",
            "IT-04" => "item-parts-v1",
            "IT-05" => "item-parts-v1",
            "IT-06" => "item-parts-v1",
            "IT-07" => "item-parts-v1",
            "IT-08" => "item-parts-v1",
            "IT-09" => "item-parts-v1",
            "IT-10" => "item-parts-v1",
            "IT-11" => "item-parts-v1",
            "IT-12" => "item-parts-v1",
            "IT-13" => "item-parts-v1",
            "IT-14" => "item-parts-v1",
            "IT-15" => "item-parts-v1",
            "IT-16" => "item-parts-v1",
            "IT-17" => "item-parts-v1",
            "IT-18" => "item-parts-v1",
            "IT-19" => "item-parts-v1",
            "IT-20" => "item-parts-v1",
            "IT-21" => "item-parts-v1",
            "IT-22" => "item-parts-v1",
            "IT-23" => "item-parts-v1",
            "IT-24" => "item-parts-v1",
            "AN-01" => "animation-v1",
            "AN-02" => "animation-v1",
            "AN-03" => "animation-v1",
            "AN-04" => "animation-v1",
            "AN-05" => "animation-v1",
            "AN-06" => "animation-v1",
            "AN-07" => "animation-v1",
            "AN-08" => "animation-v1",
            "AN-10" => "animation-v1",
            "AN-11" => "animation-v1",
            "AN-12" => "animation-v1",
            "AN-13" => "animation-v1",
            "AN-14" => "animation-v1",
            "AN-15" => "animation-v1",
            "AN-16" => "animation-v1",
            "CH-10" => "world-parts-v1",
            "CH-11" => "world-parts-v1",
            "CH-13" => "world-parts-v1",
            "AN-09" => "world-parts-v1",
            "AN-17" => "world-parts-v1",
            "CH-09" => "world-parts-v1",
            "AN-18" => "world-parts-v1",
            "CH-12" => "player-identities-v1",
            _ => throw new FormatException(message: "unknown exact completed source contract"),
        };
    }

    private static string CompletedKindWorld(string id)
    {
        return id switch
        {
            "BL-04" => "structure-parts-v1",
            "BL-05" => "structure-parts-v1",
            "BL-06" => "structure-parts-v1",
            "BL-07" => "structure-parts-v1",
            "BL-08" => "structure-parts-v1",
            "BL-09" => "structure-parts-v1",
            "BL-01" => "structure-parts-v1",
            "BL-02" => "structure-parts-v1",
            "BL-03" => "structure-parts-v1",
            "BL-15" => "world-parts-v1",
            "EN-01" => "world-parts-v1",
            "EN-02" => "world-parts-v1",
            "EN-03" => "world-parts-v1",
            "EN-04" => "world-parts-v1",
            "EN-05" => "world-parts-v1",
            "EN-06" => "world-parts-v1",
            "EN-07" => "world-parts-v1",
            "EN-08" => "world-parts-v1",
            "EN-09" => "world-parts-v1",
            "EN-10" => "world-parts-v1",
            "EN-11" => "world-parts-v1",
            "BL-16" => "world-parts-v1",
            "FX-01" => "world-parts-v1",
            "FX-02" => "world-parts-v1",
            "FX-03" => "world-parts-v1",
            "FX-04" => "world-parts-v1",
            "FX-05" => "world-parts-v1",
            "FX-06" => "world-parts-v1",
            "FX-07" => "world-parts-v1",
            "FX-08" => "world-parts-v1",
            "FX-09" => "world-parts-v1",
            "FX-10" => "world-parts-v1",
            "FX-11" => "world-parts-v1",
            "FX-12" => "world-parts-v1",
            "BL-10" => "world-assembly-v1",
            "BL-11" => "world-assembly-v1",
            "BL-12" => "world-assembly-v1",
            "BL-13" => "world-assembly-v1",
            "BL-14" => "world-assembly-v1",
            _ => throw new FormatException(message: "unknown exact completed source contract"),
        };
    }

    private static string CompletedKindUi(string id)
    {
        return id switch
        {
            "UI-01" => "native-layout-v1",
            "UI-02" => "native-layout-v1",
            "UI-03" => "native-layout-v1",
            "UI-04" => "native-layout-v1",
            "UI-07" => "native-layout-v1",
            "UI-08" => "native-layout-v1",
            "UI-05" => "native-layout-v1",
            "UI-12" => "native-layout-v1",
            "UI-13" => "native-layout-v1",
            "UI-06" => "native-layout-v1",
            "UI-14" => "native-layout-v1",
            "UI-15" => "native-layout-v1",
            "UI-16" => "native-layout-v1",
            "UI-17" => "native-layout-v1",
            "UI-18" => "native-layout-v1",
            "UI-19" => "native-layout-v1",
            "UI-20" => "native-layout-v1",
            "UI-21" => "native-layout-v1",
            "UI-26" => "native-layout-v1",
            "UI-09" => "native-layout-v1",
            "UI-10" => "native-layout-v1",
            "UI-11" => "native-layout-v1",
            "UI-22" => "native-layout-v1",
            "UI-23" => "native-layout-v1",
            "UI-24" => "native-layout-v1",
            "UI-25" => "native-layout-v1",
            "UI-27" => "native-layout-v1",
            _ => throw new FormatException(message: "unknown exact completed source contract"),
        };
    }

    private static string CompletedKindAudio(string id)
    {
        return id switch
        {
            "AU-01" => "audio-bank-v1",
            "AU-02" => "audio-bank-v1",
            "AU-03" => "audio-bank-v1",
            "AU-04" => "audio-bank-v1",
            "AU-05" => "audio-bank-v1",
            "AU-06" => "audio-bank-v1",
            "AU-07" => "audio-bank-v1",
            "AU-08" => "audio-bank-v1",
            "AU-09" => "audio-bank-v1",
            "AU-10" => "audio-bank-v1",
            "AU-11" => "audio-bank-v1",
            "AU-12" => "audio-bank-v1",
            "AU-13" => "audio-bank-v1",
            "AU-14" => "audio-bank-v1",
            "AU-15" => "audio-bank-v1",
            "AU-16" => "audio-events-v1",
            "AU-17" => "audio-events-v1",
            "AU-18" => "audio-events-v1",
            "AU-19" => "audio-events-v1",
            "AU-20" => "audio-events-v1",
            "AU-21" => "audio-events-v1",
            "AU-22" => "audio-events-v1",
            "AU-23" => "audio-events-v1",
            "AU-24" => "audio-events-v1",
            "AU-25" => "audio-events-v1",
            "AU-26" => "audio-events-v1",
            "AU-27" => "audio-events-v1",
            "AU-28" => "audio-events-v1",
            "AU-29" => "audio-events-v1",
            "AU-30" => "audio-events-v1",
            _ => throw new FormatException(message: "unknown exact completed source contract"),
        };
    }

    private static string CompletedKindData(string id)
    {
        return id switch
        {
            "DT-05" => "authored-domain-v1",
            "DT-08" => "authored-domain-v1",
            "DT-06" => "authored-domain-v1",
            "DT-04" => "authored-domain-v1",
            "DT-07" => "authored-domain-v1",
            "DT-25" => "authored-domain-v1",
            "DT-09" => "authored-domain-v1",
            "DT-15" => "authored-domain-v1",
            "DT-17" => "authored-domain-v1",
            "DT-01" => "authored-domain-v1",
            "DT-16" => "authored-domain-v1",
            "DT-10" => "authored-domain-v1",
            "DT-03" => "authored-domain-v1",
            "DT-02" => "authored-domain-v1",
            "DT-11" => "authored-domain-v1",
            "DT-13" => "authored-domain-v1",
            "DT-14" => "authored-domain-v1",
            "DT-12" => "authored-domain-v1",
            "TXT-01" => "text-catalog-v1",
            "TXT-02" => "text-catalog-v1",
            "DT-24" => "compatibility-v1",
            "DT-18" => "designer-documentation-v1",
            "DT-19" => "source-provenance-composition-v1",
            "DT-20" => "animation-library-v1",
            "DT-21" => "world-assembly-library-v1",
            "DT-22" => "native-layout-library-v1",
            "DT-23" => "audio-event-library-v1",
            "DT-26" => "fixture-catalog-v1",
            "DT-27" => "desktop-source-v1",
            _ => throw new FormatException(message: "unknown exact completed source contract"),
        };
    }
}
