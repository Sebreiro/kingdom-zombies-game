using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Inspection.Character;

/// <summary>Stages composition and obligation scenes of a character preview: restore, close and select.</summary>
internal sealed class CharacterStaging
{
    internal CharacterStaging(MainThreadGateway gateway, CharacterView view, CharacterArt art,
            CharacterSelectors selectors, CharacterGear gear, CharacterArchery archery,
            CharacterControlPanel controlPanel, Action project)
    {
        _gateway = gateway;
        _view = view;
        _art = art;
        _selectors = selectors;
        _gear = gear;
        _archery = archery;
        _controlPanel = controlPanel;
        _project = project;
    }

    internal void RestoreComposition(string body, string pose, int facing, JsonElement equipment,
            string? lowerPose = null, JsonElement sample = default, IReadOnlySet<string>? brokenSlots = null)
    {
        _gateway.RequireThread();
        if (!_view.Composition || !_view.Attached || equipment.ValueKind is not JsonValueKind.Object
                || equipment.GetRawText().Length > 4096 || facing is not (-1 or 1))
        {
            throw new InvalidOperationException(message: "COMPOSITION_INACTIVE_OR_SELECTION");
        }

        JsonElement definition = _view.Fits.GetProperty(propertyName: "bodies").EnumerateArray().Single(
                predicate: value =>
                        StringComparer.Ordinal.Equals(x: CharacterJson.Text(value: value, name: "id"), y: body));
        JsonElement authored = CharacterJson.FindPose(body: definition, id: pose);
        ValidateCompositionGear(body: body, pose: pose, facing: facing, equipment: equipment);
        _art.RetireArt();
        _view.Body = body;
        _view.Sample = sample;
        _view.CompositionBroken = brokenSlots;
        JsonElement lower = lowerPose is null ? authored : CharacterJson.FindPose(body: definition, id: lowerPose);
        if (_art.BowActive())
        {
            authored = _archery.BowPose(pose: authored);
        }

        string[] diagnostics = DrawComposition(definition: definition, upper: authored, lower: lower,
                facing: facing, equipment: equipment);
        _view.Root.SetMeta(name: "composition", value: JsonSerializer.Serialize(value: new
        {
            body,
            pose,
            facing,
            equipment = equipment.Clone(),
            diagnostics,
            loops = 0,
            controls = 0,
        }));
    }

    internal void CloseComposition()
    {
        _gateway.RequireThread();
        if (_view.Composition && _view.Attached)
        {
            _view.Attached = false;
            _art.RetireArt();
            Node2D art = _view.Root.GetNode<Node2D>(path: "Art");
            _view.Root.RemoveChild(node: art);
            art.QueueFree();
            _view.Textures.Clear();
            _view.Root.RemoveMeta(name: "composition");
        }
    }

    internal static CharacterPreview? TryOpenAttached(InspectionShell? shell, MainThreadGateway gateway,
            Func<string, byte[]?> read, string id, Node2D owner)
    {
        gateway.RequireThread();
        string resource = "content/animation/locomotion-melee.json";
        try
        {
            return OpenAttached(shell: shell, gateway: gateway, read: path => read(arg: resource = path), id: id);
        }
        catch (Exception error) when (error is InvalidDataException or JsonException or FormatException)
        {
            shell?.Retire();
            owner.GetNode<TextEdit>(path: "Shell/Workspace/Preview/Failures").Text += "\n" + id
                    + ": " + resource + " — " + error.Message;
            owner.GetNode<Label>(path: "Summary/Status").Text = "Error — " + id + "; choose Recheck resources";
            return null;
        }
    }

    internal static CharacterPreview OpenAttached(InspectionShell? shell, MainThreadGateway gateway,
            Func<string, byte[]?> read, string id)
    {
        gateway.RequireThread();
        if (shell is null)
        {
            throw new InvalidDataException(message: "CHARACTER_SHELL_MISSING");
        }

        var root = new Node2D { Name = "Character" };
        shell.Install(preview: root);
        CharacterPreview? result = null;
        try
        {
            result = CharacterPreview.Open(root: root, gateway: gateway, read: read, body: ObligationBody(id: id));
            result.Attach();
            if (CharacterPreview.HandlesObligation(id: id))
            {
                result.SelectObligation(id: id);
            }
        }
        catch (Exception error) when (error is InvalidDataException or JsonException or FormatException)
        {
            result?.Detach();
            throw;
        }

        return result;
    }

    internal static string ObligationBody(string id)
    {
        if (id is "CH-01" or "CH-02" or "CH-03" or "CH-04" or "CH-05" or "CH-06" or "CH-07" or "CH-08")
        {
            return id;
        }

        if (!CharacterPreview.HandlesObligation(id: id))
        {
            throw new InvalidDataException(message: "CHARACTER_OBLIGATION " + id);
        }

        return id switch { "AN-15" => "CH-06", "AN-16" => "CH-08", _ => "CH-01" };
    }

