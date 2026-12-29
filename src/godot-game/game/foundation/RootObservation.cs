using System;
using System.Globalization;
using System.IO;
using System.Text.Json;
using Godot;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Automation;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation;

/// <summary>Reads the smoke observation request and writes the checkpoint capture of the scene root.</summary>
internal static class RootObservation
{
    internal static string? Request(FoundationCoordinator? coordinator, bool capturing)
    {
        string? nonce = System.Environment.GetEnvironmentVariable(variable: "KZ_SOLO_NONCE");
        string? output = System.Environment.GetEnvironmentVariable(variable: "KZ_SOLO_OUTPUT");
        if (nonce is null || output is null || capturing)
        {
            return null;
        }

        string request = Path.Combine(path1: output, path2: "observe.request");
        if (!File.Exists(path: request))
        {
            return null;
        }

        string[] parts;
        try
        {
            parts = File.ReadAllText(path: request).Trim().Split(separator: '@');
        }
        catch (IOException)
        {
            return null;
        }
        string checkpoint = parts[0];
        if (parts.Length == 2 && coordinator?.LocalActor is FoundationActorState observed
                && observed.ElapsedMilliseconds < long.Parse(s: parts[1], provider: CultureInfo.InvariantCulture))
        {
            return null;
        }
        File.Delete(path: request);
        if (!FoundationObservationScope.ValidCheckpoint(value: checkpoint, maximumLength: 48))
        {
            throw new InvalidOperationException(message: "OBSERVATION_CHECKPOINT");
        }

        return checkpoint;
    }

    internal static void Write(Control root, MainThreadGateway gateway, string checkpoint,
            FoundationCoordinator? coordinator, long inputEvents, int direction)
    {
        gateway.RequireThread();
        string output = System.Environment.GetEnvironmentVariable(variable: "KZ_SOLO_OUTPUT")
                ?? throw new InvalidOperationException(message: "OBSERVATION_OUTPUT");
        using Image image = root.GetViewport().GetTexture().GetImage();
        Error result = image.SavePng(path: Path.Combine(path1: output, path2: checkpoint + ".png"));
        if (result != Error.Ok)
        {
            throw new InvalidOperationException(message: "OBSERVATION_IMAGE: " + result);
        }

        string observation = Path.Combine(path1: output, path2: checkpoint + ".json");
        File.WriteAllText(path: observation + ".tmp", contents:
                JsonSerializer.Serialize(value: new
                {
                    nonce = System.Environment.GetEnvironmentVariable(variable: "KZ_SOLO_NONCE"),
                    checkpoint,
                    actors = root.GetTree().GetNodesInGroup(group: "foundation-actor").Count,
                    actor = coordinator?.LocalActor,
                    inputEvents,
                    direction,
                    startFocused = root.GetNode<Button>(path: "Menu/Start").HasFocus(),
                    quitFocused = root.GetNode<Button>(path: "Menu/Quit").HasFocus(),
                    focusedControl = root.GetViewport().GuiGetFocusOwner()?.Name.ToString(),
                    startX = root.GetNode<Button>(path: "Menu/Start").GetGlobalRect().GetCenter().X,
                    startY = root.GetNode<Button>(path: "Menu/Start").GetGlobalRect().GetCenter().Y,
                    quitX = root.GetNode<Button>(path: "Menu/Quit").GetGlobalRect().GetCenter().X,
                    quitY = root.GetNode<Button>(path: "Menu/Quit").GetGlobalRect().GetCenter().Y,
                    errorVisible = root.GetNode<Control>(path: "Menu/Error").Visible
                            || root.GetNodeOrNull<Control>(path: "Setup/Side/Error")?.IsVisibleInTree() == true,
                    menuVisible = root.GetNode<Control>(path: "Menu").Visible,
                    cameraX = coordinator?.LocalActor is not null
                            && root.GetNodeOrNull<Node2D>(path: "World") is { } world
                            ? WorldCamera.At(worldOffsetX: world.Position.X) : 0,
                    focused = root.GetWindow().HasFocus(),
                    width = image.GetWidth(),
                    height = image.GetHeight(),
                }));
        File.Move(sourceFileName: observation + ".tmp", destFileName: observation);
    }
}
