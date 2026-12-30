using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Core;
using KingdomZombies.Inspection.Fight;
using KingdomZombies.Proofs;

namespace KingdomZombies.Inspection;

/// <summary>Filters, names and describes the hub's resources and remembers the previews that failed.</summary>
internal sealed class InspectionBrowser
{
    internal InspectionBrowser(MainThreadGateway gateway, InspectionLoad load, InspectionPreviews previews,
            Action rows, Action selection)
    {
        _gateway = gateway;
        _load = load;
        _previews = previews;
        _listRows = rows;
        _openSelection = selection;
    }

    internal bool StartupSelection { get; set; } = true;
    internal bool OpenIncomplete { get; private set; } = true;

    internal void ClearErrors()
    {
        _previewErrors.Clear();
    }

    internal void ApplyFilters(string category, ref string selected, bool accepting)
    {
        _gateway.RequireThread();
        if (StartupSelection)
        {
            _load.Selections[category] = selected;
        }

        StartupSelection = false;
        ReconcileSelection(chooseFirst: false, refresh: false, selected: ref selected, accepting: accepting);
    }

    internal void ReconcileSelection(bool chooseFirst, bool refresh, ref string selected, bool accepting)
    {
        string previous = selected;
        _chooseFirst = chooseFirst;
        _listRows();
        if (_load.Pending is null && accepting
                && (refresh || !StringComparer.Ordinal.Equals(x: previous, y: selected)))
        {
            OpenIncomplete = false;
            try
            {
                _openSelection();
            }
            finally
            {
                OpenIncomplete = true;
            }
        }
    }

    internal void ResolveRows(string category, string[] rows, ref string selected)
    {
        bool? chooseFirst = _chooseFirst;
        _chooseFirst = null;
        if (StartupSelection || !chooseFirst.HasValue)
        {
            return;
        }

        string preferred = _load.Selections.GetValueOrDefault(key: category, defaultValue: "");
        selected = rows.Contains(value: preferred, comparer: StringComparer.Ordinal) ? preferred
                : chooseFirst.Value ? rows.FirstOrDefault() ?? "" : "";
        if (preferred.Length == 0 && selected.Length > 0)
        {
            _load.Selections[category] = selected;
        }
    }

    internal List<(string Id, string Text)> VisibleResources(string categoryFilter, string statusFilter,
            string queryFilter)
    {
        string category = categoryFilter is "Register" or "Known issues" ? "" : categoryFilter;
        IEnumerable<string> outputs = _load.Pack.Search(query: "", category: category, status: "");
        IEnumerable<string> expected = _load.Pack.Expected.Where(predicate: pair =>
                category.Length == 0 || StringComparer.Ordinal.Equals(x: ContentPack.Category(id: pair.Key),
                        y: category))
                .Select(selector: pair => pair.Key);
        if ((category is "" or "Items") && HasSourceError(id: "common.bow"))
        {
            outputs = outputs.Append(element: "common.bow");
        }

        var rows = new List<(string Id, string Text)>();
        foreach (string id in outputs.Concat(second: expected).Concat(second: WorldPreview.InspectorIds(
                category: category)).Distinct(comparer: StringComparer.Ordinal)
                .Order(comparer: StringComparer.Ordinal))
        {
            string name = ResourceName(id: id), status = SourceStatus(id: id);
            if ((statusFilter is "All statuses" || StringComparer.Ordinal.Equals(x: statusFilter, y: status))
                    && (id.Contains(value: queryFilter, comparisonType: StringComparison.OrdinalIgnoreCase)
                            || name.Contains(value: queryFilter,
                                    comparisonType: StringComparison.OrdinalIgnoreCase)))
            {
                rows.Add(item: (id, id + " · " + name + " · " + status));
            }
        }

        return rows;
    }