    internal void SelectObligation(string id)
    {
        _gateway.RequireThread();
        if (!_view.Attached || !CharacterPreview.HandlesObligation(id: id))
        {
            throw new InvalidDataException(message: "CHARACTER_OBLIGATION " + id);
        }

        if (!StringComparer.Ordinal.Equals(x: _view.Body, y: ObligationBody(id: id)))
        {
            throw new InvalidDataException(message: "CHARACTER_OBLIGATION_BODY " + id + " " + _view.Body);
        }

        _controlPanel.Reset();
        _controlPanel.ObligationChoice(name: "WorkAction", value: "Empty");
        _controlPanel.ObligationChoice(name: "Movement",
                value: id is "AN-02" ? "Walk" : id is "AN-03" ? "Jump" : "Idle");
        if (id is "AN-04" or "AN-05" or "AN-06")
        {
            _controlPanel.ObligationChoice(name: "Action", value: "Melee");
            _controlPanel.ObligationChoice(name: "left", value: id is "AN-04" ? "Empty" : "IT-03");
            _controlPanel.ObligationChoice(name: "right", value: id is "AN-06" ? "IT-04" : "Empty");
        }

        if (id is "AN-07" or "AN-08" or "AN-18" or "CH-09")
        {
            _controlPanel.ObligationChoice(name: "Action", value: "Bow");
            _controlPanel.ObligationChoice(name: "left", value: "IT-07");
            _controlPanel.ObligationChoice(name: "right", value: "IT-02");
            _controlPanel.ObligationChoice(name: "Ammunition", value: id is "AN-08" ? "0" : "12");
            _controlPanel.ObligationChoice(name: "BowSubject",
                    value: id is "CH-09" or "AN-18" ? "Structural guard" : "Ordinary");
        }

        string work = id switch
        {
            "AN-10" => "Sit",
            "AN-11" => "Gather",
            "AN-12" => "Build",
            "AN-13" => "Pickup",
            "AN-14" => "Eat",
            "AN-15" => "Spit",
            "AN-16" => "Burst",
            _ => "Empty",
        };
        _controlPanel.ObligationChoice(name: "WorkAction", value: work);
        if (id is "AN-09")
        {
            _controlPanel.PreviewFlinch();
        }

        _project();
        _view.Root.SetMeta(name: "obligation", value: id);
        _view.Root.SetMeta(name: "activation", value: JsonSerializer.Serialize(value: new
        {
            id,
            body = _view.Body,
            movement = _selectors.Selected(id: "Movement"),
            action = _selectors.Selected(id: "Action"),
            work = _selectors.Selected(id: "WorkAction"),
            guard = _selectors.Selected(id: "BowSubject"),
        }));
    }

    private readonly MainThreadGateway _gateway;
    private readonly CharacterView _view;
    private readonly CharacterArt _art;
    private readonly CharacterSelectors _selectors;
    private readonly CharacterGear _gear;
    private readonly CharacterArchery _archery;
    private readonly CharacterControlPanel _controlPanel;
    private readonly Action _project;

    private void ValidateCompositionGear(string body, string pose, int facing, JsonElement equipment)
    {
        _gateway.RequireThread();
        var names = new HashSet<string>(comparer: StringComparer.Ordinal);
        foreach (JsonProperty entry in equipment.EnumerateObject())
        {
            JsonElement slot = _view.Fits.GetProperty(propertyName: "slots").EnumerateArray().Single(
                    predicate: value => StringComparer.Ordinal.Equals(x: CharacterJson.Text(value: value, name: "id"),
                            y: entry.Name));
            if (!names.Add(item: entry.Name) || entry.Value.ValueKind is not JsonValueKind.String
                    || !slot.GetProperty(propertyName: "items").EnumerateArray().Any(predicate: value =>
                            StringComparer.Ordinal.Equals(x: value.GetString(), y: entry.Value.GetString())))
            {
                throw new InvalidDataException(message: "COMPOSITION_EQUIPMENT");
            }

            string item = entry.Value.GetString() ?? throw new InvalidDataException(message: "COMPOSITION_ITEM");
            _ = CharacterPreview.FitItem(fits: _view.Fits, body: body, item: item, pose: pose, facing: facing);
        }
    }

    private string[] DrawComposition(JsonElement definition, JsonElement upper, JsonElement lower, int facing,
            JsonElement equipment)
    {
        _gateway.RequireThread();
        Node2D art = _view.Root.GetNode<Node2D>(path: "Art");
        _gear.AddBody(art: art, pose: upper, facing: facing, lower: lower);
        var diagnostics = new List<string>();
        foreach (JsonProperty entry in equipment.EnumerateObject())
        {
            string item = entry.Value.GetString() ?? throw new InvalidDataException(message: "COMPOSITION_ITEM");
            if (item is "IT-02" && _art.BowActive() && !_view.Sample.GetProperty(propertyName: "nocked").GetBoolean())
            {
                continue;
            }

            _gear.AddItem(art: art, body: definition, pose: entry.Name is "legs" or "boots" ? lower : upper,
                    slot: entry.Name, itemId: item, facing: facing, diagnostics: diagnostics);
        }

        return [.. diagnostics];
    }
}
