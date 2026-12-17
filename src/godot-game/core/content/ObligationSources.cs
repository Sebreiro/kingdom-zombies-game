using System;

namespace KingdomZombies.Core.Content;

/// <summary>
/// Names the primary source document of every required obligation, by obligation domain.
/// </summary>
internal static class ObligationSources
{
    internal static string CompletedPrimary(string id)
    {
        return id.Split(separator: '-')[0] switch
        {
            "CH" or "AN" or "IT" => CompletedPrimaryActors(id: id),
            "BL" or "EN" or "FX" => CompletedPrimaryWorld(id: id),
            "UI" => CompletedPrimaryUi(id: id),
            "AU" => CompletedPrimaryAudio(id: id),
            "DT" or "TXT" => CompletedPrimaryData(id: id),
            _ => throw new FormatException(message: "unknown completed obligation domain"),
        };
    }

    private static string CompletedPrimaryActors(string id)
    {
        return id switch
        {
            "CH-01" => "content/packs/bodies-a.json",
            "CH-02" => "content/packs/bodies-a.json",
            "CH-03" => "content/packs/bodies-a.json",
            "CH-04" => "content/packs/bodies-b.json",
            "CH-05" => "content/packs/bodies-b.json",
            "CH-08" => "content/packs/bodies-b.json",
            "CH-06" => "content/packs/bodies-c.json",
            "CH-07" => "content/packs/bodies-c.json",
            "IT-01" => "content/packs/items-01-10.json",
            "IT-02" => "content/packs/items-01-10.json",
            "IT-03" => "content/packs/items-01-10.json",
            "IT-04" => "content/packs/items-01-10.json",
            "IT-05" => "content/packs/items-01-10.json",
            "IT-06" => "content/packs/items-01-10.json",
            "IT-07" => "content/packs/items-01-10.json",
            "IT-08" => "content/packs/items-01-10.json",
            "IT-09" => "content/packs/items-01-10.json",
            "IT-10" => "content/packs/items-01-10.json",
            "IT-11" => "content/packs/items-11-24.json",
            "IT-12" => "content/packs/items-11-24.json",
            "IT-13" => "content/packs/items-11-24.json",
            "IT-14" => "content/packs/items-11-24.json",
            "IT-15" => "content/packs/items-11-24.json",
            "IT-16" => "content/packs/items-11-24.json",
            "IT-17" => "content/packs/items-11-24.json",
            "IT-18" => "content/packs/items-11-24.json",
            "IT-19" => "content/packs/items-11-24.json",
            "IT-20" => "content/packs/items-11-24.json",
            "IT-21" => "content/packs/items-11-24.json",
            "IT-22" => "content/packs/items-11-24.json",
            "IT-23" => "content/packs/items-11-24.json",
            "IT-24" => "content/packs/items-11-24.json",
            "AN-01" => "content/animation/locomotion-melee.json",
            "AN-02" => "content/animation/locomotion-melee.json",
            "AN-03" => "content/animation/locomotion-melee.json",
            "AN-04" => "content/animation/locomotion-melee.json",
            "AN-05" => "content/animation/locomotion-melee.json",
            "AN-06" => "content/animation/locomotion-melee.json",
            "AN-07" => "content/animation/bow.json",
            "AN-08" => "content/animation/bow.json",
            "AN-10" => "content/animation/work-special.json",
            "AN-11" => "content/animation/work-special.json",
            "AN-12" => "content/animation/work-special.json",
            "AN-13" => "content/animation/work-special.json",
            "AN-14" => "content/animation/work-special.json",
            "AN-15" => "content/animation/work-special.json",
            "AN-16" => "content/animation/work-special.json",
            "CH-10" => "content/packs/corpses-wildlife.json",
            "CH-11" => "content/packs/corpses-wildlife.json",
            "CH-13" => "content/packs/corpses-wildlife.json",
            "AN-09" => "content/packs/corpses-wildlife.json",
            "AN-17" => "content/packs/corpses-wildlife.json",
            "CH-09" => "content/packs/guards.json",
            "AN-18" => "content/packs/guards.json",
            "CH-12" => "content/packs/player-identities.json",
            _ => throw new FormatException(message: "unknown exact completed source contract"),
        };
    }