    internal void RecordPreviewError(string? status, ref string selected, ref string[] rows, ref int generation)
    {
        string id = selected;
        if (status is null || SourceStatus(id: id) is "Incomplete"
                || (!status.StartsWith(value: "Error", comparisonType: StringComparison.Ordinal)
                        && !status.StartsWith(value: "Unavailable", comparisonType: StringComparison.Ordinal)))
        {
            return;
        }

        _previewErrors[id] = status.StartsWith(value: "Error", comparisonType: StringComparison.Ordinal)
                ? status : "Error — " + id + " — " + status;
        _listRows();
        if (!StartupSelection && !rows.Contains(value: id, comparer: StringComparer.Ordinal))
        {
            selected = "";
            RetireSelection(generation: ref generation);
        }
    }

    internal string SelectionName(bool found, string selected)
    {
        string id = selected;
        if (_previews.World is not null)
        {
            return "Authored world/item view · " + id;
        }

        string name = found || FightPreview.Handles(id: id) ? ResourceName(id: id)
                : _load.Pack.Expected.GetValueOrDefault(key: id, defaultValue: DataTextPreview.Unknown);
        return id.Length == 0 ? "No resource selected" : name;
    }

    internal string ResourceName(string id)
    {
        return _load.Pack.Entries.TryGetValue(key: id, value: out JsonElement entry)
                ? entry.GetProperty(propertyName: "name").GetString() ?? "Invalid name"
                : _load.Pack.Expected.GetValueOrDefault(key: id, defaultValue: "Authored inspection view")
                        .Split(separator: '\n')[0];
    }

    internal string SourceStatus(string id)
    {
        if (_previewErrors.ContainsKey(key: id) || HasSourceError(id: id))
        {
            return "Error";
        }

        if (_load.Pack.Entries.ContainsKey(key: id))
        {
            return "Partial";
        }

        if (id is "world.assembled" or "world.portals" or "world.effects" or "world.wildlife" or FightPreview.Id)
        {
            string[] paths = id is FightPreview.Id ? [FightRules.CombatPath, FightRules.ZombiesPath]
                    : ["content/fixtures/world-states.json", "content/world/portal-assemblies.json",
                        "content/packs/world.json", "content/world/map.json", "content/packs/effects-portals.json",
                        "content/packs/common.json", "content/audio/events.json", "assets/world/environment.png",
                        "assets/effects/effects.png"];
            if (paths.Any(predicate: path => _load.Pack.Diagnostics.Any(predicate: error =>
                    error.Contains(value: ": res://" + path + ", field ",
                            comparisonType: StringComparison.Ordinal))))
            {
                return "Error";
            }

            if (paths.All(predicate: path => _load.Files.GetValueOrDefault(key: path) is not null))
            {
                return "Partial";
            }
        }

        return "Incomplete";
    }

    internal void RetireSelection(ref int generation)
    {
        _gateway.RequireThread();
        generation++;
        _previews.Retire();
    }

    internal string SelectionStatus(string id)
    {
        if (id.Length == 0)
        {
            return "Unavailable — choose a matching resource";
        }

        return SourceStatus(id: id) switch
        {
            "Partial" => "Partial — validated bytes; native/visual/listening acceptance pending",
            "Error" => _previewErrors.GetValueOrDefault(key: id,
                    defaultValue: "Error — " + id + "; choose another resource or Recheck"),
            _ => "Incomplete — required resource or current evidence missing",
        };
    }

    private readonly MainThreadGateway _gateway;
    private readonly InspectionLoad _load;
    private readonly InspectionPreviews _previews;
    private readonly Action _listRows;
    private readonly Action _openSelection;
    private readonly Dictionary<string, string> _previewErrors = new(comparer: StringComparer.Ordinal);
    private bool? _chooseFirst;

    private bool HasSourceError(string id)
    {
        string prefix = id + ": ";
        string acceptance = id + ": res://" + ContentPack.ExpectedPath + ", field acceptance, value ";
        return _load.Pack.Diagnostics.Any(predicate: error => error.StartsWith(value: prefix,
                comparisonType: StringComparison.Ordinal) && !error.StartsWith(value: acceptance,
                        comparisonType: StringComparison.Ordinal));
    }
}
