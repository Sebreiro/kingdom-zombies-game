using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Core.Population;
using KingdomZombies.Inspection.Character;
using KingdomZombies.Proofs;

namespace KingdomZombies.Inspection;

/// <summary>Owns fitted body and equipment layers without becoming another public Godot script.</summary>
internal sealed class CharacterPreview
{
    internal CharacterPreview(Node2D root, MainThreadGateway gateway, JsonElement fits, JsonElement bodies,
            JsonElement weapons, JsonElement clothing, string body)
    {
        _gateway = gateway;
        _view = new CharacterView(root: root, fits: fits, bodies: bodies, packs: [weapons, clothing], body: body);
        _art = new CharacterArt(gateway: gateway, view: _view);
        _selectors = new CharacterSelectors(gateway: gateway, view: _view, changed: Changed);
        _work = new CharacterWork(gateway: gateway, view: _view, art: _art, selectors: _selectors);
        _gear = new CharacterGear(gateway: gateway, view: _view, art: _art, selectors: _selectors);
        _archery = new CharacterArchery(gateway: gateway, view: _view, art: _art, selectors: _selectors);
    }

    internal static JsonElement ReadDefinition(byte[] bytes, string expectedId)
    {
        if (bytes.Length is 0 or > 1048576 || bytes[0] == 239)
        {
            throw new InvalidDataException(message: "CHARACTER_DEFINITION_SIZE");
        }

        using var document = JsonDocument.Parse(utf8Json: bytes, options: new JsonDocumentOptions { MaxDepth = 24 });
        JsonElement root = document.RootElement;
        CharacterJson.ValidateValue(value: root);
        if (root.GetProperty(propertyName: "schemaVersion").GetInt32() != 1
                || root.GetProperty(propertyName: "version").GetInt32() != 1
                || !StringComparer.Ordinal.Equals(x: CharacterJson.Text(value: root, name: "id"), y: expectedId))
        {
            throw new InvalidDataException(message: "CHARACTER_DEFINITION_ID");
        }

        if (expectedId.StartsWith(value: "fits-", comparisonType: StringComparison.Ordinal))
        {
            CharacterJson.ValidateFitting(root: root);
        }

        return root.Clone();
    }



    internal static CharacterPreview Open(Node2D root, MainThreadGateway gateway, Func<string, byte[]?> read,
            string body)
    {
        gateway.RequireThread();
        JsonElement[] profiles = [CharacterJson.ReadProfile(read: read, profile: "a"),
            CharacterJson.ReadProfile(read: read, profile: "b"), CharacterJson.ReadProfile(read: read, profile: "c")];
        JsonElement fits = CharacterJson.MergeFits(profiles: profiles);
        JsonElement bodies = CharacterJson.MergeBodies(profiles: profiles);
        JsonElement weapons = ReadDefinition(bytes: read(arg: "content/packs/items-01-10.json")
                ?? throw new InvalidDataException(message: "CHARACTER_ITEMS_MISSING"), expectedId: "items-01-10");
        JsonElement clothing = ReadDefinition(bytes: read(arg: "content/packs/items-11-24.json")
                ?? throw new InvalidDataException(message: "CHARACTER_ITEMS_MISSING"), expectedId: "items-11-24");
        var preview = new CharacterPreview(root: root, gateway: gateway, fits: fits, bodies: bodies, weapons: weapons,
                clothing: clothing, body: body);
        preview._presentation = CharacterJson.ReadPresentation(read: read);
        preview._view.Presentation = preview._presentation;
        preview._view.Bow = ReadDefinition(bytes: read(arg: "content/animation/bow.json")
                ?? throw new InvalidDataException(message: "BOW_MISSING"), expectedId: "bow");
        preview._view.Work = CharacterJson.ReadWork(read: read);
        return preview;
    }