    private static string CompletedPrimaryWorld(string id)
    {
        return id switch
        {
            "BL-04" => "content/packs/defenses.json",
            "BL-05" => "content/packs/defenses.json",
            "BL-06" => "content/packs/defenses.json",
            "BL-07" => "content/packs/defenses.json",
            "BL-08" => "content/packs/defenses.json",
            "BL-09" => "content/packs/defenses.json",
            "BL-01" => "content/packs/main-buildings.json",
            "BL-02" => "content/packs/main-buildings.json",
            "BL-03" => "content/packs/main-buildings.json",
            "BL-15" => "content/packs/world.json",
            "EN-01" => "content/packs/world.json",
            "EN-02" => "content/packs/world.json",
            "EN-03" => "content/packs/world.json",
            "EN-04" => "content/packs/world.json",
            "EN-05" => "content/packs/world.json",
            "EN-06" => "content/packs/world.json",
            "EN-07" => "content/packs/world.json",
            "EN-08" => "content/packs/world.json",
            "EN-09" => "content/packs/world.json",
            "EN-10" => "content/packs/world.json",
            "EN-11" => "content/packs/world.json",
            "BL-16" => "content/packs/effects-portals.json",
            "FX-01" => "content/packs/effects-portals.json",
            "FX-02" => "content/packs/effects-portals.json",
            "FX-03" => "content/packs/effects-portals.json",
            "FX-04" => "content/packs/effects-portals.json",
            "FX-05" => "content/packs/effects-portals.json",
            "FX-06" => "content/packs/effects-portals.json",
            "FX-07" => "content/packs/effects-portals.json",
            "FX-08" => "content/packs/effects-portals.json",
            "FX-09" => "content/packs/effects-portals.json",
            "FX-10" => "content/packs/effects-portals.json",
            "FX-11" => "content/packs/effects-portals.json",
            "FX-12" => "content/packs/effects-portals.json",
            "BL-10" => "content/world/map.json",
            "BL-11" => "content/packs/defenses.json",
            "BL-12" => "content/packs/defenses.json",
            "BL-13" => "content/packs/camp-access.json",
            "BL-14" => "content/packs/camp-access.json",
            _ => throw new FormatException(message: "unknown exact completed source contract"),
        };
    }

    private static string CompletedPrimaryUi(string id)
    {
        return id switch
        {
            "UI-01" => "content/packs/ui-kit.json",
            "UI-02" => "content/packs/ui-kit.json",
            "UI-03" => "content/packs/ui-identity.json",
            "UI-04" => "content/packs/ui-identity.json",
            "UI-07" => "content/packs/ui-identity.json",
            "UI-08" => "content/packs/ui-identity.json",
            "UI-05" => "content/packs/ui-inventory.json",
            "UI-12" => "content/packs/ui-inventory.json",
            "UI-13" => "content/packs/ui-inventory.json",
            "UI-06" => "content/packs/ui-legacy-stash.json",
            "UI-14" => "content/packs/ui-legacy-stash.json",
            "UI-15" => "content/packs/ui-legacy-stash.json",
            "UI-16" => "content/packs/ui-camp.json",
            "UI-17" => "content/packs/ui-camp.json",
            "UI-18" => "content/packs/ui-camp.json",
            "UI-19" => "content/packs/ui-camp.json",
            "UI-20" => "content/packs/ui-map-warnings.json",
            "UI-21" => "content/packs/ui-map-warnings.json",
            "UI-26" => "content/packs/ui-map-warnings.json",
            "UI-09" => "content/packs/ui-session.json",
            "UI-10" => "content/packs/ui-session.json",
            "UI-11" => "content/packs/ui-session.json",
            "UI-22" => "content/packs/ui-session.json",
            "UI-23" => "content/packs/ui-session.json",
            "UI-24" => "content/packs/ui-session.json",
            "UI-25" => "content/packs/ui-settings.json",
            "UI-27" => "content/packs/ui-settings.json",
            _ => throw new FormatException(message: "unknown exact completed source contract"),
        };
    }

