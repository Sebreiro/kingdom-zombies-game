using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using Godot;
using KingdomZombies.Inspection.Identity;
using KingdomZombies.Proofs;

namespace KingdomZombies.Inspection.Viewer;

/// <summary>Owns the native widget gallery and the source symbols of one library preview.</summary>
internal sealed class ResourceGallery
{
    internal ResourceGallery(MainThreadGateway gateway, string id, ResourceControls controls,
            Func<string, byte[]> uiBytes)
    {
        _gateway = gateway;
        _id = id;
        _controls = controls;
        _uiBytes = uiBytes;
    }

    internal void Attach(Control surface, JsonElement definition)
    {
        _surface = surface;
        _uiDefinition = definition;
    }

    internal void Close()
    {
        _gateway.RequireThread();
        foreach (AtlasTexture texture in _uiTextures)
        {
            texture.Dispose();
        }
        _uiTextures.Clear();
    }

    internal void SelectUiGallery()
    {
        _gateway.RequireThread();
        foreach (Node child in Surface.GetChildren())
        {
            Surface.RemoveChild(node: child);
            child.QueueFree();
        }
        var rows = new VBoxContainer { Name = "Gallery", CustomMinimumSize = new Vector2(x: 680, y: 0) };
        Surface.AddChild(node: rows);
        if (_id is "UI-08")
        {
            JsonElement desktop = _uiDefinition.GetProperty(propertyName: "desktop");
            string path = IdentityJson.Text(value: desktop.GetProperty(propertyName: "sourceApplication"),
                    name: "path");
            _ = _uiBytes(arg: path);
            rows.AddChild(node: new Label { Text = IdentityJson.Text(value: desktop, name: "title") });
            ProjectUiSymbol(parent: rows, key: "title-emblem");
            rows.AddChild(node: new TextureRect
            {
                Name = "CurrentIcon",
                Texture = HubResources.Keep(resource: ResourceLoader.Load<Texture2D>(path: "res://" + path)),
                CustomMinimumSize = new Vector2(x: 256, y: 256)
            });
        }
        else if (_id is "UI-02")
        {
            ProjectTypography(parent: rows);
        }
        else
        {
            foreach (JsonElement control in _uiDefinition.GetProperty(propertyName: "controls").EnumerateArray())
            {
                string name = control.GetString() ?? throw new InvalidDataException(message: "RESOURCE_UI_CONTROL");
                Node widget = UiWidget(name: name);
                widget.Name = name;
                widget.SetMeta(name: "ui_control", value: name);
                rows.AddChild(node: widget);
                if (widget is Control item)
                {
                    item.CustomMinimumSize = new Vector2(x: 360, y: 40);
                    item.TooltipText = name + " · " + _controls.State;
                }
            }
        }
    }

    internal void ProjectUiSymbol(Node parent, string key)
    {
        _gateway.RequireThread();
        Node? old = parent.GetNodeOrNull<Node>(path: "SourceSymbol");
        old?.Free();
        foreach (AtlasTexture previous in _uiTextures)
        {
            previous.Dispose();
        }
        _uiTextures.Clear();
        string path = IdentityJson.Text(value: _uiDefinition.GetProperty(propertyName: "atlas"), name: "path");
        _ = _uiBytes(arg: path);
        int[] region = [.. _uiDefinition.GetProperty(propertyName: "regions").GetProperty(propertyName: key)
                .EnumerateArray().Select(selector: value => value.GetInt32())];
        var texture = new AtlasTexture
        {
            Atlas = HubResources.Keep(resource: ResourceLoader.Load<Texture2D>(
                    path: "res://" + path)),
            Region = new Rect2(x: region[0], y: region[1], width: region[2], height: region[3]),
            FilterClip = true
        };
        _uiTextures.Add(item: texture);
        var symbol = new TextureRect
        {
            Name = "SourceSymbol",
            Texture = texture,
            CustomMinimumSize = new Vector2(x: region[2], y: region[3])
        };
        symbol.SetMeta(name: "ui_symbol", value: key);
        parent.AddChild(node: symbol);
    }

    private readonly MainThreadGateway _gateway;
    private readonly string _id;
    private readonly ResourceControls _controls;
    private readonly Func<string, byte[]> _uiBytes;
    private Control? _surface;
    private JsonElement _uiDefinition;
    private readonly List<AtlasTexture> _uiTextures = [];