    internal static CharacterPreview OpenComposition(Node2D root, MainThreadGateway gateway,
            Func<string, byte[]?> read, string body, bool animated = false)
    {
        gateway.RequireThread();
        string profile = body is "CH-01" or "CH-02" or "CH-03" ? "a"
                : body is "CH-04" or "CH-05" or "CH-08" ? "b" : "c";
        JsonElement[] profiles = [CharacterJson.ReadProfile(read: read, profile: profile)];
        JsonElement weapons = ReadDefinition(bytes: read(arg: "content/packs/items-01-10.json")
                ?? throw new InvalidDataException(message: "CHARACTER_ITEMS_MISSING"), expectedId: "items-01-10");
        JsonElement clothing = ReadDefinition(bytes: read(arg: "content/packs/items-11-24.json")
                ?? throw new InvalidDataException(message: "CHARACTER_ITEMS_MISSING"), expectedId: "items-11-24");
        var preview = new CharacterPreview(root: root, gateway: gateway,
                fits: CharacterJson.MergeFits(profiles: profiles),
                bodies: CharacterJson.MergeBodies(profiles: profiles), weapons: weapons, clothing: clothing,
                body: body);
        if (!preview._view.Fits.GetProperty(propertyName: "bodies").EnumerateArray().Any(predicate: value =>
                StringComparer.Ordinal.Equals(x: CharacterJson.Text(value: value, name: "id"), y: body))
                || root.HasNode(path: "Art"))
        {
            throw new InvalidDataException(message: "COMPOSITION_OWNER_OR_BODY");
        }

        root.TextureFilter = CanvasItem.TextureFilterEnum.Nearest;
        root.AddChild(node: new Node2D { Name = "Art" });
        if (animated)
        {
            preview._view.Bow = ReadDefinition(bytes: read(arg: "content/animation/bow.json")
                    ?? throw new InvalidDataException(message: "BOW_MISSING"), expectedId: "bow");
        }

        preview._view.Composition = true;
        preview._view.Attached = true;
        return preview;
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

    internal static JsonElement FitItem(JsonElement fits, string body, string item, string pose, int facing)
    {
        bool hasPose = fits.GetProperty(propertyName: "bodies").EnumerateArray().Any(predicate: candidate =>
                StringComparer.Ordinal.Equals(x: CharacterJson.Text(value: candidate, name: "id"), y: body)
                        && candidate.GetProperty(propertyName: "poses").EnumerateArray().Any(predicate: value =>
                                StringComparer.Ordinal.Equals(x: CharacterJson.Text(value: value, name: "id"),
                                        y: pose)));
        JsonElement result = fits.GetProperty(propertyName: "items").EnumerateArray().FirstOrDefault(
                predicate: value =>
                        StringComparer.Ordinal.Equals(x: CharacterJson.Text(value: value, name: "id"), y: item));
        if (!hasPose || facing is not (-1 or 1) || result.ValueKind is JsonValueKind.Undefined)
        {
            throw new InvalidDataException(message: "FIT_INCOMPLETE body=" + body + " item=" + item + " pose="
                    + pose + " facing=" + facing.ToString(provider: System.Globalization.CultureInfo.InvariantCulture));
        }

        return result;
    }

    internal void Attach()
    {
        _gateway.RequireThread();
        if (_view.Attached)
        {
            throw new InvalidOperationException(message: "CHARACTER_ALREADY_ATTACHED");
        }

        _view.Root.TextureFilter = CanvasItem.TextureFilterEnum.Nearest;
        var controls = new ScrollContainer
        {
            Name = "Controls",
            Position = new Vector2(x: 390, y: 0),
            Size = new Vector2(x: 260, y: 320),
            FollowFocus = true
        };
        _view.Root.AddChild(node: controls);
        var slots = new VBoxContainer { Name = "Slots", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        controls.AddChild(node: slots);
        int selected = _selectors.BodyChoice(slots: slots);
        _selectors.AddSelector(parent: slots, id: "Pose", label: "Authored pose", values: _view.Fits.GetProperty(
                propertyName: "bodies")[0].GetProperty(propertyName: "poses").EnumerateArray()
                .Select(selector: pose => CharacterJson.Text(value: pose, name: "id")));
        _selectors.AddSelector(parent: slots, id: "Facing", label: "Facing", values: ["Right", "Left"]);
        _selectors.AddSelector(parent: slots,
                id: "Condition", label: "Equipment condition", values: ["Usable", "Broken"]);
        _selectors.AddSelector(parent: slots, id: "Zoom", label: "Inspection zoom", values: ["1x", "2x", "4x", "8x"]);
        foreach (JsonElement slot in _view.Fits.GetProperty(propertyName: "slots").EnumerateArray())
        {
            _selectors.AddSelector(parent: slots, id: CharacterJson.Text(value: slot, name: "id"),
                    label: CharacterJson.Text(value: slot, name: "label"),
                    values: _view.Empty.Concat(second: slot.GetProperty(propertyName: "items")
                            .EnumerateArray().Select(selector: item => item.GetString()
                                    ?? throw new InvalidDataException(message: "CHARACTER_ITEM_ID"))));
        }

        if (_presentation is not null)
        {
            AnimationControls(slots: slots);
        }

        _view.Root.AddChild(node: new Node2D { Name = "Art", Position = new Vector2(x: 0, y: 0) });
        _view.Root.AddChild(node: new Label
        {
            Name = "Status",
            Position = new Vector2(x: 0, y: 322),
            Size = new Vector2(x: 650, y: 80),
            AutowrapMode = TextServer.AutowrapMode.WordSmart
        });
        _view.Controls["Body"].Select(idx: selected);
        _view.Controls["Zoom"].Select(idx: 3);
        _view.Attached = true;
        Project();
        if (_presentation is not null)
        {
            _view.Tree = _view.Root.GetTree();
            _view.Tree.ProcessFrame += Frame;
        }
    }



    internal void Detach()
    {
        _gateway.RequireThread();
        EndAction();
        _view.Attached = false;
        _view.Playing = false;
        if (_view.Tree is not null)
        {
            _view.Tree.ProcessFrame -= Frame;
            _view.Tree = null;
        }

        foreach (OptionButton control in _view.Controls.Values)
        {
            control.ItemSelected -= Changed;
        }

        if (_presentation is not null)
        {
            _view.Root.GetNode<HSlider>(path: "Controls/Slots/ContinuousAim").ValueChanged -= AimChanged;
        }

        foreach ((string id, Button button) in _view.Buttons)
        {
            button.Pressed -= TransportAction(id: id);
        }

        _art.RetireArt();
    }

    internal void Tick(double delta)
    {
        _gateway.RequireThread();
        if (!_view.Attached)
        {
            throw new InvalidOperationException(message: "CHARACTER_DETACHED");
        }

        _presentation?.Advance(elapsedSeconds: delta);
        _work.AdvanceWork(elapsed: delta);
        if (_presentation is not null)
        {
            _ = _presentation.TryContact(generation: _presentation.Snapshot.GetProperty(propertyName: "generation")
                    .GetInt64());
            _ = _presentation.TryRelease(generation: _presentation.Snapshot.GetProperty(propertyName: "generation")
                    .GetInt64());
        }

        Project();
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
            result = Open(root: root, gateway: gateway, read: read, body: ObligationBody(id: id));
            result.Attach();
            if (HandlesObligation(id: id))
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

    internal static bool HandlesObligation(string id)
    {
        return id is "CH-09" or "AN-01" or "AN-02" or "AN-03" or "AN-04" or "AN-05" or "AN-06"
                or "AN-07" or "AN-08" or "AN-09" or "AN-10" or "AN-11" or "AN-12" or "AN-13"
                or "AN-14" or "AN-15" or "AN-16" or "AN-18";
    }

    internal static string ObligationBody(string id)
    {
        if (id is "CH-01" or "CH-02" or "CH-03" or "CH-04" or "CH-05" or "CH-06" or "CH-07" or "CH-08")
        {
            return id;
        }

        if (!HandlesObligation(id: id))
        {
            throw new InvalidDataException(message: "CHARACTER_OBLIGATION " + id);
        }

        return id switch { "AN-15" => "CH-06", "AN-16" => "CH-08", _ => "CH-01" };
    }

    internal void SelectObligation(string id)
    {
        _gateway.RequireThread();
        if (!_view.Attached || !HandlesObligation(id: id))
        {
            throw new InvalidDataException(message: "CHARACTER_OBLIGATION " + id);
        }

        if (!StringComparer.Ordinal.Equals(x: _view.Body, y: ObligationBody(id: id)))
        {
            throw new InvalidDataException(message: "CHARACTER_OBLIGATION_BODY " + id + " " + _view.Body);
        }

        Reset();
        ObligationChoice(name: "WorkAction", value: "Empty");
        ObligationChoice(name: "Movement", value: id is "AN-02" ? "Walk" : id is "AN-03" ? "Jump" : "Idle");
        if (id is "AN-04" or "AN-05" or "AN-06")
        {
            ObligationChoice(name: "Action", value: "Melee");
            ObligationChoice(name: "left", value: id is "AN-04" ? "Empty" : "IT-03");
            ObligationChoice(name: "right", value: id is "AN-06" ? "IT-04" : "Empty");
        }

        if (id is "AN-07" or "AN-08" or "AN-18" or "CH-09")
        {
            ObligationChoice(name: "Action", value: "Bow");
            ObligationChoice(name: "left", value: "IT-07");
            ObligationChoice(name: "right", value: "IT-02");
            ObligationChoice(name: "Ammunition", value: id is "AN-08" ? "0" : "12");
            ObligationChoice(name: "BowSubject", value: id is "CH-09" or "AN-18" ? "Structural guard" : "Ordinary");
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
        ObligationChoice(name: "WorkAction", value: work);
        if (id is "AN-09")
        {
            PreviewFlinch();
        }

        Project();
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
    private readonly CharacterWork _work;
    private readonly CharacterGear _gear;
    private readonly CharacterArchery _archery;
    private CharacterPresentation? _presentation;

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
            _ = FitItem(fits: _view.Fits, body: body, item: item, pose: pose, facing: facing);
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

    private void ObligationChoice(string name, string value)
    {
        _gateway.RequireThread();
        if (!_view.Controls.TryGetValue(key: name, value: out OptionButton? control))
        {
            throw new InvalidDataException(message: "CHARACTER_OBLIGATION_CONTROL " + name);
        }

        for (int index = 0; index < control.ItemCount; index++)
        {
            if (StringComparer.Ordinal.Equals(x: control.GetItemText(idx: index), y: value))
            {
                control.Select(idx: index);
                return;
            }
        }

        throw new InvalidDataException(message: "CHARACTER_OBLIGATION_SELECTOR " + name + " " + value);
    }

    private void AnimationControls(Node slots)
    {
        _gateway.RequireThread();
        _selectors.AddSelector(parent: slots, id: "Movement", label: "Movement", values: ["Static pose", "Idle", "Walk",
            "Faster", "Jump"]);
        _selectors.AddSelector(parent: slots, id: "Action", label: "Attack", values: ["None", "Melee", "Bow"]);
        _selectors.AddSelector(parent: slots, id: "Aim", label: "Bow elevation",
                values: ["-90", "-60", "-30", "0", "30", "60", "90"]);
        _view.Controls["Aim"].Select(idx: 3);
        var aimControl = new HSlider
        {
            Name = "ContinuousAim",
            MinValue = -90,
            MaxValue = 90,
            Step = 0.1,
            CustomMinimumSize = new Vector2(x: 220, y: 48)
        };
        aimControl.ValueChanged += AimChanged;
        slots.AddChild(node: aimControl);
        _selectors.AddSelector(parent: slots, id: "Ammunition", label: "Actual opposite stack",
                values: ["0", "1", "12"]);
        _view.Controls["Ammunition"].Select(idx: 1);
        _selectors.AddSelector(parent: slots, id: "ArrowStack", label: "Selected stack identity",
                values: ["stack-a", "stack-b"]);
        _selectors.AddSelector(parent: slots, id: "BowSubject", label: "Bow presentation",
                values: ["Ordinary", "Structural guard"]);
        _work.WorkControls(slots: slots);
        _selectors.AddSelector(parent: slots, id: "PlaybackSpeed", label: "Preview speed",
                values: ["0.25×", "0.5×", "1×", "2×"]);
        _view.Controls["PlaybackSpeed"].Select(idx: 2);
        foreach ((string id, string text) in new[] { ("Play", "Play preview"), ("Step", "Step frame"),
            ("Reset", "Reset preview"), ("Flinch", "Preview visual flinch") })
        {
            var button = new Button { Name = id, Text = text, CustomMinimumSize = new Vector2(x: 220, y: 48) };
            button.Pressed += TransportAction(id: id);
            slots.AddChild(node: button);
            _view.Buttons.Add(key: id, value: button);
        }
    }

    private Action TransportAction(string id)
    {
        return id switch
        {
            "Play" => Play,
            "Step" => Step,
            "Reset" => Reset,
            "Flinch" => PreviewFlinch,
            _ => throw new InvalidDataException(message: "ANIMATION_TRANSPORT")
        };
    }

    private void Play()
    {
        _gateway.RequireThread();
        _view.Playing = !_view.Playing;
        _view.Buttons["Play"].Text = _view.Playing ? "Pause preview" : "Play preview";
        _view.Buttons["Step"].Disabled = _view.Playing;
    }

    private void Step()
    {
        _gateway.RequireThread();
        if (!_view.Playing)
        {
            Tick(delta: _presentation?.Snapshot.GetProperty(propertyName: "nextSampleSeconds").GetDouble() ?? 0);
        }
    }

    private void Reset()
    {
        _gateway.RequireThread();
        _view.Playing = false;
        _view.Buttons["Play"].Text = "Play preview";
        _view.Buttons["Step"].Disabled = false;
        foreach (string id in new[] { "Movement", "Action", "left", "right", "Facing" })
        {
            _view.Controls[id].Select(idx: id is "Movement" ? 1 : 0);
        }

        _presentation?.Configure(body: _view.Body, movement: "idle", action: "none", leftItem: "Empty",
                rightItem: "Empty", facing: 1);
        _work.CancelWork();
        Project();
    }

    private void PreviewFlinch()
    {
        _gateway.RequireThread();
        _presentation?.Flinch();
        Project();
    }

    private void Frame()
    {
        _gateway.RequireThread();
        if (_view.Attached && _view.Playing)
        {
            double[] speeds = [0.25, 0.5, 1, 2];
            Tick(delta: _view.Root.GetProcessDeltaTime() * speeds[_view.Controls["PlaybackSpeed"].Selected]);
        }
    }

    private void Changed(long index)
    {
        _gateway.RequireThread();
        ArgumentOutOfRangeException.ThrowIfNegative(value: index);
        if (!_view.Attached)
        {
            throw new InvalidOperationException(message: "CHARACTER_DETACHED");
        }

        Project();
    }

    private void AimChanged(double value)
    {
        _gateway.RequireThread();
        if (!_view.Attached)
        {
            return;
        }

        _view.Aim = value * Math.PI / 180;
        Project();
    }

    private void Project()
    {
        _gateway.RequireThread();
        _art.RetireArt();
        Node2D art = _view.Root.GetNode<Node2D>(path: "Art");
        _view.Body = _selectors.Selected(id: "Body");
        ReconcileHands();
        ReconcileEquipment();
        string poseId = _selectors.Selected(id: "Pose");
        int facing = _selectors.Selected(id: "Facing") is "Right" ? 1 : -1;
        int zoom = 1 << _view.Controls["Zoom"].Selected;
        art.Scale = new Vector2(x: zoom, y: zoom);
        JsonElement body = _view.Fits.GetProperty(propertyName: "bodies").EnumerateArray().First(
                predicate: value =>
                        StringComparer.Ordinal.Equals(x: CharacterJson.Text(value: value, name: "id"), y: _view.Body));
        JsonElement pose = body.GetProperty(propertyName: "poses").EnumerateArray().First(
                predicate: value =>
                        StringComparer.Ordinal.Equals(x: CharacterJson.Text(value: value, name: "id"), y: poseId));
        (pose, JsonElement lower) = Compose(body: body, pose: pose, facing: facing);
        (pose, lower) = _work.WorkPose(body: body, pose: pose, lower: lower);
        if (_view.Sample.ValueKind is JsonValueKind.Object)
        {
            _view.Root.SetMeta(name: "sample", value: _view.Sample.GetRawText());
        }
        else
        {
            _view.Root.RemoveMeta(name: "sample");
        }

        if (_view.Sample.ValueKind is JsonValueKind.Object && _selectors.Selected(id: "Action") is "Bow"
                && _selectors.Selected(id: "BowSubject") is "Structural guard")
        {
            _archery.AddGuard(art: art, facing: facing);
            _view.Root.GetNode<Label>(path: "Status").Text = "Structural guard · built-in bow · no loot";
            return;
        }

        _gear.AddBody(art: art, pose: pose, facing: facing, lower: lower);
        _gear.ProjectGear(art: art, body: body, pose: pose, lower: lower, facing: facing, poseId: poseId);
        _gear.Contact(art: art, pose: pose, facing: facing);
        _work.ProjectWork(art: art, body: body, pose: pose, facing: facing);
    }

    private (JsonElement Upper, JsonElement Lower) Compose(JsonElement body, JsonElement pose, int facing)
    {
        JsonElement lower = pose;
        _view.Sample = default;
        if (_presentation is not null && (_selectors.Selected(id: "Movement") is not "Static pose"
                || _selectors.Selected(id: "Action") is "Melee" or "Bow"))
        {
            string movement = _selectors.Selected(id: "Movement") switch
            {
                "Walk" => "walk",
                "Faster" => "faster",
                "Jump" when _view.Body is "CH-01" => "jump",
                _ => "idle"
            };
            string action = _selectors.Selected(id: "Action") switch
            {
                "Melee" => "melee",
                "Bow" => "bow",
                _ => "none"
            };
            bool guard = action is "bow" && _selectors.Selected(id: "BowSubject") is "Structural guard";
            bool rightBow = _selectors.Selected(id: "right") is "IT-07"
                    && _selectors.Selected(id: "left") is not "IT-07";
            _presentation.Configure(body: _view.Body, movement: movement, action: action,
                    leftItem: guard ? rightBow ? "Empty" : "IT-07" : _selectors.Selected(id: "left"),
                    rightItem: guard ? rightBow ? "IT-07" : "Empty" : _selectors.Selected(id: "right"), facing: facing);
            _archery.UpdateAim(guard: guard);
            _view.Sample = _presentation.Snapshot;
            lower = CharacterJson.FindPose(body: body, id: CharacterJson.Text(value: _view.Sample, name: "lowerPose"));
            pose = CharacterJson.FindPose(body: body, id: CharacterJson.Text(value: _view.Sample, name: "upperPose"));
            if (action is "bow" && CharacterJson.Text(value: _view.Sample, name: "bowStage") is not "inactive")
            {
                pose = _archery.BowPose(pose: pose);
            }
        }

        return (pose, lower);
    }

    private void EndAction()
    {
        _work.CancelWork();
        if (_presentation is not null)
        {
            JsonElement sample = _presentation.Snapshot;
            _presentation.Configure(body: CharacterJson.Text(value: sample, name: "body"),
                    movement: CharacterJson.Text(value: sample, name: "movement"), action: "none",
                    leftItem: CharacterJson.Text(value: sample, name: "leftItem"),
                    rightItem: CharacterJson.Text(value: sample, name: "rightItem"),
                    facing: sample.GetProperty(propertyName: "facing").GetInt32());
        }
    }

    private void ReconcileEquipment()
    {
        _gateway.RequireThread();
        string equipment = string.Join(separator: "|", values: _view.Fits.GetProperty(propertyName: "slots")
                .EnumerateArray().Select(selector: slot => _selectors.Selected(
                        id: CharacterJson.Text(value: slot, name: "id"))))
                + "|" + _selectors.Selected(id: "Condition");
        if (_view.Equipment.Length > 0 && !StringComparer.Ordinal.Equals(x: equipment, y: _view.Equipment))
        {
            EndAction();
        }

        _view.Equipment = equipment;
    }

    private void ReconcileHands()
    {
        _gateway.RequireThread();
        foreach (string slot in new[] { "left", "right" })
        {
            string opposite = _selectors.Selected(id: slot is "left" ? "right" : "left");
            OptionButton control = _view.Controls[slot];
            for (int index = 0; index < control.ItemCount; index++)
            {
                string item = control.GetItemText(idx: index);
                bool disabled = item is not "Empty" && (opposite is "IT-07" && item is not "IT-02"
                        || item is "IT-07" && opposite is not ("Empty" or "IT-02"));
                control.SetItemDisabled(idx: index, disabled: disabled);
                control.SetItemTooltip(idx: index, tooltip: disabled
                        ? "Bow permits only arrows in the other hand" : "");
            }
        }
    }
}