    private static string CompletedPrimaryAudio(string id)
    {
        return id switch
        {
            "AU-01" => "content/packs/audio-actions.json",
            "AU-02" => "content/packs/audio-actions.json",
            "AU-03" => "content/packs/audio-actions.json",
            "AU-04" => "content/packs/audio-actions.json",
            "AU-05" => "content/packs/audio-actions.json",
            "AU-06" => "content/packs/audio-actions.json",
            "AU-07" => "content/packs/audio-actions.json",
            "AU-08" => "content/packs/audio-actions.json",
            "AU-09" => "content/packs/audio-actions.json",
            "AU-10" => "content/packs/audio-actions.json",
            "AU-11" => "content/packs/audio-actions.json",
            "AU-12" => "content/packs/audio-actions.json",
            "AU-13" => "content/packs/audio-actions.json",
            "AU-14" => "content/packs/audio-actions.json",
            "AU-15" => "content/packs/audio-actions.json",
            "AU-16" => "content/audio/events.json",
            "AU-17" => "content/audio/events.json",
            "AU-18" => "content/audio/events.json",
            "AU-19" => "content/audio/events.json",
            "AU-20" => "content/audio/events.json",
            "AU-21" => "content/audio/events.json",
            "AU-22" => "content/audio/events.json",
            "AU-23" => "content/audio/events.json",
            "AU-24" => "content/audio/events.json",
            "AU-25" => "content/audio/events.json",
            "AU-26" => "content/audio/events.json",
            "AU-27" => "content/audio/events.json",
            "AU-28" => "content/audio/events.json",
            "AU-29" => "content/audio/events.json",
            "AU-30" => "content/audio/events.json",
            _ => throw new FormatException(message: "unknown exact completed source contract"),
        };
    }

    private static string CompletedPrimaryData(string id)
    {
        return id switch
        {
            "DT-05" => "content/config/combat.json",
            "DT-08" => "content/config/food-wildlife.json",
            "DT-06" => "content/config/inventory.json",
            "DT-04" => "content/config/items.json",
            "DT-07" => "content/config/jobs.json",
            "DT-25" => "content/config/local-preferences.json",
            "DT-09" => "content/config/map-sites.json",
            "DT-15" => "content/config/portals-assaults.json",
            "DT-17" => "content/config/presentation.json",
            "DT-01" => "content/config/run.json",
            "DT-16" => "content/config/session-save.json",
            "DT-10" => "content/config/structures.json",
            "DT-03" => "content/config/survivors.json",
            "DT-02" => "content/config/time.json",
            "DT-11" => "content/config/towers.json",
            "DT-13" => "content/config/zombie-loot.json",
            "DT-14" => "content/config/zombie-progression.json",
            "DT-12" => "content/config/zombies.json",
            "TXT-01" => "content/text/en.json",
            "TXT-02" => "content/text/expanded.json",
            "DT-24" => "content/packs/compatibility.json",
            "DT-18" => "content/packs/text-data.json",
            "DT-19" => "content/packs/delivery.json",
            "DT-20" => "content/animation/locomotion-melee.json",
            "DT-21" => "content/world/map.json",
            "DT-22" => "content/packs/ui-kit.json",
            "DT-23" => "content/audio/events.json",
            "DT-26" => "content/packs/delivery.json",
            "DT-27" => "content/packs/delivery.json",
            _ => throw new FormatException(message: "unknown exact completed source contract"),
        };
    }
}
