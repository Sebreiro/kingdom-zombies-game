using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Godot;
using KingdomZombies.Proofs;

namespace KingdomZombies.Inspection.Viewer;

/// <summary>Owns the state selector, the time slider and the transport buttons of one resource preview.</summary>
internal sealed class ResourceControls
{
    internal ResourceControls(MainThreadGateway gateway, string id, Action requireActive, Action selectState)
    {
        _gateway = gateway;
        _id = id;
        _requireActive = requireActive;
        _selectState = selectState;
    }

    internal string State => _state;

    internal long Epoch => _epoch;

    internal int Count => _states.Count;

    internal bool Running => _playing && _time is not null;

    internal HSlider Clock => _time ?? throw new InvalidOperationException(message: "RESOURCE_CLOCK_MISSING");

    internal void Attach(OptionButton choices, HSlider time, CheckButton play, Button step)
    {
        _choices = choices;
        _time = time;
        _play = play;
        _step = step;
    }

    internal void Connect()
    {
        _gateway.RequireThread();
        Choices.Select(idx: 0);
        Choices.ItemSelected += Changed;
        Clock.ValueChanged += Seek;
        PlayToggle.Toggled += Play;
        StepButton.Pressed += Step;
        _signalsConnected = true;
    }

    internal void Disconnect()
    {
        _gateway.RequireThread();
        if (_signalsConnected && _choices is not null)
        {
            Choices.ItemSelected -= Changed;
        }
        if (_signalsConnected && _time is not null)
        {
            Clock.ValueChanged -= Seek;
        }
        if (_signalsConnected && _play is not null)
        {
            _play.Toggled -= Play;
        }
        if (_signalsConnected && _step is not null)
        {
            _step.Pressed -= Step;
        }
        _signalsConnected = false;
    }

    internal void Commit()
    {
        _gateway.RequireThread();
        if (Choices.Selected < 0 || Choices.Selected >= _states.Count)
        {
            throw new InvalidDataException(message: "RESOURCE_VIEW_SELECTOR " + _id);
        }
        _state = Choices.GetItemText(idx: Choices.Selected);
        if (!StringComparer.Ordinal.Equals(x: _state, y: _states[Choices.Selected]))
        {
            throw new InvalidDataException(message: "RESOURCE_VIEW_SELECTOR " + _id);
        }
        _epoch = checked(_epoch + 1);
    }

    internal void AddState(string state)
    {
        _gateway.RequireThread();
        if (state.Length == 0 || _states.Contains(value: state, comparer: StringComparer.Ordinal))
        {
            throw new InvalidDataException(message: "RESOURCE_VIEW_STATE " + _id);
        }

        _states.Add(item: state);
        Choices.AddItem(label: state);
    }

    private readonly MainThreadGateway _gateway;
    private readonly string _id;
    private readonly Action _requireActive;
    private readonly Action _selectState;
    private bool _playing;
    private bool _signalsConnected;
    private OptionButton? _choices;
    private HSlider? _time;
    private CheckButton? _play;
    private Button? _step;
    private string _state = "";
    private long _epoch;
    private readonly List<string> _states = [];

    private OptionButton Choices => _choices
            ?? throw new InvalidOperationException(message: "RESOURCE_CHOICES_MISSING");
    private CheckButton PlayToggle => _play ?? throw new InvalidOperationException(message: "RESOURCE_PLAY_MISSING");
    private Button StepButton => _step ?? throw new InvalidOperationException(message: "RESOURCE_STEP_MISSING");

    private void Changed(long index)
    {
        _gateway.RequireThread();
        _requireActive();
        if (_choices is null || index < 0 || index >= Choices.ItemCount)
        {
            throw new InvalidDataException(message: "RESOURCE_VIEW_SELECTOR " + _id);
        }

        _selectState();
    }

    private void Seek(double value)
    {
        _gateway.RequireThread();
        _requireActive();
        if (!double.IsFinite(d: value) || value is < 0 or > 60)
        {
            throw new InvalidDataException(message: "RESOURCE_VIEW_TIME " + _id);
        }

        _selectState();
    }

    private void Play(bool value)
    {
        _gateway.RequireThread();
        _requireActive();
        _playing = value;
    }

    private void Step()
    {
        _gateway.RequireThread();
        _requireActive();
        Clock.Value = Math.Min(val1: 60, val2: Clock.Value + 0.125);
    }
}
