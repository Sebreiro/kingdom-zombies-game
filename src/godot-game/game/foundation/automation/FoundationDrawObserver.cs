using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Godot;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.World;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Automation;

/// <summary>Observes completed native draws without changing controls, sessions or authoritative state.</summary>
internal sealed class FoundationDrawObserver
{
    internal FoundationDrawObserver(Control root, MainThreadGateway gateway)
    {
        _root = root;
        _gateway = gateway;
    }

    /// <summary>Gets or sets the newest frame record; none until the first frame is sampled.</summary>
    internal string? Sample { get; set; }

    /// <summary>Gets whether it draws, so it needs the complete world of every frame.</summary>
    internal bool Attached => _attached;

    /// <summary>Gets whether a driver asked for a picture that is not taken yet.</summary>
    internal bool CaptureWaits => _attached && File.Exists(path: Path.Combine(path1: Directory, path2: RequestFile));

    internal void Start()
    {
        _gateway.RequireThread();
        _directory = FoundationObservationScope.Directory();
        if (_directory is not null && !OS.HasFeature(tagName: "headless"))
        {
            RenderingServer.FramePostDraw += Draw;
            _attached = true;
        }
    }

    internal void Stop()
    {
        _gateway.RequireThread();
        if (_attached) { RenderingServer.FramePostDraw -= Draw; }
        _attached = false;
    }

    internal string InspectControls(string sample)
    {
        using var document = JsonDocument.Parse(json: sample);
        _sample = document.RootElement;
        ObserveControls();
        return Serialize(width: 1280, height: 720, focused: false, cameraX: 0);
    }

    private const string RequestFile = "draw.request";

    private readonly Control _root;
    private readonly MainThreadGateway _gateway;
    private readonly List<object> _actors = [];
    private readonly List<object> _appearance = [];
    private readonly List<object> _controls = [];
    private string? _directory;
    private bool _attached;
    private long _frame;
    private ulong _drawMicroseconds;
    private JsonElement _sample;
    private Node2D? _world;
    private bool _crosshair;
    private string? _checkpoint;
    private static readonly string[] _controlPaths = ["Menu/Start", "Menu/Host", "Menu/Join", "Menu/Quit",
        "Menu/Sound", "Menu/Profiles", "Menu/Name", "Menu/NewProfile", "Menu/Error", "Browser/Refresh",
        "Browser/Address", "Browser/JoinAddress", "Browser/Footer/JoinSession", "Browser/Footer/Cancel",
        "Browser/Footer/Back", "Browser/Feedback", "Browser/Discovery", "Browser/Detail", "Browser/Summary",
        "Browser/Scroll", "Roster/Header", "Roster/Player1", "Roster/Player2", "Roster/Player3", "Roster/Player4",
        "Roster/Waiting", "Hint"];
    private string Directory => _directory ?? throw new InvalidDataException(message: "DRAW_DIRECTORY");

    private void Draw()
    {
        _gateway.RequireThread();
        if (Sample is not { } sample)
        {
            return;
        }

        _drawMicroseconds = Time.GetTicksUsec();
        _frame++;
        using var document = JsonDocument.Parse(json: sample);
        _sample = document.RootElement;
        _world = _root.GetNodeOrNull<Node2D>(path: "World");
        _crosshair = _root.GetNodeOrNull<Node2D>(path: "WorldInput/Aim")?.IsVisibleInTree() == true;
        ObserveActors();
        ObserveControls();
        _checkpoint = Request();
        if (_checkpoint is not null) { Capture(); }
        Write(width: 1280, height: 720);
    }

    private void ObserveActors()
    {
        _gateway.RequireThread();
        _actors.Clear();
        _appearance.Clear();
        if (_world is null || !_sample.TryGetProperty(propertyName: "snapshot", value: out JsonElement snapshot)
                || snapshot.ValueKind is JsonValueKind.Null) { return; }
        foreach (JsonElement participant in snapshot.GetProperty(propertyName: "Participants").EnumerateArray())
        {
            if (participant.GetProperty(propertyName: "Ready").GetBoolean()) { ObserveActor(participant: participant); }
        }
        ObserveAppearance();
    }