    private Control Surface => _surface ?? throw new InvalidOperationException(message: "RESOURCE_UI_SURFACE");

    private Node UiWidget(string name)
    {
        _gateway.RequireThread();
        return name switch
        {
            "Button" => new Button
            {
                Text = name + " · " + _controls.State,
                ToggleMode = true,
                ButtonPressed = _controls.State is "pressed",
                Disabled = _controls.State is "disabled"
            },
            "PanelContainer" or "TooltipPanel" or "ToastPanel" => new PanelContainer
            {
                ThemeTypeVariation = name,
            },
            "TabBar" => UiTabs(),
            "ItemList" => UiItems(),
            "HScrollBar" => new HScrollBar { MinValue = 0, MaxValue = 100, Page = 20, Value = 25 },
            "VScrollBar" => new VScrollBar { MinValue = 0, MaxValue = 100, Page = 20, Value = 25 },
            "LineEdit" => new LineEdit
            {
                Text = _controls.State is "empty" ? "" : "KingdomZombies · " + _controls.State,
                PlaceholderText = "Empty input",
                Editable = _controls.State is not "disabled"
            },
            "TextEdit" => new TextEdit
            {
                Text = "KingdomZombies · " + _controls.State,
                Editable = _controls.State is not "disabled"
            },
            "HSlider" => new HSlider
            {
                MinValue = 0,
                MaxValue = 100,
                Value = 50,
                Editable = _controls.State is not "disabled"
            },
            "VSlider" => new VSlider
            {
                MinValue = 0,
                MaxValue = 100,
                Value = 50,
                Editable = _controls.State is not "disabled"
            },
            "CheckBox" => new CheckBox
            {
                Text = name + " · " + _controls.State,
                ButtonPressed = _controls.State is "selected",
                Disabled = _controls.State is "disabled"
            },
            "PopupPanel" => new PopupPanel(),
            _ => throw new InvalidDataException(message: "RESOURCE_UI_CONTROL " + name),
        };
    }

    private TabBar UiTabs()
    {
        _gateway.RequireThread();
        var tabs = new TabBar();
        tabs.AddTab(title: "Resources");
        tabs.AddTab(title: "Details");
        tabs.CurrentTab = _controls.State is "selected" ? 1 : 0;
        return tabs;
    }

    private ItemList UiItems()
    {
        _gateway.RequireThread();
        var items = new ItemList();
        foreach (JsonElement fixture in _uiDefinition.GetProperty(propertyName: "fixtures").EnumerateArray())
        {
            items.AddItem(text: IdentityJson.Text(value: fixture, name: "label"));
        }
        return items;
    }

    private void ProjectTypography(Node parent)
    {
        _gateway.RequireThread();
        foreach (JsonElement font in _uiDefinition.GetProperty(propertyName: "fonts").EnumerateArray())
        {
            string path = IdentityJson.Text(value: font, name: "path");
            byte[] value = _uiBytes(arg: path);
            if (!IdentityJson.Same(left: Convert.ToHexStringLower(inArray: SHA256.HashData(source: value)),
                    right: IdentityJson.Text(value: font, name: "sha256")))
            {
                throw new InvalidDataException(message: "RESOURCE_UI_FONT " + path);
            }
            foreach (JsonElement type in _uiDefinition.GetProperty(propertyName: "typography").EnumerateArray())
            {
                var label = new Label
                {
                    Text = IdentityJson.Text(value: font, name: "role") + " · "
                            + IdentityJson.Text(value: type, name: "role") + " · KingdomZombies Élodie 123"
                };
                label.AddThemeFontOverride(name: "font", font: HubResources.Keep(
                        resource: ResourceLoader.Load<Font>(path: "res://" + path)));
                label.AddThemeFontSizeOverride(name: "font_size", fontSize: type.GetProperty(
                        propertyName: "size").GetInt32());
                label.SetMeta(name: "font_source", value: path);
                parent.AddChild(node: label);
            }
        }
        foreach (JsonProperty color in _uiDefinition.GetProperty(propertyName: "palette").EnumerateObject())
        {
            parent.AddChild(node: new Label
            {
                Text = color.Name + " " + color.Value.GetString(),
                Modulate = Color.FromHtml(rgba: color.Value.GetString() ?? "")
            });
        }
    }
}
