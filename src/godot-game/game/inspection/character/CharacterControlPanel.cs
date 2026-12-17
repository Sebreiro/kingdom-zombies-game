using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Inspection.Character;

/// <summary>Builds the animation controls of a character preview and runs its buttons, aim and selectors.</summary>
internal sealed class CharacterControlPanel
{
    internal CharacterControlPanel(MainThreadGateway gateway, CharacterView view, CharacterSelectors selectors,
            CharacterWork work, Action project, Action<double> tick)
    {
        _gateway = gateway;
        _view = view;
        _selectors = selectors;
        _work = work;
        _project = project;
        _tick = tick;
    }

    internal void ObligationChoice(string name, string value)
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

    internal void AnimationControls(Node slots)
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

    internal Action TransportAction(string id)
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

    internal void Reset()
    {
        _gateway.RequireThread();
        _view.Playing = false;
        _view.Buttons["Play"].Text = "Play preview";
        _view.Buttons["Step"].Disabled = false;
        foreach (string id in new[] { "Movement", "Action", "left", "right", "Facing" })
        {
            _view.Controls[id].Select(idx: id is "Movement" ? 1 : 0);
        }

        _view.Presentation?.Configure(body: _view.Body, movement: "idle", action: "none", leftItem: "Empty",
                rightItem: "Empty", facing: 1);
        _work.CancelWork();
        _project();
    }

    internal void PreviewFlinch()
    {
        _gateway.RequireThread();
        _view.Presentation?.Flinch();
        _project();
    }

    internal void AimChanged(double value)
    {
        _gateway.RequireThread();
        if (!_view.Attached)
        {
            return;
        }

        _view.Aim = value * Math.PI / 180;
        _project();
    }

    internal void EndAction()
    {
        _work.CancelWork();
        if (_view.Presentation is not null)
        {
            JsonElement sample = _view.Presentation.Snapshot;
            _view.Presentation.Configure(body: CharacterJson.Text(value: sample, name: "body"),
                    movement: CharacterJson.Text(value: sample, name: "movement"), action: "none",
                    leftItem: CharacterJson.Text(value: sample, name: "leftItem"),
                    rightItem: CharacterJson.Text(value: sample, name: "rightItem"),
                    facing: sample.GetProperty(propertyName: "facing").GetInt32());
        }
    }

    internal void ReconcileEquipment()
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

    internal void ReconcileHands()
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

    private readonly MainThreadGateway _gateway;
    private readonly CharacterView _view;
    private readonly CharacterSelectors _selectors;
    private readonly CharacterWork _work;
    private readonly Action _project;
    private readonly Action<double> _tick;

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
            _tick(obj: _view.Presentation?.Snapshot.GetProperty(propertyName: "nextSampleSeconds").GetDouble() ?? 0);
        }
    }
}
