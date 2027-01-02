using System;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Json;
using Godot;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Style;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// The target inspection of the inventory workspace: the marker drawn over the selected nearby target in the world, the
/// check that the selected target is still within reach, and the labels and control names of the nearby targets.
/// </summary>
internal sealed class InventoryPaneTarget
{
    internal InventoryPaneTarget(FoundationInventoryWorkspace owner, MainThreadGateway gateway,
            FoundationInventoryInteraction model, InventoryPaneExternal external)
    {
        _owner = owner;
        _gateway = gateway;
        _model = model;
        _external = external;
        _labels = new InventoryTargetLabels(texts: owner.PaneLayout.Texts);
    }

    internal void UpdateTargetMarker(Node2D world)
    {
        _gateway.RequireThread();
        if (!_model.Open || _owner.External is not { } view || _owner.Readback?.World is not { } data
                || WorldTarget(world: data,
                        target: InventoryReadback.ExternalTarget(header: view.Header)) is not { } point)
        {
            RemoveTargetMarker();
            return;
        }

        if (_targetMarker is null)
        {
            _targetMarker = MarkerPolygon();
            world.AddChild(node: _targetMarker);
            var outline = new Line2D
            {
                Name = "NearbyOutline",
                DefaultColor = _targetMarker.Color,
                Width = 1.5f,
                Closed = true,
                Antialiased = true,
            };
            _targetMarker.AddChild(node: outline);
        }

        (string kind, string id) target = InventoryReadback.ExternalTarget(header: view.Header);
        _targetMarker.SetMeta(name: "subject", value: target.id);
        Line2D outlineNode = _targetMarker.GetNode<Line2D>(path: "NearbyOutline");
        if (!StringComparer.Ordinal.Equals(x: outlineNode.GetMeta(name: "kind", @default: "").AsString(),
                y: target.kind))
        {
            (float width, float height) size = OutlineSize(kind: target.kind);
            outlineNode.Points = [new Vector2(x: -size.width, y: -size.height),
                new Vector2(x: size.width, y: -size.height),
                new Vector2(x: size.width, y: 2), new Vector2(x: -size.width, y: 2)];
            outlineNode.SetMeta(name: "kind", value: target.kind);
        }

        _targetMarker.Position = new Vector2(x: (float)((point.x
                - data.GetProperty(propertyName: "OriginX").GetDouble()) * 16 / 1000),
                y: WorldCamera.GroundWorldPixels - (float)((point.y
                        - data.GetProperty(propertyName: "Ground").GetDouble()) * 16 / 1000));
    }

    internal void InspectExternal()
    {
        _gateway.RequireThread();
        if (!_model.External)
        {
            return;
        }

        if (_owner.External is not { } view)
        {
            InspectMissingTarget();
        }
        else
        {
            (string kind, string id) target = InventoryReadback.ExternalTarget(header: view.Header);
            if (_external.ExternalToken != 0 && (_external.ExternalToken != view.Token || _external.Selected != target))
            {
                _external.DepartExternal(keepOpen: true);
            }

            _external.Selected = target;
            _external.Selecting = null;
            _external.ExternalToken = view.Token;
            if (_external.Deposit is { } expected && InventoryReadback.DepositHighlight(header: view.Header,
                    target: expected.target, sequence: expected.sequence) is { } effect)
            {
                _external.Highlight = effect;
                _highlightUntil = Time.GetTicksMsec() + 2000;
                _external.Deposit = null;
                _owner.Dirty = true;
            }
        }

        if (_external.Highlight.HasValue && Time.GetTicksMsec() >= _highlightUntil)
        {
            _external.Highlight = null;
            _owner.Dirty = true;
        }
    }

    internal void RemoveTargetMarker()
    {
        _gateway.RequireThread();
        if (_targetMarker is not null)
        {
            _targetMarker.GetParent()?.RemoveChild(node: _targetMarker);
            _targetMarker.QueueFree();
            _targetMarker = null;
        }
    }

