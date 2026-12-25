using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Inspection.Rig;
using KingdomZombies.Proofs;

namespace KingdomZombies.Inspection.Viewer;

/// <summary>Owns the corpse, crowd, guard and world scenes of one resource preview.</summary>
internal sealed class ResourceScenes
{
    internal ResourceScenes(MainThreadGateway gateway, string id, Node2D art, float artLeft,
            Func<string, byte[]?> read, Func<string, JsonElement> readJson, ResourceControls controls)
    {
        _gateway = gateway;
        _id = id;
        _art = art;
        _artLeft = artLeft;
        _read = read;
        _readJson = readJson;
        _controls = controls;
    }

    internal string Controller => _world is not null ? "WorldPreview"
            : _crowd is not null ? "CrowdPreview" : _guard is not null ? "GuardPreview" : "CorpsePreview";

    internal string Source => _world is not null ? "content/world/map.json"
            : _guard is not null ? ResourceGuard.Source : "content/fixtures/crowds.json";

    internal JsonElement? CorpseSnapshot => _corpse?.Snapshot;

    internal JsonElement? CrowdSnapshot => _crowd?.Snapshot;

    internal void BuildCorpse()
    {
        _gateway.RequireThread();
        _fixture = _readJson(arg: "content/fixtures/crowds.json");
        _art.Position = new Vector2(x: _artLeft + CompanionOffset + BodyInset, y: 150);
        var owner = new Node2D { Name = "Corpse" };
        _art.AddChild(node: owner);
        _corpse = CorpsePreview.Open(root: owner, gateway: _gateway, read: _read);
        foreach (string state in new[] { "persistent corpse", "current death", "loot pile" })
        {
            _controls.AddState(state: state);
        }

        if (_id is "AN-09")
        {
            var character = new Node2D { Name = "Character", Position = new Vector2(x: -CompanionOffset, y: 0) };
            _art.AddChild(node: character);
            _companion = new RigFigure(parent: character, gateway: _gateway,
                    scenes: new RigScenes(gateway: _gateway, read: _read), body: "CH-01");
            _companion.Node.Position = new Vector2(x: BodyInset, y: BodyHeight);
            _companion.Node.Scale = new Vector2(x: RigScale, y: RigScale);
        }
        else
        {
            var pile = new Node2D { Name = "Pile", Position = new Vector2(x: CompanionOffset, y: 0) };
            _art.AddChild(node: pile);
            _pile = CorpsePreview.Open(root: pile, gateway: _gateway, read: _read);
            JsonElement row = Actor(kind: "pile", index: 1);
            _pile.Restore(body: "pile", kind: "pile", equipment: row.GetProperty(propertyName: "equipment"),
                    selected: false);
        }
    }

    internal void BuildGuard()
    {
        _gateway.RequireThread();
        _guard = new ResourceGuard(gateway: _gateway, art: _art, read: _read,
                definition: DefinitionReader.Read(bytes: _read(arg: ResourceGuard.Source)
                        ?? throw new InvalidDataException(message: "GUARD_DEFINITION_MISSING"), expectedId: "guards"));
        foreach (string state in _id is "AN-18" ? new[] { Release, Hold } : [Hold, Release])
        {
            _controls.AddState(state: state);
        }
    }

    internal void BuildCrowd()
    {
        _gateway.RequireThread();
        _fixture = _readJson(arg: "content/fixtures/crowds.json");
        _crowd = new CrowdPreview(root: _art, gateway: _gateway, read: _read);
        Crowd.Attach();
        if (_id is "CH-12")
        {
            foreach (JsonElement row in _fixture.GetProperty(propertyName: "actors").EnumerateArray()
                    .Where(predicate: row => row.GetProperty(propertyName: "body").GetString() is "CH-01"
                            && row.GetProperty(propertyName: "kind").GetString() is "alive").Take(count: 4))
            {
                _controls.AddState(state: row.GetProperty(propertyName: "id").GetString()
                        ?? throw new InvalidDataException(message: "RESOURCE_ACTOR_ID"));
            }
        }
        else
        {
            JsonElement wildlife = _readJson(arg: "content/packs/player-identities.json")
                    .GetProperty(propertyName: "wildlife");
            foreach (string body in _id is "AN-17" ? new[] { "rabbit", "deer" }
                    : [_id is "CH-11" ? "deer" : "rabbit"])
            {
                foreach (JsonProperty action in wildlife.GetProperty(propertyName: body).EnumerateObject())
                {
                    _controls.AddState(state: body + ":" + action.Name);
                }
            }
        }

        _art.Position = new Vector2(x: _artLeft + BodyInset - (_id is "CH-12" ? 0 : WildlifeX), y: 100);
        FilterCrowd();
    }

