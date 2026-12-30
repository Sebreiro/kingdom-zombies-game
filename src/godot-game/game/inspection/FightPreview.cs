using System;
using System.Globalization;
using System.IO;
using System.Text.Json;
using Godot;
using KingdomZombies.Inspection.Fight;
using KingdomZombies.Proofs;

namespace KingdomZombies.Inspection;

/// <summary>
/// The hub page of the fights. The developer picks a situation and sees it with the figures, the effects and the
/// sounds of the game. It plays again and again until it is paused; a step moves it by a fixed time. The page node
/// carries the situation, the time and what the blow does as metadata.
/// </summary>
internal sealed class FightPreview : IDisposable
{
    /// <summary>Stops the playing and lets everything of the game go. The shell frees the nodes.</summary>
    public void Dispose()
    {
        _gateway.RequireThread();
        _run = null;
        _playing = false;
        _panel.Detach();
        _stage.Dispose();
    }

    internal const string Id = "world.fights";

    /// <summary>Gets why the page could not open, or null.</summary>
    internal string? Status { get; private set; }

    internal static bool Handles(string id)
    {
        return StringComparer.Ordinal.Equals(x: id, y: Id);
    }

    /// <summary>
    /// Opens the page on its first situation, which waits for Play. After every failure the page is let go, so the
    /// music is never left silent. A wrong content file is the status of the page; any other error goes on.
    /// </summary>
    internal static FightPreview Open(InspectionShell? shell, MainThreadGateway gateway, Func<string, byte[]?> read)
    {
        gateway.RequireThread();
        var root = new Node2D { Name = "Fight" };
        shell?.Install(preview: root);
        var result = new FightPreview(root: root, gateway: gateway);
        try
        {
            result.Attach(rules: new FightRules(read: read));
        }
        catch (Exception error)
        {
            result.Dispose();
            shell?.Retire();
            if (!Wrong(error: error))
            {
                throw;
            }

            result.Status = Report(error: error);
        }

        return result;
    }

    internal void Tick(double delta)
    {
        _gateway.RequireThread();
        if (_run is not { } run || !double.IsFinite(d: delta) || delta <= 0)
        {
            return;
        }

        if (_playing)
        {
            _elapsed += delta * 1000 * _panel.Rate;
            Turn(run: run);
        }

        Project();
        _stage.Listen(delta: delta);
        _root.SetMeta(name: "sounds", value: _stage.Heard);
    }

    private const double StepMilliseconds = 50;

    private readonly Node2D _root;
    private readonly MainThreadGateway _gateway;
    private readonly FightPanel _panel;
    private readonly FightStage _stage;
    private FightRules? _rules;
    private FightRun? _run;
    private double _elapsed = 1000;
    private int _number;
    private bool _playing;

    private FightPreview(Node2D root, MainThreadGateway gateway)
    {
        _root = root;
        _gateway = gateway;
        _panel = new FightPanel(gateway: gateway, pressed: Pressed);
        _stage = new FightStage(root: root, gateway: gateway);
    }

    /// <summary>Gets whether an error comes from the content files.</summary>
    private static bool Wrong(Exception error)
    {
        return error is InvalidDataException or JsonException or FormatException;
    }

    private static string Report(Exception error)
    {
        return "Error — " + Id + " — " + error.Message;
    }

    private void Attach(FightRules rules)
    {
        _gateway.RequireThread();
        _rules = rules;
        _stage.Open();
        _panel.Build(root: _root);
        _root.AddChild(node: new Label
        {
            Name = "Status",
            Position = new Vector2(x: FightPanel.Frame + 4, y: FightPanel.Frame),
            Size = new Vector2(x: FightPanel.Right - FightPanel.Frame - 4, y: FightPanel.Top - FightPanel.Frame),
            ClipText = true,
        });
        Begin(rules: rules);
    }

    /// <summary>
    /// Follows a press of the column. A step only moves the time; the next frame shows it, so its sounds play too.
    /// </summary>
    private void Pressed(string id)
    {
        _gateway.RequireThread();
        switch (id)
        {
            case FightPanel.Play when _run is { } run:
                _playing = !_playing;
                Describe(run: run);
                break;
            case FightPanel.Step when !_playing && _run is { } run:
                _elapsed += StepMilliseconds;
                Turn(run: run);
                break;
            case FightPanel.Reset:
                _playing = false;
                Start();
                break;
            case FightPanel.Situation:
                _playing = true;
                Start();
                break;
        }
    }

    /// <summary>Begins again when the playing is over.</summary>
    private void Turn(FightRun run)
    {
        if (_elapsed >= run.From + run.Length)
        {
            Start();
        }
    }

    /// <summary>
    /// Begins the chosen situation. When the numbers of the content files do not fit it, the status line of the page
    /// says why and nothing plays; another situation or Reset tries again.
    /// </summary>
    private void Start()
    {
        _gateway.RequireThread();
        if (_rules is not { } rules)
        {
            return;
        }

        try
        {
            Begin(rules: rules);
        }
        catch (Exception error) when (Wrong(error: error))
        {
            _run = null;
            _playing = false;
            _stage.Clear();
            _panel.Playing(playing: false);
            _root.SetMeta(name: "playing", value: false);
            _root.SetMeta(name: "effect", value: "error");
            _root.GetNode<Label>(path: "Status").Text = Report(error: error);
        }
    }

    /// <summary>
    /// Begins the chosen situation with new figures. The time of the run only goes on, because the figures of the
    /// game refuse an older state.
    /// </summary>
    private void Begin(FightRules rules)
    {
        _gateway.RequireThread();
        FightSituation situation = _panel.Chosen;
        _number++;
        _run = new FightRun(situation: situation, outcome: rules.Outcome(situation: situation), number: _number,
                from: (long)_elapsed + 1);
        _elapsed = _run.From;
        _stage.Clear();
        for (int figure = 0; figure < FightStage.Figures; figure++)
        {
            Project();
        }
    }

    private void Project()
    {
        _gateway.RequireThread();
        if (_run is { } run)
        {
            _stage.Show(run: run, elapsed: _elapsed);
            Describe(run: run);
        }
    }

    private void Describe(FightRun run)
    {
        _gateway.RequireThread();
        _panel.Playing(playing: _playing);
        FightOutcome outcome = run.Outcome;
        string effect = run.Situation.Striker is null ? "no blow" : run.Situation.Kills ? "kill" : outcome.Effect;
        _root.SetMeta(name: "fight", value: run.Situation.Id);
        _root.SetMeta(name: "time", value: _elapsed - run.From);
        _root.SetMeta(name: "effect", value: effect);
        _root.SetMeta(name: "playing", value: _playing);
        double seconds = (_elapsed - run.From) / 1000;
        string text = run.Situation.Label + string.Create(provider: CultureInfo.InvariantCulture,
                handler: $" · {seconds:0.00} s of {run.Length / 1000.0:0.00} s");
        _root.GetNode<Label>(path: "Status").Text = text + string.Create(provider: CultureInfo.InvariantCulture,
                handler: $" · wind-up {outcome.WindUp / 1000.0:0.00} s · {effect} · push {outcome.Push / 10.0:0.0} u");
    }
}