    private void ObserveAppearance()
    {
        _gateway.RequireThread();
        if (_world is null || !_sample.TryGetProperty(propertyName: "survivors", value: out JsonElement phase)
                || phase.ValueKind is not JsonValueKind.Object
                || !phase.TryGetProperty(propertyName: "World", value: out JsonElement state)
                || state.ValueKind is not JsonValueKind.Object
                || _world.GetNodeOrNull<Node2D>(path: "RunAppearance") is not { } native)
        {
            return;
        }

        if (_world.GetNodeOrNull<Polygon2D>(path: "NearbySelection") is { } selection
                && selection.GetNodeOrNull<Line2D>(path: "NearbyOutline") is { } outline)
        {
            Vector2 screen = outline.GetGlobalTransformWithCanvas().Origin;
            _appearance.Add(item: new
            {
                id = selection.GetMeta(name: "subject").AsString(),
                kind = "NearbySelection",
                screenX = screen.X,
                screenY = screen.Y,
                visible = selection.IsVisibleInTree(),
                outlined = outline.IsVisibleInTree() && outline.Closed && outline.Points.Length >= 3
            });
        }

        foreach (string kind in new[] { "Actors", "Corpses", "Arrows" })
        {
            foreach (JsonElement row in state.GetProperty(propertyName: kind).EnumerateArray())
            {
                string id = row.GetProperty(propertyName: "Id").ToString();
                string name = kind is "Arrows" ? "Arrow_" + id : FoundationActorNode.Name(actorId: id);
                if (native.GetNodeOrNull<Node2D>(path: name) is { } found)
                {
                    Vector2 screen = found.GetGlobalTransformWithCanvas().Origin;
                    _appearance.Add(item: new
                    {
                        id,
                        kind,
                        screenX = screen.X,
                        screenY = screen.Y,
                        visible = found.IsVisibleInTree(),
                        crown = found.GetNodeOrNull<CanvasItem>(path: "Rig/Art/Crown")
                                ?.IsVisibleInTree() == true,
                        bowStage = found.GetMeta(
                                name: "bow_stage", @default: "inactive").AsString()
                    });
                }
            }
        }
    }

    private void ObserveActor(JsonElement participant)
    {
        _gateway.RequireThread();
        JsonElement actor = participant.GetProperty(propertyName: "Actor");
        string actorId = actor.GetProperty(propertyName: "ActorId").GetString()
                ?? throw new InvalidDataException(message: "DRAW_ACTOR_ID");
        bool local = IsLocal(participant: participant);
        Node2D world = _world ?? throw new InvalidDataException(message: "DRAW_WORLD");
        Node2D node = world.GetNode<Node2D>(path: local ? "Player" : FoundationActorNode.Name(actorId: actorId));
        Vector2 screen = node.GetGlobalTransformWithCanvas().Origin;
        Label name = node.GetNode<Label>(path: "Marker");
        _actors.Add(item: new
        {
            actorId,
            playerId = actor.GetProperty(propertyName: "PlayerId").GetString(),
            bindingId = participant.GetProperty(propertyName: "BindingId").GetString(),
            local,
            x = node.Position.X,
            y = node.Position.Y,
            screenX = screen.X,
            screenY = screen.Y,
            nameX = (name.GetGlobalTransformWithCanvas() * (name.Size / 2)).X,
            facing = node.GetMeta(name: "facing").AsInt32(),
            visible = node.IsVisibleInTree(),
            insideCamera = screen.X >= 16 && screen.X <= 1264 && screen.Y >= 112 && screen.Y <= 704
        });
    }