    /// <summary>Gets the name of a nearby target for the player. It never holds the target's id.</summary>
    internal string TargetLabel((string kind, string id) target)
    {
        return _labels.Label(target: target, readback: _owner.Readback);
    }

    internal static string TargetControl((string kind, string id) target)
    {
        return "NearbyChoice_" + (target.kind is "Stash" ? "Stash" : target.kind + "_"
                + Convert.ToHexString(inArray: Encoding.UTF8.GetBytes(s: target.id)));
    }

    internal static string Count(int value)
    {
        return value.ToString(provider: CultureInfo.InvariantCulture);
    }

    /// <summary>Just below the full-screen layer (50), so the marker stays in the world behind the backdrop.</summary>
    private const int MarkerLayer = 49;

    private readonly FoundationInventoryWorkspace _owner;
    private readonly MainThreadGateway _gateway;
    private readonly FoundationInventoryInteraction _model;
    private readonly InventoryPaneExternal _external;
    private readonly InventoryTargetLabels _labels;
    private Polygon2D? _targetMarker;
    private ulong _highlightUntil;

    private void InspectMissingTarget()
    {
        if (_external.LootGone)
        {
            _external.DepartExternal(keepOpen: false);
            return;
        }

        if (_external.Selected is not { } target || _owner.View(scope: "nearby") is not { } current)
        {
            return;
        }

        bool available = current.Header.GetProperty(propertyName: "SelectedToken").GetInt64()
                == _external.ExternalToken;
        bool lost = !available || current.Header.GetProperty(propertyName: "Availability").GetString() is "AccessLost";
        if (!lost || _external.Selecting.HasValue && _external.Selecting != target)
        {
            if (!_external.Selecting.HasValue)
            {
                _external.ClearExternalPreview();
            }
            return;
        }

        bool siblings = _external.OfferedCount > 0;
        bool disappeared = target.kind is "Corpse" or "Pile" && _owner.Readback?.World is { } world
                && WorldTarget(world: world, target: target) is null;
        string text = _owner.PaneLayout.Texts.Format(id: disappeared ? "inventory.target.gone" : "inventory.target.far",
                arguments: CampCopyArgument.Label(name: "name", value: TargetLabel(target: target)));
        _external.DepartExternal(keepOpen: siblings);
        _external.Selected = null;
        _external.Selecting = null;
        _external.ExternalToken = 0;
        _external.Deposit = null;
        _external.NearbyFeedback(text: text);
        if (!siblings && !disappeared)
        {
            _owner.PanePopup.ShowNotice(text: _owner.PaneLayout.Texts.Text(id: "inventory.blocked.access"));
        }
    }

    private static (float width, float height) OutlineSize(string kind)
    {
        return kind switch
        {
            "Npc" => (15, 42),
            "Corpse" => (22, 12),
            _ => (12, 10),
        };
    }

    private static (double x, double y)? WorldTarget(JsonElement world, (string kind, string id) target)
    {
        string scope = target.kind switch { "Npc" => "Actors", "Corpse" => "Corpses", _ => "Loot" };
        JsonElement row = world.GetProperty(propertyName: scope).EnumerateArray().FirstOrDefault(predicate: entry =>
                StringComparer.Ordinal.Equals(x: entry.GetProperty(propertyName: "Id").GetString(), y: target.id));
        return row.ValueKind == JsonValueKind.Object ? (row.GetProperty(propertyName: "X").GetDouble(),
                row.GetProperty(propertyName: "Y").GetDouble())
                : target.kind is "Corpse" ? HostileRows.Place(world: world, corpse: target.id) : null;
    }

    private Polygon2D MarkerPolygon()
    {
        _gateway.RequireThread();
        return new Polygon2D
        {
            Name = "NearbySelection",
            Polygon = [new Vector2(x: -9, y: -17), new Vector2(x: 0, y: -12),
                new Vector2(x: 9, y: -17), new Vector2(x: 0, y: -7)],
            Color = StylePalette.Accent,
            ZIndex = MarkerLayer,
        };
    }
}
