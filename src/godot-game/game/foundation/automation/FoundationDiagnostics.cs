using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;
using KingdomZombies.Core;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Menu;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Foundation.Sound.Players;
using KingdomZombies.Multiplayer.Abstractions;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Automation;

/// <summary>Writes read-only state observations without submitting input or mutating authority.</summary>
internal sealed class FoundationDiagnostics
{
    /// <summary>Gets or sets what the campaign views show in this frame.</summary>
    internal CampaignObservation? Campaign { get; set; }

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
            nonce = Environment.GetEnvironmentVariable(variable: "KZ_LAN_NONCE"),
            role = Environment.GetEnvironmentVariable(variable: "KZ_LAN_ROLE"),
            frame = _frame
        });
        File.WriteAllText(path: file + ".tmp", contents: record);
        File.Move(sourceFileName: file + ".tmp", destFileName: file);
    }

    internal void Observe(FoundationCoordinator? coordinator, long inputEvents, int direction,
            int nativeActors, bool polledRight, string? feedback = null, long nowMilliseconds = 0,
            FoundationServices? services = null, EquipmentProjectionFrame? appearance = null,
            (decimal x, decimal y)? attackAim = null, bool inventoryOpen = false, int inventorySlots = 0,
            (string kind, int page)? nearby = null, bool inventoryDetails = false, FoundationHudState? hud = null,
            FoundationSpectator? spectator = null, InventoryModelItemPress? itemPress = null,
            HudStateClockView? clock = null, IReadOnlyList<string>? cues = null,
            CampWindowObservation? camp = null, IReadOnlyList<string>? worldCues = null,
            IReadOnlyList<string>? cueShown = null, IReadOnlyList<string>? campArt = null,
            Func<RunMenuObservation>? runMenu = null, Func<SoundObservation>? sounds = null)
    {
        string? output = FoundationObservationScope.Directory();
        string? nonce = Environment.GetEnvironmentVariable(variable: "KZ_LAN_NONCE");
        if (output is null || nonce is null) { return; }

        string? local = LocalSurvivor(coordinator: coordinator);
        Func<bool, string> compose = complete => JsonSerializer.Serialize(value: new
        {
            nonce,
            pid = Environment.ProcessId,
            provenance = "read-only-state-observation",
            nowMilliseconds,
            runtimeVersion = Environment.Version.ToString(),
            inputDriver = Environment.GetEnvironmentVariable(variable: "KZ_LAN_INPUT_DRIVER"),
            frame = _frame,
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
            runPose = RunPose(local: local, appearance: appearance),
            runAction = RunAction(receipt: coordinator?.RunActionFeedback),
            runActions = coordinator?.Requests.RecentReceipts.Select(selector: receipt => RunAction(receipt: receipt)),
            aim = AimView(attackAim: attackAim),
            inventoryOpen,
            inventorySlots,
            inventoryDetails,
            survivors = ReadSurvivors(coordinator: coordinator, itemPress: itemPress, complete: complete),
            nearby = NearbyView(nearby: nearby),
            hud = HudView(hud: hud),
            spectator = SpectatorView(spectator: spectator, local: local, coordinator: coordinator),
            campClock = CampClock(clock: clock),
            campCues = cues,
            campWindow = camp,
            campWorldCues = WorldCueView(worldCues: worldCues, cueShown: cueShown),
            campArt,
            runMenu = runMenu?.Invoke(),
            sounds = sounds?.Invoke(),
            campaign = Campaign?.With(wire: WireReport.Of(coordinator: coordinator, nowMilliseconds: nowMilliseconds)),
            campaignContinue = Continued(),
        });
        WriteRecord(output: output, coordinator: coordinator, nowMilliseconds: nowMilliseconds, compose: compose);
    }

    private long _frame;
    private long _focusLosses;
    private object? _lastInput;
    private readonly FrameLogRule _rule = new();
    private FoundationDrawObserver? _draw;
#if DEBUG
    private CampaignAuditFile? _audit;

    /// <summary>Writes the hidden facts of the run for the driver, only where the run lives.</summary>
    private void WriteAudit(string output, FoundationCoordinator? coordinator, long nowMilliseconds)
    {
        _audit ??= new CampaignAuditFile(directory: output);
        if (_audit.Due(nowMilliseconds: nowMilliseconds) && FoundationAutomation.FixtureOwned())
        {
            _audit.Write(audit: coordinator?.ReadCampaignAudit(), ownsRun: coordinator?.Session is not null);
        }
    }
