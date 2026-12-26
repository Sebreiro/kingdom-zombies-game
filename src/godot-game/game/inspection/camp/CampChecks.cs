using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using static KingdomZombies.Inspection.Camp.CampJson;

namespace KingdomZombies.Inspection.Camp;

/// <summary>Validates the camp panel and map documents and the samples that the inspection layouts project.</summary>
internal sealed class CampChecks
{
    internal CampChecks(JsonElement data, JsonElement definitions, JsonElement icons)
    {
        _data = data;
        _definitions = definitions;
        _icons = icons;
    }

    internal void ValidateMapDefinitions(JsonElement map)
    {
        Require(condition: Same(left: Text(value: _data, key: "id"), right: "map-spectator-warnings")
                && _data.GetProperty(propertyName: "sampleDataOnly").GetBoolean()
                && !_data.GetProperty(propertyName: "gameplayTransactions").GetBoolean(), code: "CAMP_MAP_SCOPE");
        foreach (string key in new[] { "portals", "players", "notifications", "defenses" })
        {
            Unique(rows: _definitions.GetProperty(propertyName: key));
        }

        JsonElement portals = _definitions.GetProperty(propertyName: "portals");
        Require(condition: portals.GetArrayLength() == 6, code: "CAMP_MAP_PORTALS");
        foreach (JsonElement portal in portals.EnumerateArray())
        {
            JsonElement actual = Find(rows: map.GetProperty(propertyName: "portals"),
                    id: Text(value: portal, key: "id"));
            Require(condition: portal.GetProperty(propertyName: "x").GetInt32()
                    == actual.GetProperty(propertyName: "x").GetInt32(), code: "CAMP_MAP_POSITION");
        }

        JsonElement players = _definitions.GetProperty(propertyName: "players");
        Require(condition: players.GetArrayLength() == 4, code: "CAMP_MAP_PLAYERS");
        foreach (JsonElement player in players.EnumerateArray())
        {
            JsonElement canonical = Find(rows: _icons.GetProperty(propertyName: "players"),
                    id: Text(value: player, key: "id"));
            foreach (string key in new[] { "number", "name", "shape", "color" })
            {
                Require(condition: Same(left: Text(value: player, key: key), right: Text(value: canonical,
                        key: key)), code: "CAMP_MAP_IDENTITY");
            }
        }

        foreach (JsonElement defense in _definitions.GetProperty(propertyName: "defenses").EnumerateArray())
        {
            string id = Text(value: defense, key: "id");
            JsonElement actual = Find(rows: map.GetProperty(propertyName: id.Contains(value: ".wall.",
                    comparisonType: StringComparison.Ordinal) ? "walls" : "towers"), id: id);
            Require(condition: defense.GetProperty(propertyName: "x").GetInt32()
                    == actual.GetProperty(propertyName: "x").GetInt32(), code: "CAMP_MAP_DEFENSE");
        }

        foreach (JsonElement notification in _definitions.GetProperty(propertyName: "notifications").EnumerateArray())
        {
            Text(value: notification, key: "text");
        }
    }

    internal void ValidateMapState(JsonElement state)
    {
        Text(value: state, key: "id");
        Text(value: state, key: "reason");
        Text(value: state, key: "succession");
        Require(condition: Text(value: state, key: "fixture") is "empty" or "loading" or "error" or "populated"
                or "partial" or "overflow" or "long-text", code: "CAMP_MAP_FIXTURE");
        Require(condition: Text(value: state, key: "ordinaryPanel") is "Inventory" or "People" or "Sale"
                or "Site" or "Rally", code: "CAMP_MAP_PANEL");
        Require(condition: Text(value: state, key: "mode") is "minimap" or "expanded", code: "CAMP_MAP_VIEW");
        state.GetProperty(propertyName: "muted").GetBoolean();
        state.GetProperty(propertyName: "eligible").GetBoolean();
        Number(value: state, key: "exploredFrom", minimum: -320, maximum: 320);
        Number(value: state, key: "exploredTo", minimum: -320, maximum: 320);
        Require(condition: state.GetProperty(propertyName: "exploredFrom").GetInt32()
                <= state.GetProperty(propertyName: "exploredTo").GetInt32(), code: "CAMP_MAP_EXPLORED");
        foreach (string key in new[] { "portals", "players", "notifications", "defenses" })
        {
            JsonElement events = state.GetProperty(propertyName: key);
            Require(condition: events.GetArrayLength() <= 128, code: "CAMP_MAP_ROWS");
            var ids = new HashSet<string>(comparer: StringComparer.Ordinal);
            foreach (JsonElement row in events.EnumerateArray())
            {
                string id = Text(value: row, key: "id");
                Require(condition: ids.Add(item: id), code: "CAMP_DUPLICATE_ID");
                Find(rows: _definitions.GetProperty(propertyName: key), id: id);
                if (key is "portals")
                {
                    row.GetProperty(propertyName: "known").GetBoolean();
                    Require(condition: Text(value: row, key: "state") is "active" or "destroyed",
                            code: "CAMP_MAP_PORTAL_STATE");
                }

                if (key is "players" or "defenses")
                {
                    Number(value: row, key: "x", minimum: -320, maximum: 320);
                    Number(value: row, key: "quantity", minimum: 0, maximum: 1000000);
                }
            }
        }

        Find(rows: _definitions.GetProperty(propertyName: "players"), id: Text(value: state, key: "follow"));
    }