    private bool IsLocal(JsonElement participant)
    {
        return StringComparer.Ordinal.Equals(x: participant.GetProperty(propertyName: "BindingId").GetString(),
                y: _sample.GetProperty(propertyName: "bindingId").GetString());
    }

    private void ObserveControls()
    {
        _gateway.RequireThread();
        _controls.Clear();
        foreach (string path in _controlPaths)
        {
            ObserveControl(path: path);
        }

        foreach (Node child in _root.GetNode<Control>(path: "Browser/Scroll/Rows").GetChildren())
        {
            if (child is Control control)
            {
                ObserveControl(path: _root.GetPathTo(node: control).ToString());
            }
        }

        if (!_sample.TryGetProperty(propertyName: "survivors", value: out JsonElement phase)
                || phase.ValueKind is not JsonValueKind.Object)
        {
            return;
        }

        var remaining = new Stack<Node>();
        foreach (string layer in new[] { "RunHud", "InventoryWorkspace", "SpectatorCard", "DamageTint",
                "ControlTransferred", "CampWindow", "SitePanel", "CampCues", "RunMenu", "CampaignMap", "MapStrip",
                "RallyPanel", "RallyNotice", "OutcomeCard", "DefeatScreen" })
        {
            if (_root.GetNodeOrNull<Control>(path: layer) is { } present)
            {
                remaining.Push(item: present);
            }
        }

        while (remaining.TryPop(result: out Node? node))
        {
            if (node is Control control && control.IsVisibleInTree()
                    && (control is Button or Label or LineEdit
                            || (string)control.Name is "ItemCells" or "PlacementPreview" or "DamageTint" or "MapStrip"
                                    or "CampaignMap" or "Picture" or "RallyPanel" or "OutcomeCard" or "DefeatScreen"
                                    or "Surface"))
            {
                ObserveControl(path: _root.GetPathTo(node: control).ToString());
            }

            foreach (Node child in node.GetChildren())
            {
                remaining.Push(item: child);
            }
        }
    }

    /// <summary>
    /// Records one control. Beside its rect, <c>drawn</c> is the part that can draw on screen (D-32): a Label with an
    /// empty style box draws only its visible text lines at its vertical alignment, and every ancestor with
    /// ClipContents (a ScrollContainer among them) cuts the result to its own rect. It is null when nothing remains.
    /// </summary>
    private void ObserveControl(string path)
    {
        _gateway.RequireThread();
        Control control = _root.GetNode<Control>(path: path);
        Rect2 rect = control.GetGlobalRect();
        string text = control is Label label ? label.Text
                : control is Button button ? button.Text : control is LineEdit edit ? edit.Text : "";
        float measured = control.GetThemeFont(name: "font").GetMultilineStringSize(text: text,
                fontSize: control.GetThemeFontSize(name: "font_size")).X;
        float room = control.Size.X - (control is Label or Button
                ? control.GetThemeStylebox(name: "normal").GetMinimumSize().X : 0);
        Rect2? enclosure = Enclosure(control: control);
        bool clipped = (text.Length > 0 && (rect.Size.X <= 0 || rect.Size.Y <= 0 || control switch
        {
            Label shown => shown.GetLineCount() > shown.GetVisibleLineCount()
                    || (shown.AutowrapMode == TextServer.AutowrapMode.Off && measured > room + 0.5f),
            Button => measured > room + 0.5f,
            _ => false,
        })) || Obstructed(control: control, rect: rect, enclosure: enclosure);
        (float Top, float Height) band = (rect.Position.Y, rect.Size.Y);
        if (control is Label words && words.GetThemeStylebox(name: "normal") is StyleBoxEmpty style)
        {
            band = FoundationPresentation.TextBand(top: rect.Position.Y, height: rect.Size.Y,
                    alignment: words.VerticalAlignment switch
                    {
                        VerticalAlignment.Center => PresentationTextAlignment.Center,
                        VerticalAlignment.Bottom => PresentationTextAlignment.Bottom,
                        VerticalAlignment.Fill => PresentationTextAlignment.Fill,
                        _ => PresentationTextAlignment.Top,
                    }, lines: words.GetVisibleLineCount(), lineHeight: words.GetLineHeight(),
                    lineSpacing: words.GetThemeConstant(name: "line_spacing"),
                    marginTop: style.GetMargin(margin: Side.Top), marginBottom: style.GetMargin(margin: Side.Bottom));
        }
        (int z, int layer, List<(float Left, float Top, float Right, float Bottom)> clips) = Above(control: control);
        (float Left, float Top, float Right, float Bottom)? drawn = FoundationPresentation.Clipped(
                extent: (rect.Position.X, band.Top, rect.End.X, band.Top + band.Height), clips: clips);
        _controls.Add(item: new
        {
            path,
            x = rect.GetCenter().X,
            y = rect.GetCenter().Y,
            session = control.GetMeta(name: "session", @default: "").AsString(),
            width = rect.Size.X,
            height = rect.Size.Y,
            z,
            layer,
            visible = control.IsVisibleInTree(),
            selectedIndex = control is OptionButton selector ? selector.Selected : -1,
            popupVisible = control is OptionButton popup ? popup.GetPopup().Visible : false,
            popupFocusedIndex = control is OptionButton highlight ? highlight.GetPopup().GetFocusedItem() : -1,
            focused = control.HasFocus(),
            disabled = control is BaseButton { Disabled: true },
            tooltip = control.TooltipText,
            interactive = Interactive(node: control),
            text,
            clipped,
            bounds = Edges(edges: enclosure is { } box ? (box.Position.X, box.Position.Y, box.End.X, box.End.Y) : null),
            drawn = Edges(edges: drawn)
        });
    }

