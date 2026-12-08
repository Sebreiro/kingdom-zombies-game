using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;
using KingdomZombies.Core;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Multiplayer.Abstractions;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Automation;

/// <summary>Writes read-only state observations without submitting input or mutating authority.</summary>
internal sealed class FoundationDiagnostics
{
    internal void Attach(Godot.Control root, MainThreadGateway gateway)
    {
        RecordLoadedAssemblies();
        _draw = new FoundationDrawObserver(root: root, gateway: gateway);
        _draw.Start();
    }

    internal void Detach()
    {
        _draw?.Stop();
    }

    internal void RecordInput(int key, bool pressed, bool echo)
    {
        _lastInput = new { key, pressed, echo };
    }

    internal void LostFocus()
    {
        _focusLosses++;
    }

    internal void Quitting()
    {
        string? directory = FoundationObservationScope.Directory();
        if (directory is null) { return; }
        string file = Path.Combine(path1: directory, path2: "quit.ack.json");
        string record = JsonSerializer.Serialize(value: new
        {
            action = "ordinary-Quit",
            pid = Environment.ProcessId,
            nonce = Environment.GetEnvironmentVariable(variable: "PHASE3_NONCE"),
            role = Environment.GetEnvironmentVariable(variable: "PHASE3_ROLE"),
            frame = _frame
        });
        File.WriteAllText(path: file + ".tmp", contents: record);
        File.Move(sourceFileName: file + ".tmp", destFileName: file);
    }

    internal void Observe(FoundationCoordinator? coordinator, long inputEvents, int direction,
            int nativeActors, bool polledRight, string? feedback = null, long nowMilliseconds = 0,
            FoundationServices? services = null, FoundationEquipmentProjection.Frame? appearance = null,
            (decimal x, decimal y)? attackAim = null, bool inventoryOpen = false, int inventorySlots = 0,
            (string kind, int page)? nearby = null, bool inventoryDetails = false, FoundationHudState? hud = null,
            FoundationSpectator? spectator = null, FoundationInventoryInteraction.ItemPress? itemPress = null,
            FoundationHudState.ClockView? clock = null, IReadOnlyList<string>? cues = null,
            FoundationCampInteraction.Observation? camp = null, IReadOnlyList<string>? worldCues = null,
            IReadOnlyList<string>? cueShown = null, IReadOnlyList<string>? campArt = null)
    {
        string? output = FoundationObservationScope.Directory();
        string? nonce = Environment.GetEnvironmentVariable(variable: "PHASE3_NONCE");
        if (output is null || nonce is null)
        {
            return;
        }

        string? local = coordinator?.LocalRunControl?.survivorId;
        FoundationEquipmentProjection.Subject? subject = appearance?.Actors.FirstOrDefault(predicate: actor =>
                StringComparer.Ordinal.Equals(x: actor.Id, y: local));
        (long sequence, string kind, string status, bool replayed)? authority = coordinator?.RunActionFeedback;
        string record = JsonSerializer.Serialize(value: new
        {
            nonce,
            pid = Environment.ProcessId,
            provenance = "read-only-state-observation",
            nowMilliseconds,
            runtimeVersion = Environment.Version.ToString(),
            inputDriver = Environment.GetEnvironmentVariable(variable: "PHASE3_INPUT_DRIVER"),
            frame = ++_frame,
            inputEvents,
            direction,
            nativeActors,
            polledRight,
            lastInput = _lastInput,
            focusLosses = _focusLosses,
            observationKind = "process-state-not-rendered",
            ready = coordinator?.Ready ?? false,
            playerId = coordinator?.PlayerId,
            bindingId = coordinator?.BindingId,
            installedRevision = coordinator?.InstalledRevision,
            acceptedIntents = coordinator?.AcceptedIntents,
            lastAcceptedIntent = coordinator?.LastAcceptedIntent,
            lastAcceptedRevision = coordinator?.LastAcceptedRevision,
            events = coordinator?.Events,
            error = coordinator?.Error ?? feedback,
            snapshot = coordinator?.Snapshot,
            profile = services?.Identity.Selected,
            profileError = services?.Identity.FailureReason,
            discoveryRows = services?.Browser.Rows,
            discoveryError = services?.Discovery.FailureReason,
            runPose = RunPose(subject: subject, appearance: appearance),
            runAction = RunAction(authority: authority),
            aim = attackAim.HasValue ? new { attackAim.Value.x, attackAim.Value.y } : null,
            inventoryOpen,
            inventorySlots,
            inventoryDetails,
            phase06 = ReadPhase06(coordinator: coordinator, itemPress: itemPress),
            nearby = nearby.HasValue ? new { nearby.Value.kind, nearby.Value.page } : null,
            hud = hud is null ? null : new { hud.Health, hud.Stamina, hud.Load, hud.Ammo, slots = hud.Food.Length },
            spectator = SpectatorView(spectator: spectator, local: local, coordinator: coordinator),
            campClock = CampClock(clock: clock),
            campCues = cues,
            campWindow = camp,
            campWorldCues = worldCues is null ? null : new { Visible = worldCues, Shown = cueShown ?? [] },
            campArt,
        });
        File.AppendAllText(path: Path.Combine(path1: output, path2: "frames.ndjson"),
                contents: record + Environment.NewLine);
        if (_draw is not null) { _draw.Sample = record; }
    }

    private long _frame;
    private long _focusLosses;
    private object? _lastInput;
    private FoundationDrawObserver? _draw;