    internal void ValidateDefinitions(JsonElement items, JsonElement main, JsonElement defenses, JsonElement map)
    {
        Require(condition: Same(left: Text(value: _data, key: "id"), right: "camp-panels")
                && _data.GetProperty(propertyName: "sampleDataOnly").GetBoolean()
                && !_data.GetProperty(propertyName: "gameplayTransactions").GetBoolean(), code: "CAMP_SCOPE");
        ValidateRoles();
        ValidateBuildings();
        ValidateFoods(items: items);
        ValidateStructures(main: main, defenses: defenses);
        foreach (JsonElement tier in main.GetProperty(propertyName: "tierDefinitions").EnumerateArray())
        {
            int level = Number(value: tier, key: "tier", minimum: 1, maximum: 3);
            Require(condition: tier.GetProperty(propertyName: "seats").GetInt32()
                    == _definitions.GetProperty(propertyName: "fireside")[level - 1].GetInt32()
                    && _definitions.GetProperty(propertyName: "places")[level - 1].GetInt32()
                            == CampLayouts.Capacity(completedTier: level, pendingTier: 0),
                    code: "CAMP_CAPACITY_BASELINE");
        }

        Require(condition: map.GetProperty(propertyName: "portals").GetArrayLength() == 6,
                code: "CAMP_WORLD_BASELINE");
    }

    internal void Validate(JsonElement state)
    {
        Text(value: state, key: "id");
        Text(value: state, key: "name");
        string surface = Text(value: state, key: "surface");
        Text(value: state, key: surface is "people" or CampSiteSample.Surface ? "description" : "reason");
        Number(value: state, key: "personalCash", minimum: 0, maximum: 100000000);
        switch (surface)
        {
            case "people": ValidatePeople(state: state); break;
            case "sale": ValidateSale(state: state); break;
            case "site": ValidateSite(state: state); break;
            case "rally": ValidateRally(state: state); break;
            case CampSiteSample.Surface: ValidateBuilding(state: state); break;
            default: throw new InvalidDataException(message: "CAMP_SURFACE");
        }
    }

    internal void ValidateIconDefinitions()
    {
        foreach (string id in new[] { "IT-08", "IT-09", "IT-10" })
        {
            JsonElement icon = Find(rows: _icons, id: id);
            int[] rectangle = [.. icon.GetProperty(propertyName: "atlasRect").EnumerateArray()
                    .Select(selector: number => number.GetInt32())];
            string path = Text(value: icon, key: "texture");
            Require(condition: path is "assets/equipment/items-01-10.png" or "assets/equipment/items-11-24.png"
                    && rectangle.Length == 4 && rectangle[0] >= 0 && rectangle[1] >= 0
                    && rectangle[2] > 0 && rectangle[3] > 0 && rectangle[0] + rectangle[2] <= 1024
                    && rectangle[1] + rectangle[3] <= 1024, code: "CAMP_ICON_DOMAIN");
        }
    }

    private readonly JsonElement _data;
    private readonly JsonElement _definitions;
    private readonly JsonElement _icons;