    /// <summary>
    /// Gets what the ancestors of a control decide: which of two controls draws over the other, by the higher Z and at
    /// equal Z by the later child of the scene root, and the rects that cut what it draws.
    /// </summary>
    private (int z, int layer, List<(float Left, float Top, float Right, float Bottom)> clips) Above(Control control)
    {
        _gateway.RequireThread();
        int z = 0;
        int layer = 0;
        bool relative = true;
        for (CanvasItem? item = control; item is not null && item != _root; item = item.GetParent() as CanvasItem)
        {
            z += relative ? item.ZIndex : 0;
            relative &= item.ZAsRelative;
            layer = item.GetIndex();
        }

        var clips = new List<(float Left, float Top, float Right, float Bottom)>();
        for (Node? node = control.GetParent(); node is Control parent; node = parent.GetParent())
        {
            Rect2 clip = parent.GetGlobalRect();
            if (parent.ClipContents) { clips.Add(item: (clip.Position.X, clip.Position.Y, clip.End.X, clip.End.Y)); }
        }

        return (z, layer, clips);
    }

    /// <summary>
    /// The region an interactive control must stay inside: the rect of its nearest Panel ancestor, through any
    /// containers between them (the spectator teammate rows sit in a VBoxContainer of the card), within the 1280×720
    /// screen; the screen alone without a Panel ancestor. Null for a control that is not interactive and for one under
    /// a ScrollContainer below that panel, which clips its rows by design (a scrolled nearby list row passes the panel
    /// edge while hidden).
    /// </summary>
    private Rect2? Enclosure(Control control)
    {
        _gateway.RequireThread();
        if (!Interactive(node: control))
        {
            return null;
        }

        var screen = new Rect2(x: 0, y: 0, width: 1280, height: 720);
        for (Node? node = control.GetParent(); node is not null; node = node.GetParent())
        {
            if (node is ScrollContainer)
            {
                return null;
            }

            if (node is Panel panel)
            {
                return panel.GetGlobalRect().Intersection(b: screen);
            }
        }

        return screen;
    }