    private static object? ReadPhase06(FoundationCoordinator? coordinator,
            FoundationInventoryInteraction.ItemPress? itemPress)
    {
#if DEBUG
        if (!FoundationAutomation.OwnedPhase() || coordinator?.ReadRunRender() is not { } current)
        {
            return null;
        }

        string? branch = itemPress?.Branch switch
        {
            null => null,
            FoundationInventoryInteraction.ItemPressBranch.Pending => "pending",
            FoundationInventoryInteraction.ItemPressBranch.Token => "token",
            FoundationInventoryInteraction.ItemPressBranch.Menu => "menu",
            FoundationInventoryInteraction.ItemPressBranch.Quick => "quick",
            FoundationInventoryInteraction.ItemPressBranch.Split => "split",
            FoundationInventoryInteraction.ItemPressBranch.Drag => "drag",
            FoundationInventoryInteraction.ItemPressBranch.NoExternal => "no-external",
            FoundationInventoryInteraction.ItemPressBranch.NotStash => "not-stash",
            _ => throw new InvalidOperationException(message: "ITEM_PRESS_BRANCH"),
        };
        return new
        {
            coordinator.FixtureName,
            current.Roster.Revision,
            current.World,
            Views = current.Views.ToDictionary(keySelector: entry => entry.Key, elementSelector: entry => new
            {
                entry.Value.Revision,
                entry.Value.Epoch,
                entry.Value.Token,
                entry.Value.Header,
                entry.Value.Rows,
            }, comparer: StringComparer.Ordinal),
            control = coordinator.LocalRunControl?.survivorId,
            epoch = coordinator.LocalRunControl?.generation,
            deathEpoch = coordinator.LocalRunControl?.deathGeneration,
            ItemPress = itemPress is null ? null : new
            {
                itemPress.Sequence,
                itemPress.Item,
                itemPress.External,
                Button = itemPress.Right ? "right" : "left",
                itemPress.CtrlFlag,
                itemPress.CtrlHeld,
                itemPress.ShiftFlag,
                itemPress.ShiftHeld,
                itemPress.DrawnToken,
                itemPress.ExternalToken,
                itemPress.Pending,
                itemPress.ExternalPending,
                itemPress.ExternalKind,
                Branch = branch
            }
        };
#else
        return null;
#endif
    }

    private static object? RunPose(FoundationEquipmentProjection.Subject? subject,
            FoundationEquipmentProjection.Frame? appearance)
    {
        return subject is null || appearance is null ? null : new
        {
            subject.Movement,
            subject.StrikeAt,
            Height = subject.At.y - appearance.Ground,
            appearance.Revision
        };
    }

    private static object? RunAction((long sequence, string kind, string status, bool replayed)? authority)
    {
        return authority.HasValue ? new
        {
            authority.Value.sequence,
            authority.Value.kind,
            authority.Value.status,
            authority.Value.replayed
        } : null;
    }

    private static object? SpectatorView(FoundationSpectator? spectator, string? local,
            FoundationCoordinator? coordinator)
    {
        return spectator is null ? null : new
        {
            spectator.Visible,
            spectator.CanRespawn,
            spectator.Status,
            spectator.Camera,
            spectator.TransferNotice,
            survivor = local,
            generation = coordinator?.LocalRunControl?.generation,
            spectator.DeathEpoch,
            Followed = spectator.Followed is { } selected
                    ? new { selected.Binding, selected.Survivor, selected.Slot } : null,
            spectator.FollowNotice,
            spectator.Smoothing
        };
    }

    private static object? CampClock(FoundationHudState.ClockView? clock)
    {
        return clock is null ? null : new
        {
            clock.Day,
            clock.Night,
            clock.RemainingMilliseconds,
            clock.Warning,
            clock.Text
        };
    }

    private static void RecordLoadedAssemblies()
    {
        string? launch = Environment.GetEnvironmentVariable(variable: "KZ_PHASE4_ATTEST_ID");
        string? nonce = Environment.GetEnvironmentVariable(variable: "PHASE2_NONCE")
                ?? Environment.GetEnvironmentVariable(variable: "PHASE3_NONCE");
        if (!Guid.TryParseExact(input: launch, format: "D", result: out _)
                || !Guid.TryParseExact(input: nonce, format: "D", result: out _))
        {
            return;
        }

        string? baseDirectory = Environment.GetEnvironmentVariable(variable: "PHASE2_OUTPUT")
                ?? FoundationObservationScope.Directory();
        if (baseDirectory is null) { return; }
        var destination = new DirectoryInfo(path: Path.Combine(path1: baseDirectory, path2: "phase4-runtime"));
        string marker = Path.Combine(path1: destination.FullName, path2: "owner");
        if (!destination.Exists || destination.Attributes.HasFlag(flag: FileAttributes.ReparsePoint)
                || !StringComparer.Ordinal.Equals(x: File.ReadAllText(path: marker), y: launch))
        {
            throw new InvalidDataException(message: "PHASE4_RUNTIME_OBSERVATION_OWNER");
        }

        Assembly[] assemblies = [typeof(FoundationDiagnostics).Assembly, typeof(ContentPack).Assembly,
            typeof(IDiscoveryService).Assembly];
        using var stream = new FileStream(path: Path.Combine(path1: destination.FullName,
                path2: "loaded-assemblies.ndjson"), mode: FileMode.CreateNew, access: FileAccess.Write);
        using var writer = new StreamWriter(stream: stream);
        foreach (Assembly assembly in assemblies)
        {
            writer.WriteLine(value: JsonSerializer.Serialize(value: new
            {
                launch,
                pid = Environment.ProcessId,
                executable = Environment.ProcessPath,
                name = assembly.GetName().Name,
                file = assembly.Location,
                loadContext = AssemblyLoadContext.GetLoadContext(assembly: assembly)?.GetType().FullName,
                mvid = assembly.ManifestModule.ModuleVersionId.ToString(format: "D"),
                version = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion,
            }));
        }
    }
}