#endif

    /// <summary>
    /// Adds the record of this frame to the file, complete or short. The draw observer looks for bodies by the rows of
    /// the world, so while it draws it always gets a complete one.
    /// </summary>
    private void WriteRecord(string output, FoundationCoordinator? coordinator, long nowMilliseconds,
            Func<bool, string> compose)
    {
        _frame++;
        var brief = FrameBrief.Of(world: coordinator?.ReadRunRender()?.World,
                local: LocalSurvivor(coordinator: coordinator));
        bool complete = _rule.Complete(session: coordinator?.Snapshot?.SessionId, nowMilliseconds: nowMilliseconds,
                bodies: brief is null ? 0 : brief.People + brief.Zombies + brief.Bodies,
                captureWaits: _draw?.CaptureWaits == true);
        string record = compose(arg: complete);
        File.AppendAllText(path: Path.Combine(path1: output, path2: "frames.ndjson"),
                contents: record + Environment.NewLine);
        if (_draw is { Attached: true })
        {
            _draw.Sample = complete ? record : compose(arg: true);
        }
#if DEBUG
        WriteAudit(output: output, coordinator: coordinator, nowMilliseconds: nowMilliseconds);
#endif
    }

    /// <summary>Gets the last answer to a driver that closes the victory card. A release build has none.</summary>
    private static object? Continued()
    {
#if DEBUG
        return FoundationAutomation.CampaignContinue;
#else
        return null;
#endif
    }

    private static object? ReadSurvivors(FoundationCoordinator? coordinator,
            InventoryModelItemPress? itemPress, bool complete)
    {
#if DEBUG
        if (!FoundationAutomation.FixtureOwned() || coordinator?.ReadRunRender() is not { } current)
        {
            return null;
        }

        string? branch = itemPress?.Branch switch
        {
            null => null,
            InventoryModelItemPressBranch.Pending => "pending",
            InventoryModelItemPressBranch.Token => "token",
            InventoryModelItemPressBranch.Menu => "menu",
            InventoryModelItemPressBranch.Quick => "quick",
            InventoryModelItemPressBranch.Split => "split",
            InventoryModelItemPressBranch.Drag => "drag",
            InventoryModelItemPressBranch.NoExternal => "no-external",
            InventoryModelItemPressBranch.NotStash => "not-stash",
            _ => throw new InvalidOperationException(message: "ITEM_PRESS_BRANCH"),
        };
        return new
        {
            coordinator.FixtureName,
            current.Roster.Revision,
            World = complete ? current.World : null,
            Brief = FrameBrief.Of(world: current.World, local: LocalSurvivor(coordinator: coordinator)),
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

    private static string? LocalSurvivor(FoundationCoordinator? coordinator)
    {
        return coordinator?.LocalRunControl?.survivorId;
    }

    private static object? RunPose(string? local, EquipmentProjectionFrame? appearance)
    {
        EquipmentProjectionSubject? subject = appearance?.Actors.FirstOrDefault(predicate: actor =>
                StringComparer.Ordinal.Equals(x: actor.Id, y: local));
        return subject is null || appearance is null ? null : new
        {
            subject.Movement,
            subject.StrikeAt,
            Height = subject.At.y - appearance.Ground,
            appearance.Revision
        };
    }

    private static object? RunAction((long sequence, string kind, string status, bool replayed)? receipt)
    {
        return receipt.HasValue ? new
        {
            receipt.Value.sequence,
            receipt.Value.kind,
            receipt.Value.status,
            receipt.Value.replayed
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

    private static object? CampClock(HudStateClockView? clock)
    {
        return clock is null ? null : new
        {
            clock.Day,
            clock.Night,
            clock.Stage,
            clock.Warning,
            clock.Text
        };
    }

    private static object? AimView((decimal x, decimal y)? attackAim)
    {
        return attackAim.HasValue ? new { attackAim.Value.x, attackAim.Value.y } : null;
    }

    private static object? NearbyView((string kind, int page)? nearby)
    {
        return nearby.HasValue ? new { nearby.Value.kind, nearby.Value.page } : null;
    }

    private static object? HudView(FoundationHudState? hud)
    {
        return hud is null ? null : new { hud.Health, hud.Stamina, hud.Load, hud.Ammo, slots = hud.Food.Length };
    }

    private static object? WorldCueView(IReadOnlyList<string>? worldCues, IReadOnlyList<string>? cueShown)
    {
        return worldCues is null ? null : new { Visible = worldCues, Shown = cueShown ?? [] };
    }

    private static void RecordLoadedAssemblies()
    {
        string? launch = Environment.GetEnvironmentVariable(variable: "KZ_ATTEST_ID");
        string? nonce = Environment.GetEnvironmentVariable(variable: "KZ_SOLO_NONCE")
                ?? Environment.GetEnvironmentVariable(variable: "KZ_LAN_NONCE");
        if (!Guid.TryParseExact(input: launch, format: "D", result: out _)
                || !Guid.TryParseExact(input: nonce, format: "D", result: out _))
        {
            return;
        }

        string? baseDirectory = Environment.GetEnvironmentVariable(variable: "KZ_SOLO_OUTPUT")
                ?? FoundationObservationScope.Directory();
        if (baseDirectory is null) { return; }
        var destination = new DirectoryInfo(path: Path.Combine(path1: baseDirectory, path2: "assembly-observation"));
        string marker = Path.Combine(path1: destination.FullName, path2: "owner");
        if (!destination.Exists || destination.Attributes.HasFlag(flag: FileAttributes.ReparsePoint)
                || !StringComparer.Ordinal.Equals(x: File.ReadAllText(path: marker), y: launch))
        {
            throw new InvalidDataException(message: "RUNTIME_OBSERVATION_OWNER");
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