    /// <summary>
    /// Godot draws a control at least at its themed minimum size, so a hand-placed button can grow under a later
    /// sibling or past its panel while its own rect still fits its text. An interactive control is therefore clipped
    /// when a later visible interactive sibling, which draws over it, intersects it, or when it leaves its
    /// <paramref name="enclosure"/> (<see cref="Enclosure"/>): its panel or the screen.
    /// </summary>
    private bool Obstructed(Control control, Rect2 rect, Rect2? enclosure)
    {
        _gateway.RequireThread();
        if (!Interactive(node: control) || control.GetParent() is not Control parent)
        {
            return false;
        }

        Rect2 inner = rect.Grow(by: -0.5f);
        if (enclosure is { } region && !region.Encloses(b: inner))
        {
            return true;
        }

        for (int index = control.GetIndex() + 1; index < parent.GetChildCount(); index++)
        {
            if (parent.GetChild(idx: index) is Control later && Interactive(node: later) && later.IsVisibleInTree()
                    && later.GetGlobalRect().Intersects(b: inner))
            {
                return true;
            }
        }

        return false;
    }

    private static bool Interactive(Node node)
    {
        return node is BaseButton or LineEdit;
    }

    private static object? Edges((float Left, float Top, float Right, float Bottom)? edges)
    {
        return edges is { } extent
                ? new { left = extent.Left, top = extent.Top, right = extent.Right, bottom = extent.Bottom } : null;
    }

    private string? Request()
    {
        string file = Path.Combine(path1: Directory, path2: RequestFile);
        return FoundationDrawRequest.Consume(file: file, nonce:
                _sample.GetProperty(propertyName: "nonce").GetString() ?? "");
    }

    private void Capture()
    {
        _gateway.RequireThread();
        using Image image = _root.GetViewport().GetTexture().GetImage();
        string file = Path.Combine(path1: Directory, path2: _checkpoint + ".png");
        if (File.Exists(path: file) || image.GetWidth() != 1280 || image.GetHeight() != 720
                || image.SavePng(path: file) != Error.Ok)
        {
            throw new InvalidDataException(message: "DRAW_IMAGE");
        }
    }

    private void Write(int width, int height)
    {
        _gateway.RequireThread();
        string record = Serialize(width: width, height: height, focused: _root.GetWindow().HasFocus(),
                cameraX: _world is null ? 0 : (float)WorldCamera.At(worldOffsetX: _world.Position.X));
        File.AppendAllText(path: Path.Combine(path1: Directory, path2: "draws.ndjson"), contents: record + "\n");
        if (_checkpoint is not null)
        {
            FoundationCapturePublication.Publish(file: Path.Combine(path1: Directory,
                    path2: _checkpoint + ".json"), record: record);
        }
    }

    private string Serialize(int width, int height, bool focused, float cameraX)
    {
        return JsonSerializer.Serialize(value: new
        {
            nonce = _sample.GetProperty(propertyName: "nonce"),
            pid = System.Environment.ProcessId,
            role = System.Environment.GetEnvironmentVariable(variable: "KZ_LAN_ROLE"),
            profile = _sample.GetProperty(propertyName: "profile").ValueKind is JsonValueKind.Null ? (string?)null
                    : _sample.GetProperty(propertyName: "profile").GetProperty(propertyName: "PlayerId").GetString(),
            playerId = _sample.GetProperty(propertyName: "playerId"),
            bindingId = _sample.GetProperty(propertyName: "bindingId"),
            snapshot = _sample.GetProperty(propertyName: "snapshot"),
            input = _sample,
            drawn = _frame > 0,
            drawFrame = _frame,
            drawMicroseconds = _drawMicroseconds,
            checkpoint = _checkpoint,
            width,
            height,
            actors = _actors,
            controls = _controls,
            focused,
            cameraX,
            appearance = _appearance,
            crosshair = _crosshair
        });
    }
}
