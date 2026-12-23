using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Inspection.Rig;
using KingdomZombies.Proofs;

namespace KingdomZombies.Inspection;

/// <summary>
/// The hub page of the eight humanoid bodies and their animations. It shows the rig of the chosen body, posed from
/// the chosen clip at an exact time, with the chosen worn and held layers. Stepping moves the clip time by a fixed
/// amount and playing follows the frame time. The page node carries the obligation, body, clip, time and shown
/// layers as metadata.
/// </summary>
internal sealed class RigPreview
{
    internal static bool Handles(string id)
    {
        return RigDefaults.Handles(id: id);
    }

    internal static RigPreview? TryOpenAttached(InspectionShell? shell, MainThreadGateway gateway,
            Func<string, byte[]?> read, string id, Node2D owner)
    {
        gateway.RequireThread();
        string resource = Library;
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

    internal void Tick(double delta)
    {
        _gateway.RequireThread();
        if (_attached && _playing && double.IsFinite(d: delta) && delta > 0)
        {
            _time = (_time + delta) % Figure.Length(clip: _clip);
            Project();
        }
    }

    internal void Detach()
    {
        _gateway.RequireThread();
        _attached = false;
        _playing = false;
        _panel.Detach();
    }

    private const string Library = "content/animation/locomotion-melee.json";
    private const string Bow = "content/animation/bow.json";
    private const double StepSeconds = 0.05;

    /// <summary>
    /// The size of every body on the page, so bodies and clips stay comparable. The highest reach of all, a brute that
    /// swings a long weapon, is 436 pixels above the feet and still ends below the status line.
    /// </summary>
    private const float Zoom = 0.56f;

    private static readonly Vector2 _feet = new(x: 195, y: 272);

    private readonly Node2D _root;
    private readonly MainThreadGateway _gateway;
    private readonly RigScenes _scenes;
    private readonly RigPanel _panel;
    private readonly string _id;
    private RigFigure? _figure;
    private string _body;
    private string _clip;
    private double _time;
    private bool _playing;
    private bool _attached;

    private RigPreview(Node2D root, MainThreadGateway gateway, Func<string, byte[]?> read, string id)
    {
        _root = root;
        _gateway = gateway;
        _id = id;
        _body = RigDefaults.Body(id: id);
        (_clip, _time) = RigDefaults.Clip(id: id);
        _scenes = new RigScenes(gateway: gateway, read: read);
        _panel = new RigPanel(gateway: gateway, changed: Changed, pressed: Pressed);
    }

    private RigFigure Figure => _figure ?? throw new InvalidOperationException(message: "CHARACTER_DETACHED");

    private static RigPreview OpenAttached(InspectionShell? shell, MainThreadGateway gateway,
            Func<string, byte[]?> read, string id)
    {
        if (shell is null)
        {
            throw new InvalidDataException(message: "CHARACTER_SHELL_MISSING");
        }

        var root = new Node2D { Name = "Character" };
        shell.Install(preview: root);
        var result = new RigPreview(root: root, gateway: gateway, read: read, id: id);
        try
        {
            result.Attach(read: read);
        }
        catch (Exception error) when (error is InvalidDataException or JsonException or FormatException)
        {
            result.Detach();
            throw;
        }

        return result;
    }

    private static IEnumerable<string> Declared(Func<string, byte[]?> read, string path, string id, string missing)
    {
        JsonElement definition = DefinitionReader.Read(bytes: read(arg: path)
                ?? throw new InvalidDataException(message: missing + " " + path), expectedId: id);
        if (!definition.TryGetProperty(propertyName: "clips", value: out JsonElement clips)
                || clips.ValueKind is not JsonValueKind.Object)
        {
            throw new InvalidDataException(message: "RIG_CLIPS_DECLARED " + id);
        }

        return [.. clips.EnumerateObject().Select(selector: clip => clip.Name)];
    }

    private void Attach(Func<string, byte[]?> read)
    {
        _gateway.RequireThread();
        string[] declared = [.. Declared(read: read, path: Library, id: "locomotion-melee",
                missing: "ANIMATION_MISSING"), .. Declared(read: read, path: Bow, id: "bow", missing: "BOW_MISSING")];
        _figure = new RigFigure(parent: _root, gateway: _gateway, scenes: _scenes, body: _body);
        string[] missing = [.. declared.Except(second: Figure.Clips(), comparer: StringComparer.Ordinal)];
        if (missing.Length > 0 || !declared.Contains(value: _clip, comparer: StringComparer.Ordinal))
        {
            throw new InvalidDataException(message: "RIG_CLIP_UNDECLARED " + (missing.FirstOrDefault() ?? _clip));
        }

        _panel.Build(root: _root, figure: Figure);
        _root.AddChild(node: new Label
        {
            Name = "Status",
            Position = new Vector2(x: 4, y: 0),
            Size = new Vector2(x: RigPanel.Right - 4, y: RigPanel.Top),
            ClipText = true,
        });
        _root.SetMeta(name: "obligation", value: _id);
        _attached = true;
        Restore();
    }

    private void Restore()
    {
        _panel.Clear();
        _root.RemoveMeta(name: "error");
        (_clip, _time) = RigDefaults.Clip(id: _id);
        _panel.Choose(id: "Body", value: _body);
        _panel.Choose(id: "Animation", value: _clip);
        foreach ((string slot, string item) in RigDefaults.Layers(id: _id))
        {
            _panel.Choose(id: slot, value: item);
        }

        _playing = false;
        Project();
    }

    private void Changed()
    {
        _gateway.RequireThread();
        if (!_attached)
        {
            return;
        }

        string body = _panel.Selected(id: "Body");
        if (!StringComparer.Ordinal.Equals(x: body, y: _body))
        {
            Swap(body: body);
        }

        string clip = _panel.Selected(id: "Animation");
        if (!StringComparer.Ordinal.Equals(x: clip, y: _clip))
        {
            _clip = clip;
            _time = StringComparer.Ordinal.Equals(x: clip, y: RigDefaults.Clip(id: _id).Clip)
                    ? RigDefaults.Clip(id: _id).Seconds : 0;
        }

        Project();
    }

    private void Swap(string body)
    {
        try
        {
            var next = new RigFigure(parent: _root, gateway: _gateway, scenes: _scenes, body: body);
            _root.MoveChild(childNode: next.Node, toIndex: 0);
            Figure.Close();
            next.Node.Name = "Rig";
            _figure = next;
            _body = body;
            _root.RemoveMeta(name: "error");
        }
        catch (Exception error) when (error is InvalidDataException or JsonException or FormatException)
        {
            _panel.Choose(id: "Body", value: _body);
            _root.SetMeta(name: "error", value: body + ": " + error.Message);
        }
    }

    private void Pressed(string id)
    {
        _gateway.RequireThread();
        if (!_attached)
        {
            return;
        }

        if (id is RigPanel.Reset)
        {
            Restore();
            return;
        }

        if (id is RigPanel.Play)
        {
            _playing = !_playing;
        }
        else if (!_playing)
        {
            double length = Figure.Length(clip: _clip);
            double next = Math.Round(value: _time + StepSeconds, digits: 4);
            _time = next > length ? 0 : next;
        }

        Project();
    }

    private void Project()
    {
        _gateway.RequireThread();
        RigFigure figure = Figure;
        int facing = _panel.Selected(id: "Facing") is "Left" ? -1 : 1;
        figure.Node.Position = _feet;
        figure.Node.Scale = new Vector2(x: facing * Zoom, y: Zoom);
        _panel.LockArrows();
        figure.Wear(worn: _panel.Worn());
        _time = Math.Min(val1: _time, val2: figure.Length(clip: _clip));
        figure.Pose(clip: _clip, seconds: _time);
        _panel.Playing(playing: _playing);
        _root.SetMeta(name: "body", value: _body);
        _root.SetMeta(name: "clip", value: _clip);
        _root.SetMeta(name: "time", value: _time);
        _root.SetMeta(name: "layers", value: figure.Shown);
        _root.SetMeta(name: "playing", value: _playing);
        _root.GetNode<Label>(path: "Status").Text = _id + " · " + _body + " · " + _clip + " · "
                + _time.ToString(format: "0.000", provider: CultureInfo.InvariantCulture) + " s of "
                + figure.Length(clip: _clip).ToString(format: "0.000", provider: CultureInfo.InvariantCulture) + " s";
    }
}