    internal void BuildWorld()
    {
        _gateway.RequireThread();
        _map = _readJson(arg: "content/world/map.json");
        _world = WorldPreview.Open(root: _art, gateway: _gateway, read: _read);
        _world.Attach();
        string[] samples = _id switch
        {
            "EN-04" => ["world.day", "world.night"],
            "EN-05" => ["clearings.intact", "clearings.marked-paid", "clearings.chopping",
                "clearings.falling-left", "clearings.falling-right", "clearings.cleared-stump"],
            "EN-06" or "EN-07" => ["plants.full", "plants.partial", "plants.empty", "plants.refilled"],
            "EN-10" => ["map.shared-exploration", "map.unknown-portals"],
            _ => ["world.day", "world.night"],
        };
        foreach (string state in samples)
        {
            _controls.AddState(state: state);
        }
    }

    internal void Select()
    {
        _gateway.RequireThread();
        if (_world is not null)
        {
            _world.Restore(sample: _controls.State);
            _world.Advance(elapsedSeconds: _controls.Clock.Value);
            FilterWorld();
        }
        else if (_crowd is not null)
        {
            SelectCrowd();
        }
        else if (_guard is not null)
        {
            _guard.Show(release: _controls.State is Release, seconds: _controls.Clock.Value);
        }
        else if (_corpse is not null)
        {
            SelectCorpse();
        }
    }

    internal void Close()
    {
        _gateway.RequireThread();
        _companion?.Close();
        _guard?.Close();
        _corpse?.Close();
        _pile?.Close();
        _crowd?.Close();
        _world?.Close();
    }

    /// <summary>Distance of a corpse view's companion character or loot pile from the corpse.</summary>
    private const float CompanionOffset = 120;
    /// <summary>Space an authored body draws left of its origin.</summary>
    private const float BodyInset = 24;
    /// <summary>Horizontal origin of the first wildlife subject in a crowd preview.</summary>
    private const float WildlifeX = 850;
    /// <summary>Height of the frame a body stands in; its feet rest on the bottom edge.</summary>
    private const float BodyHeight = 48;
    /// <summary>Scale that shows a rig at the size of the world: 128 rig pixels are 16 pixels.</summary>
    private const float RigScale = 0.125f;
    private const string Hold = "hold";
    private const string Release = "release";

    private readonly MainThreadGateway _gateway;
    private readonly string _id;
    private readonly Node2D _art;
    private readonly float _artLeft;
    private readonly Func<string, byte[]?> _read;
    private readonly Func<string, JsonElement> _readJson;
    private readonly ResourceControls _controls;
    private RigFigure? _companion;
    private ResourceGuard? _guard;
    private CorpsePreview? _corpse;
    private CorpsePreview? _pile;
    private CrowdPreview? _crowd;
    private WorldPreview? _world;
    private JsonElement _fixture;
    private JsonElement _map;

    private CrowdPreview Crowd => _crowd ?? throw new InvalidOperationException(message: "RESOURCE_CROWD_MISSING");
    private CorpsePreview Corpse => _corpse
            ?? throw new InvalidOperationException(message: "RESOURCE_CORPSE_MISSING");

    private void FilterCrowd()
    {
        _gateway.RequireThread();
        foreach (Node node in _art.GetNode(path: "Crowd").GetChildren())
        {
            if (node is CanvasItem item)
            {
                string name = node.Name.ToString();
                item.Visible = _id is "CH-12" ? name is "survivor-000" or "survivor-001" or "survivor-002"
                        or "survivor-003" : name is "Wildlife_rabbit" or "Wildlife_deer";
            }
        }
    }

    /// <summary>Gets one actor of a kind. The pile beside the body is the second one, so it shows other loot.</summary>
    private JsonElement Actor(string kind, int index = 0)
    {
        return _fixture.GetProperty(propertyName: "actors").EnumerateArray().Where(
                predicate: row => StringComparer.Ordinal.Equals(
                        x: row.GetProperty(propertyName: "kind").GetString(),
                        y: kind)).ElementAt(index: index);
    }

