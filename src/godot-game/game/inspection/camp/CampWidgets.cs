using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Proofs;
using static KingdomZombies.Inspection.Camp.CampJson;

namespace KingdomZombies.Inspection.Camp;

/// <summary>
/// Builds the camp labels, actions, icons and sale modal and owns the nodes and textures they create.
/// </summary>
internal sealed class CampWidgets
{
    internal CampWidgets(Control root, MainThreadGateway gateway, JsonElement icons)
    {
        _root = root;
        _gateway = gateway;
        _icons = icons;
    }

    /// <summary>Loads the theme of the hub panels and keeps it for the hub session.</summary>
    internal static Theme? HubTheme(MainThreadGateway gateway)
    {
        gateway.RequireThread();
        return HubResources.Keep(resource: ResourceLoader.Load<Theme>(path: "res://assets/ui/InspectionTheme.tres"));
    }

    internal void Own(Node node)
    {
        _owned.Add(item: node);
    }

    internal void AddLabel(Node parent, string name, string text, string id = "")
    {
        _gateway.RequireThread();
        var label = new Label
        {
            Name = name,
            Text = text,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            CustomMinimumSize = new Vector2(x: 0, y: 32),
            FocusMode = Control.FocusModeEnum.All
        };
        parent.AddChild(node: label);
        label.SetMeta(name: "resource_id", value: id);
    }

    internal void AddAction(Node parent, string name, string text, string reason, bool available)
    {
        _gateway.RequireThread();
        var button = new Button
        {
            Name = name,
            Text = text,
            Disabled = !available,
            FocusMode = available ? Control.FocusModeEnum.All : Control.FocusModeEnum.None,
            CustomMinimumSize = new Vector2(x: 0, y: 48),
            TooltipText = "Inspection example only. " + reason
        };
        parent.AddChild(node: button);
        AddLabel(parent: parent, name: name + "Reason", text: reason);
    }

    /// <summary>
    /// Adds the picture of an item: its region of the pixel sheets, or for an item outside their roster the drawing
    /// that the game shows. The caller owns the drawing.
    /// </summary>
    internal void AddIcon(Node parent, string id, Func<string, Texture2D?> drawing)
    {
        _gateway.RequireThread();
        bool pixel = _icons.EnumerateArray().Any(predicate: row => Same(left: Text(value: row, key: "id"), right: id));
        var image = new TextureRect
        {
            Name = "Icon",
            Texture = pixel ? Region(id: id) : drawing(arg: id)
                    ?? throw new InvalidDataException(message: "CAMP_ICON " + id),
            TextureFilter = pixel ? CanvasItem.TextureFilterEnum.Nearest
                    : CanvasItem.TextureFilterEnum.LinearWithMipmaps,
            CustomMinimumSize = new Vector2(x: 48, y: 48),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered
        };
        parent.AddChild(node: image);
        image.SetMeta(name: "resource_id", value: id);
    }

    internal void Clear()
    {
        _gateway.RequireThread();
        foreach (Node node in _owned)
        {
            _root.RemoveChild(node: node);
            node.Free();
        }

        _owned.Clear();
        foreach (AtlasTexture texture in _textures)
        {
            texture.Dispose();
        }

        _textures.Clear();
    }

    internal void Modal(int amount, int result)
    {
        _gateway.RequireThread();
        var panel = new PanelContainer
        {
            Name = "SaleConfirmation",
            Position = new Vector2(x: 300, y: 180),
            Size = new Vector2(x: 680, y: 300),
            ZIndex = 50,
            Theme = HubTheme(gateway: _gateway),
            MouseFilter = Control.MouseFilterEnum.Stop
        };
        var content = new VBoxContainer { Name = "Confirmation" };
        _root.AddChild(node: panel);
        _owned.Add(item: panel);
        panel.AddChild(node: content);
        AddLabel(parent: content, name: "Message", text: "Inspection confirmation · Sell "
                + amount.ToString(provider: CultureInfo.InvariantCulture) + " stash food · Result stash money "
                + result.ToString(provider: CultureInfo.InvariantCulture));
        AddAction(parent: content, name: "Confirm", text: "Confirm example", reason: "No gameplay transaction",
                available: true);
        AddAction(parent: content, name: "Cancel", text: "Return to sale example", reason: "Retain selection",
                available: true);
        content.GetNode<Button>(path: "Confirm").GrabFocus();
    }

    private readonly Control _root;
    private readonly MainThreadGateway _gateway;
    private readonly JsonElement _icons;
    private readonly List<Node> _owned = [];
    private readonly List<AtlasTexture> _textures = [];

    /// <summary>Makes the region of an item on the pixel sheets.</summary>
    private AtlasTexture Region(string id)
    {
        _gateway.RequireThread();
        JsonElement icon = Find(rows: _icons, id: id);
        int[] rectangle = [.. icon.GetProperty(propertyName: "atlasRect").EnumerateArray()
                .Select(selector: number => number.GetInt32())];
        string path = Text(value: icon, key: "texture");
        var texture = new AtlasTexture
        {
            Atlas = HubResources.Keep(resource: ResourceLoader.Load<Texture2D>(
                    path: "res://" + path)),
            Region = new Rect2(x: rectangle[0], y: rectangle[1], width: rectangle[2], height: rectangle[3])
        };
        _textures.Add(item: texture);
        return texture;
    }
}