    /// <summary>
    /// Pins the eight jobs in their order with the price and with whether the job needs a tool, and the numbers of the
    /// recruit.
    /// </summary>
    private void ValidateRoles()
    {
        JsonElement roles = _definitions.GetProperty(propertyName: "roles");
        Unique(rows: roles);
        (string id, int price, bool tool)[] jobs =
        [
            ("unassigned", 0, false), ("gatherer", 8, false), ("hunter", 15, true), ("melee-warrior", 15, true),
            ("warrior-archer", 15, true), ("worker", 8, true), ("lumberjack", 10, true), ("workshop-master", 12, false),
        ];
        foreach ((string id, int price, bool tool) in jobs)
        {
            JsonElement role = Find(rows: roles, id: id);
            Require(condition: Number(value: role, key: "price", minimum: 0, maximum: 100) == price
                    && role.GetProperty(propertyName: "tool").GetBoolean() == tool, code: "CAMP_ROLE_PRICE");
        }

        Require(condition: roles.EnumerateArray().Select(selector: role => Text(value: role, key: "id"))
                .SequenceEqual(second: jobs.Select(selector: job => job.id), comparer: StringComparer.Ordinal)
                && Number(value: _definitions, key: "recruitPrice", minimum: 1, maximum: 100) == 12
                && Number(value: _definitions, key: "totalCap", minimum: 1, maximum: 100) == 100,
                code: "CAMP_PEOPLE_BASELINE");
    }

    /// <summary>Pins the site and the places or the workers of each level of the three camp buildings.</summary>
    private void ValidateBuildings()
    {
        JsonElement buildings = _definitions.GetProperty(propertyName: "buildings");
        Unique(rows: buildings);
        (string id, string site, string role, int[] sizes)[] expected =
        [
            ("barracks", "left.barracks.1", "", [10, 20, 30]),
            ("sawmill", "right.sawmill.1", "lumberjack", [2, 4, 6]),
            ("workshop", "right.workshop.1", "workshop-master", [1]),
        ];
        Require(condition: buildings.GetArrayLength() == expected.Length, code: "CAMP_BUILDING_BASELINE");
        foreach ((string id, string site, string role, int[] sizes) in expected)
        {
            JsonElement building = Find(rows: buildings, id: id);
            bool job = building.TryGetProperty(propertyName: "role", value: out _);
            Require(condition: Same(left: Text(value: building, key: "site"), right: site)
                    && Same(left: job ? Text(value: building, key: "role") : "", right: role)
                    && building.GetProperty(propertyName: job ? "workers" : "places").EnumerateArray()
                            .Select(selector: size => size.GetInt32()).SequenceEqual(second: sizes),
                    code: "CAMP_BUILDING_BASELINE");
        }
    }

    private void ValidateFoods(JsonElement items)
    {
        JsonElement foods = _definitions.GetProperty(propertyName: "foods");
        Unique(rows: foods);
        Require(condition: foods.GetArrayLength() == 4, code: "CAMP_FOOD_ROSTER");
        foreach (JsonElement food in foods.EnumerateArray())
        {
            string id = Text(value: food, key: "id");
            Require(condition: id is "IT-08" or "IT-09" or "IT-10" or "IT-28", code: "CAMP_FOOD_ID");
            JsonElement actual = Find(rows: items.GetProperty(propertyName: "definitions"), id: id);
            Require(condition: Same(left: Text(value: food, key: "label"), right: Text(value: actual, key: "name"))
                    && Number(value: food, key: "price", minimum: 1, maximum: 4)
                            == (id is "IT-08" or "IT-28" ? 1 : id is "IT-09" ? 2 : 4), code: "CAMP_FOOD_BASELINE");
        }
    }

    private void ValidateStructures(JsonElement main, JsonElement defenses)
    {
        JsonElement structures = _definitions.GetProperty(propertyName: "structures");
        Unique(rows: structures);
        Require(condition: structures.GetArrayLength() == 9, code: "CAMP_STRUCTURE_ROSTER");
        int[] valuations = [100, 300, 800, 20, 80, 220, 40, 130, 310];
        int index = 0;
        foreach (JsonElement definition in structures.EnumerateArray())
        {
            string kind = Text(value: definition, key: "kind");
            int tier = Number(value: definition, key: "tier", minimum: 1, maximum: 3);
            JsonElement prior = kind is "main" ? main.GetProperty(propertyName: "tierDefinitions")[tier - 1]
                    : Find(rows: defenses.GetProperty(propertyName: "tierDefinitions"),
                            id: Text(value: definition, key: "id"));
            foreach (string key in new[] { "health", "price" })
            {
                Require(condition: Number(value: definition, key: key, minimum: 0, maximum: 10000)
                        == prior.GetProperty(propertyName: key).GetInt32(), code: "CAMP_STRUCTURE_BASELINE");
            }

            int valuation = Number(value: definition, key: "valuation", minimum: 1, maximum: 10000);
            Require(condition: valuation == valuations[index++] && Number(value: definition, key: "repair",
                    minimum: 1, maximum: 10000) == (valuation + 1) / 2, code: "CAMP_REPAIR_BASELINE");
        }
    }