    private void SelectCrowd()
    {
        _gateway.RequireThread();
        if (_id is "CH-12")
        {
            string from = Crowd.Snapshot.GetProperty(propertyName: "controlled").GetString() ?? "";
            if (!StringComparer.Ordinal.Equals(x: from, y: _controls.State))
            {
                Crowd.TransferControl(from: from, to: _controls.State);
            }
            Crowd.Select(id: _controls.State);
        }
        else
        {
            string[] selection = _controls.State.Split(separator: ':');
            Crowd.Wildlife(body: selection[0], action: selection[1], elapsedSeconds: _controls.Clock.Value,
                    facing: 1, selected: true);
        }
    }

    private void SelectCorpse()
    {
        _gateway.RequireThread();
        bool pile = _controls.State is "loot pile";
        JsonElement row = Actor(kind: pile ? "pile" : "corpse");
        Corpse.Restore(body: pile ? "pile" : row.GetProperty(propertyName: "body").GetString()
                ?? throw new InvalidDataException(message: "RESOURCE_CORPSE_BODY"),
                kind: pile ? "pile" : _controls.State is "current death" ? "alive" : "corpse",
                equipment: row.GetProperty(propertyName: "equipment"), selected: true);
        if (_controls.State is "current death")
        {
            Corpse.TriggerDeath();
            Corpse.Advance(elapsedSeconds: _controls.Clock.Value);
        }

        if (_companion is not null)
        {
            bool dying = _controls.State is "current death";
            string clip = dying ? "death" : "flinch";
            _companion.Pose(clip: clip, seconds: dying
                    ? Math.Min(val1: _controls.Clock.Value, val2: _companion.Length(clip: clip)) : 0);
        }
    }

    private void FilterWorld()
    {
        _gateway.RequireThread();
        foreach (Node node in _art.GetNode(path: "WorldPreview").GetChildren())
        {
            if (node is Sprite2D sprite)
            {
                string part = sprite.HasMeta(name: "part") ? sprite.GetMeta(name: "part").AsString() : "";
                string id = sprite.HasMeta(name: "resource_id")
                        ? sprite.GetMeta(name: "resource_id").AsString() : "";
                bool selected = EnvironmentPart(part: part, id: id);
                sprite.Visible = sprite.Visible && selected;
            }
        }
        if (_id is "EN-08")
        {
            ProjectZones();
        }
    }

    private void ProjectZones()
    {
        _gateway.RequireThread();
        foreach (JsonElement zone in _map.GetProperty(propertyName: "wildlifeZones").EnumerateArray())
        {
            float x = zone.GetProperty(propertyName: "center").GetSingle() * 8;
            float half = zone.GetProperty(propertyName: "width").GetSingle() * 4;
            string id = zone.GetProperty(propertyName: "id").GetString()
                    ?? throw new InvalidDataException(message: "RESOURCE_ZONE_ID");
            var line = new Line2D
            {
                Name = "Zone_" + id.Replace(oldValue: ".", newValue: "_", comparisonType: StringComparison.Ordinal),
                Points = [new Vector2(x: x - half, y: -24), new Vector2(x: x + half, y: -24),
                    new Vector2(x: x + half, y: 8), new Vector2(x: x - half, y: 8),
                    new Vector2(x: x - half, y: -24)],
                Width = 1,
                DefaultColor = new Color(r: 0.45f, g: 0.74f, b: 0.85f, a: 0.6f),
            };
            line.SetMeta(name: "zone", value: zone.GetRawText());
            _art.GetNode(path: "WorldPreview").AddChild(node: line);
        }
    }

    private bool EnvironmentPart(string part, string id)
    {
        return _id switch
        {
            "EN-01" or "EN-04" => true,
            "EN-02" => part is "ground" or "grass" or "roots" or "contact-shadow",
            "EN-03" => part is "hill" or "cloud" or "trunk-oak" or "trunk-birch" or "leaves-oak" or "leaves-birch",
            "EN-05" => _map.GetProperty(propertyName: "clearings").EnumerateArray().Any(
                    predicate: row => id.StartsWith(value: row.GetProperty(propertyName: "id").GetString() + ".",
                            comparisonType: StringComparison.Ordinal)),
            "EN-06" => part.StartsWith(value: "berry-", comparisonType: StringComparison.Ordinal),
            "EN-07" => part.StartsWith(value: "fruit-", comparisonType: StringComparison.Ordinal),
            "EN-08" => part is "rabbit" or "deer",
            "EN-09" => part is "tree-mark" or "banner-0" or "banner-pole",
            "EN-10" => id.StartsWith(value: "minimap.", comparisonType: StringComparison.Ordinal),
            "EN-11" => part is "rocks" or "log" or "stump" or "roots" or "grass",
            _ => throw new InvalidDataException(message: "RESOURCE_ENVIRONMENT_ID " + _id),
        };
    }
}