    /// <summary>
    /// Reads the sample as a camp and makes its host rows, also those of the moment of the press, so a wrong sample
    /// fails when the hub opens the document and not when somebody opens the state.
    /// </summary>
    private void ValidatePeople(JsonElement state)
    {
        var camp = CampJobSample.Read(definitions: _definitions, state: state);
        _ = CampJobWire.Readback(camp: camp);
        _ = CampJobWire.Readback(camp: camp.AtPress());
    }

    /// <summary>
    /// Reads the sample as a camp with one shown building and makes its host rows, so a wrong sample fails when the hub
    /// opens the document.
    /// </summary>
    private void ValidateBuilding(JsonElement state)
    {
        var site = CampSiteSample.Read(definitions: _definitions, state: state);
        _ = CampJobWire.Readback(camp: site.Camp, site: site);
    }

    private void ValidateSale(JsonElement state)
    {
        JsonElement stock = state.GetProperty(propertyName: "stock");
        Unique(rows: stock);
        Require(condition: stock.GetArrayLength() == 4, code: "CAMP_SALE_ROSTER");
        foreach (JsonElement item in stock.EnumerateArray())
        {
            Find(rows: _definitions.GetProperty(propertyName: "foods"), id: Text(value: item, key: "id"));
            Number(value: item, key: "quantity", minimum: 0, maximum: 1000000);
        }

        JsonElement food = Find(rows: _definitions.GetProperty(propertyName: "foods"),
                id: Text(value: state, key: "food"));
        int quantity = Find(rows: stock, id: Text(value: food, key: "id"))
                .GetProperty(propertyName: "quantity").GetInt32();
        CampLayouts.SaleMoney(stashStock: quantity, selected: Number(value: state, key: "selected", minimum: 0,
                maximum: 1000000), unitPrice: food.GetProperty(propertyName: "price").GetInt32(),
                stashMoney: Number(value: state, key: "stashMoney", minimum: 0, maximum: 100000000),
                carriedFood: Number(value: state, key: "carriedFood", minimum: 0, maximum: 1000000));
        Number(value: state, key: "stockRevision", minimum: 0, maximum: 1000000);
        Number(value: state, key: "quotedRevision", minimum: 0, maximum: 1000000);
    }

    private void ValidateSite(JsonElement state)
    {
        JsonElement definition = Find(rows: _definitions.GetProperty(propertyName: "structures"),
                id: Text(value: state, key: "structure"));
        Number(value: state, key: "health", minimum: 0,
                maximum: definition.GetProperty(propertyName: "health").GetInt32());
        Number(value: state, key: "completedTier", minimum: 0, maximum: 3);
        Number(value: state, key: "pendingTier", minimum: 0, maximum: 3);
        Number(value: state, key: "mainTier", minimum: 1, maximum: 3);
        Number(value: state, key: "workers", minimum: 0, maximum: 3);
        Number(value: state, key: "progress", minimum: 0, maximum: 10000);
        Require(condition: Text(value: state, key: "action") is "build" or "upgrade" or "rebuild" or "repair",
                code: "CAMP_ACTION");
        state.GetProperty(propertyName: "paid").GetBoolean();
        state.GetProperty(propertyName: "safe").GetBoolean();
        Require(condition: state.GetProperty(propertyName: "ruin").GetBoolean()
                == (state.GetProperty(propertyName: "health").GetInt32() == 0), code: "CAMP_RUIN");
    }

    private static void ValidateRally(JsonElement state)
    {
        string side = Text(value: state, key: "side");
        Require(condition: side is "left" or "right", code: "CAMP_RALLY_SIDE");
        int stationed = Number(value: state, key: "stationed", minimum: 0, maximum: 100);
        int ready = Number(value: state, key: "ready", minimum: 0, maximum: 100);
        Require(condition: ready <= stationed && Number(value: state, key: "melee", minimum: 0, maximum: 100)
                + Number(value: state, key: "archer", minimum: 0, maximum: 100) == ready, code: "CAMP_SQUAD");
        JsonElement portal = state.GetProperty(propertyName: "portal");
        Require(condition: portal.ValueKind == JsonValueKind.Null
                || Same(left: portal.GetString() ?? "", right: side + ".portal.1"),
                code: "CAMP_PORTAL_REFERENCE");
        state.GetProperty(propertyName: "active").GetBoolean();
        state.GetProperty(propertyName: "returning").GetBoolean();
    }
}
