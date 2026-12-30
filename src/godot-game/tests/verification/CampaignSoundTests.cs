using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Automation;
using KingdomZombies.Foundation.Camp.Audio;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Foundation.Sound.Library;
using Shouldly;
using Xunit;
using CampAudio = KingdomZombies.Foundation.Camp.Audio.FoundationCampAudio;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves the sounds of the campaign and the silence of everything that must not be announced, and what the frame
/// record, the audit file and the log rule give to the scenario drivers.
/// </summary>
[Trait("Tier", "1")]
public sealed class CampaignSoundTests
{
    /// <summary>Each cue has its route under its own category with one packed sample whose PCM is the right one.
    /// </summary>
    [Fact]
    public void Routes_PackagedCatalog_ResolveEveryCampaignCue()
    {
        CampAudioCatalog catalog = Catalog();
        ImmutableArray<CampAudioPack> packs = [.. CampAudio.PackPaths.Select(selector: path =>
                CampAudio.ParsePack(pack: Packaged(path: path)))];
        CampaignSounds.Cues.Select(selector: cue => (cue.Key, cue.Category, cue.RouteId)).ShouldBe(expected:
        [
            ("portal-destroyed", "AU-22", "portal.destroy.permanent-destruction"),
            ("victory", "AU-23", "outcome.victory"), ("defeat", "AU-23", "outcome.defeat"),
        ]);
        foreach (CampAudioCue cue in CampaignSounds.Cues)
        {
            CampAudioRoute route = catalog.Routes[cue.RouteId];
            (route.Category, route.CooldownMilliseconds, route.MaximumUnits).ShouldBe(
                    expected: (cue.Category, 100L, 40), customMessage: cue.Key);
            string variant = route.Variants.ShouldHaveSingleItem();
            CampAudioSample sample = packs.SelectMany(selector: pack => pack.Samples).Where(predicate: item =>
                    StringComparer.Ordinal.Equals(x: item.Id, y: variant)).ShouldHaveSingleItem();
            using FileStream bank = File.OpenRead(path: InGame(path: sample.BankPath));
            byte[] pcm = new byte[sample.Length];
            _ = bank.Seek(offset: sample.Offset, origin: SeekOrigin.Begin);
            bank.ReadExactly(buffer: pcm);
            CampAudio.VerifyPcm(pcm: pcm, sample: sample);
        }
    }

    /// <summary>
    /// A portal that falls 40 u from the own survivor is heard once. It stays silent one subunit further, without a
    /// living survivor, when the news is 2 s old, and also when somebody comes near afterwards.
    /// </summary>
    [Fact]
    public void Destruction_Near_PlaysOnce()
    {
        CampaignSounds near = Primed();
        CampAudioPlay play = Take(sounds: near, elapsed: 10_100, at: 60_000, destroyed: 10_050).ShouldHaveSingleItem();
        (play.EventId, play.Kind, play.At, play.CueKey, play.RouteId, play.SampleId, play.Priority).ShouldBe(expected:
                (10_050L, "Campaign", 10_050L, "portal-destroyed", "portal.destroy.permanent-destruction",
                        "interface.r4364.full", 100));
        foreach (long later in new long[] { 10_100, 10_200, 20_100 })
        {
            Take(sounds: near, elapsed: later, at: 60_000, destroyed: 10_050).ShouldBeEmpty();
        }

        CampaignSounds far = Primed();
        Take(sounds: far, elapsed: 10_100, at: 59_999, destroyed: 10_050).ShouldBeEmpty();
        Take(sounds: far, elapsed: 10_200, at: 60_000, destroyed: 10_050).ShouldBeEmpty();
        Take(sounds: Primed(), elapsed: 10_100, at: 60_000, destroyed: 10_050, local: null).ShouldBeEmpty();
        Take(sounds: Primed(), elapsed: 12_049, at: 60_000, destroyed: 10_050).ShouldHaveSingleItem();
        Take(sounds: Primed(), elapsed: 12_050, at: 60_000, destroyed: 10_050).ShouldBeEmpty();
    }

    /// <summary>Two portals that fall within the cooldown of 100 ms are one sound.</summary>
    [Theory]
    [InlineData(99, 1)]
    [InlineData(100, 2)]
    public void Destruction_OfTwoPortals_KeepsTheCooldown(int apart, int plays)
    {
        CampaignSounds sounds = Primed();
        JsonElement world = World(elapsed: 10_500, at: 60_000, outcome: null, portals:
                [(100_000, 10_000), (100_000, 10_000 + apart)]);
        sounds.Take(world: world, sessionId: "run", local: Me).Length.ShouldBe(expected: plays);
    }

    /// <summary>
    /// What happened before the first world of a session is history, also when it is only 500 ms old. Another session
    /// starts again, and so does the player of sounds after a reset.
    /// </summary>
    [Fact]
    public void FirstWorld_PlaysNothing()
    {
        var sounds = new CampaignSounds(routes: Catalog().Routes);
        foreach (long elapsed in new long[] { 10_500, 10_600, 12_000 })
        {
            sounds.Take(world: World(elapsed: elapsed, at: 60_000, outcome: Ends(victory: 10_000),
                    portals: (100_000, 10_000)), sessionId: "run", local: Me).ShouldBeEmpty();
        }

        Take(sounds: sounds, elapsed: 12_100, at: 60_000, destroyed: 12_050).ShouldHaveSingleItem();
        sounds.Take(world: World(elapsed: 12_100, at: 60_000, outcome: null, portals: (100_000, 12_050)),
                sessionId: "other", local: Me).ShouldBeEmpty();
        sounds.Reset();
        Take(sounds: sounds, elapsed: 12_200, at: 60_000, destroyed: 12_150).ShouldBeEmpty();
    }

    /// <summary>
    /// The victory and the defeat are heard once each, everywhere and also by a spectator, also when the defeat comes
    /// five minutes after the victory. A closed card, a repeated world and a guest that joins play nothing.
    /// </summary>
    [Theory]
    [InlineData(Me)]
    [InlineData(null)]
    public void Outcome_EachEnd_PlaysOnce(string? local)
    {
        CampaignSounds sounds = Primed();
        Hear(sounds: sounds, elapsed: 10_100, outcome: Ends(victory: 10_050), local: local).ShouldBe(
                expected: ["10050:Campaign:outcome.victory"]);
        Hear(sounds: sounds, elapsed: 10_100, outcome: Ends(victory: 10_050), local: local).ShouldBeEmpty();
        Hear(sounds: sounds, elapsed: 10_300, outcome: Ends(victory: 10_050, dismissed: true), local: local)
                .ShouldBeEmpty();
        var joined = new CampaignSounds(routes: Catalog().Routes);
        Hear(sounds: joined, elapsed: 10_400, outcome: Ends(victory: 10_050), local: local).ShouldBeEmpty();
        foreach (CampaignSounds hearer in new[] { sounds, joined })
        {
            Hear(sounds: hearer, elapsed: 310_100, outcome: Ends(victory: 10_050, defeat: 310_050, dismissed: true),
                    local: local).ShouldBe(expected: ["310050:Campaign:outcome.defeat"]);
            Hear(sounds: hearer, elapsed: 310_200, outcome: Ends(victory: 10_050, defeat: 310_050, dismissed: true),
                    local: local).ShouldBeEmpty();
        }

        Hear(sounds: Primed(), elapsed: 12_050, outcome: Ends(victory: 10_050), local: local).ShouldBeEmpty();
        Hear(sounds: Primed(), elapsed: 12_050, outcome: Ends(defeat: 10_050), local: local).ShouldBeEmpty();
    }

    /// <summary>
    /// A sound belongs to its picture: a victory whose card was closed before anybody saw it is silent, and of a
    /// victory and a defeat in one moment only the defeat shows and is heard.
    /// </summary>
    [Fact]
    public void Victory_WithoutItsCard_IsSilent()
    {
        Hear(sounds: Primed(), elapsed: 10_100, outcome: Ends(victory: 10_050, dismissed: true)).ShouldBeEmpty();
        Hear(sounds: Primed(), elapsed: 10_100, outcome: Ends(victory: 10_050, defeat: 10_050)).ShouldBe(
                expected: ["10050:Campaign:outcome.defeat"]);
    }

    /// <summary>
    /// A real zombie at a wooden wall, at a metal wall and at the main building strikes four times in four seconds, and
    /// each strike is one sound of the right material when it lands. Nobody who could fight is in the camp of the main
    /// building. The last blow lands 0.45 s after its start, so the 20 more steps of 50 ms are twice what it needs.
    /// </summary>
    [Theory]
    [InlineData(1, "hit.wall.wood")]
    [InlineData(3, "hit.wall.metal")]
    [InlineData(0, "hit.wall.wood")]
    public void Blow_OfARealZombie_IsHeardOnTheWall(int tier, string cue)
    {
        FoundationSession session = tier > 0 ? Siege(place: -60_000) : CampSafetyTests.Small(count: 1);
        if (tier == 0)
        {
            CampOrderTests.Seed(session: session, edit: root => CampSafetyTests.Move(root: root, id: Me,
                    x: CampOrderTests.Relative(session: session, x: -30_000)));
        }

        if (tier > 1)
        {
            decimal health = session.Definitions.Camp.Structures.Tier(kind: StructureKind.Wall, tier: tier)
                    .MaximumHealth;
            CampOrderTests.Seed(session: session, edit: root =>
            {
                JsonObject wall = Row(rows: CampSeamTests.Rows(root: root, section: "Sites", name: "Structures"));
                wall["CompletedTier"] = tier;
                wall["LastCompletedTier"] = tier;
                JsonObject body = Row(rows: root["World"].ShouldNotBeNull()["Defenses"].ShouldNotBeNull().AsArray());
                body["Health"] = health;
                body["Maximum"] = health;
            });
        }

        int at = tier > 0 ? 28_100 : 1_350;
        string id = ZombieArchetypeTests.Zombie(session: session, archetype: "shambler",
                x: CampOrderTests.Relative(session: session, x: at));
        HostileRowsTests.Explore(session: session);
        var ears = new CampaignEars(local: Me);
        ears.Hear(session: session, middle: at);
        for (int step = 0; step < 80 || SurvivorsMeleeTests.Survivor(session: session, id: id).LandsAt.HasValue;
                step++)
        {
            step.ShouldBeLessThan(expected: 100, customMessage: "the blow of " + id + " never lands");
            session.Step(elapsedMilliseconds: 50);
            ears.Hear(session: session, middle: at);
        }

        SurvivorsMeleeTests.Survivor(session: session, id: id).Strikes.ShouldBe(expected: 4);
        ears.Characters.Select(selector: heard => heard.Play.Cue).Where(predicate: heard => heard.StartsWith(
                value: "hit.", comparisonType: StringComparison.Ordinal)).ShouldBe(expected: [cue, cue, cue, cue]);
    }

    /// <summary>
    /// The answer of a portal comes without a warning. 65 u from it nothing is heard, shown or announced over 12 s: not
    /// the hit, not the defenders, not the destruction and not the retaliation of both nearest portals. 30 u from it
    /// the destruction is heard once, and the zombies that come out are heard by their steps and moans, as every zombie
    /// is; they make no sound of their own kind. At 65 u only another survivor who walks is heard. The music follows
    /// only zombies that are near.
    /// </summary>
    [Theory]
    [InlineData(35_000)]
    [InlineData(70_000)]
    public void Defenders_RetaliationAndDestruction_AreSilent(long place)
    {
        FoundationSession session = Siege(place: place);
        var ears = new CampaignEars(local: Me);
        ears.Hear(session: session);
        for (int step = 1; step <= 120; step++)
        {
            if (step is 10 or 60)
            {
                Hit(session: session, damage: step == 10 ? 1 : 10_000, sequence: step);
                ears.Hear(session: session);
            }

            session.Step(elapsedMilliseconds: 100);
            ears.Hear(session: session);
            bool near = ears.Zombies.Any(predicate: zombie => Math.Abs(value: zombie.At.x - ears.Middle) < 16_000
                    || Math.Abs(value: zombie.At.x) < 29_000);
            (ears.Danger && !near).ShouldBeFalse(customMessage: "danger music without a near zombie");
        }

        JsonElement audit = session.ReadCampaignAudit().ShouldNotBeNull();
        audit.GetProperty(propertyName: "Zombies").EnumerateArray().Select(selector: row =>
                CampOrderTests.Text(row: row, name: "SourceId")).Distinct(comparer: StringComparer.Ordinal)
                .Order(comparer: StringComparer.Ordinal).ShouldBe(
                        expected: ["left.portal.1", "right.portal.1", "right.portal.2"]);
        CampClockTests.Events(session: session).ShouldBeEmpty();
        ears.Cues.ShouldBeEmpty();
        ears.Played.ShouldBe(expected: place == 35_000 ? [] : ["6900:portal.destroy.permanent-destruction"]);
        ears.Characters.Where(predicate: heard => heard.Play.Source is not Me).Select(selector: heard =>
                heard.Play.Cue).Distinct(comparer: StringComparer.Ordinal).Order(comparer: StringComparer.Ordinal)
                .ShouldBe(expected: place == 35_000 ? ["step.ground.walk"] : ["zombie.moan", "zombie.step"]);
        ears.Characters.ShouldAllBe(elementPredicate: heard => Math.Abs(value: heard.Play.At.x - place) < 48_000);
    }

    /// <summary>The same ears hear a nightfall, so their silence means something.</summary>
    [Fact]
    public void Nightfall_InTheSameLoop_IsHeard()
    {
        FoundationSession session = Siege(place: 40_000);
        ZombieRetreatTests.SetClock(session: session, at: 599_000);
        var ears = new CampaignEars(local: Me);
        for (int step = 0; step < 20; step++)
        {
            ears.Hear(session: session);
            session.Step(elapsedMilliseconds: 100);
        }

        ears.Played.ShouldBe(expected: ["600000:warning.day-night-retaliation-assault.night"]);
    }

    /// <summary>
    /// No cue names a route of a portal that works, of a retaliation, an assault or a recall, and none a sound that the
    /// generated sounds play already.
    /// </summary>
    [Fact]
    public void ForbiddenRoutes_AreNeverBound()
    {
        var cues = CampAudio.Cues.Concat(second: CampaignSounds.Cues).ToList();
        cues.Select(selector: cue => cue.Key).ShouldBeUnique(comparer: StringComparer.Ordinal);
        cues.Select(selector: cue => cue.RouteId).ShouldBeUnique(comparer: StringComparer.Ordinal);
        cues.ShouldAllBe(elementPredicate: cue => cue.Category != "AU-08" && cue.Category != "AU-09"
                && cue.Category != "AU-29");
        string catalog = System.Text.Encoding.UTF8.GetString(bytes: Packaged(path: CampAudio.CatalogPath));
        foreach (string route in new[]
        {
            "portal.active-spawn.active-loop", "portal.active-spawn.open", "portal.active-spawn.spawn",
            "warning.day-night-retaliation-assault.retaliation", "warning.day-night-retaliation-assault.assault",
            "warning.day-night-retaliation-assault.recall", "spit.release-impact.windup",
        })
        {
            catalog.ShouldContain(expected: "\"" + route + "\"");
            cues.ShouldNotContain(elementPredicate: cue => cue.RouteId == route, customMessage: route);
        }

        foreach (string word in new[] { "portal", "wave", "warning", "retaliation", "assault", "recall" })
        {
            SoundCues.All.ShouldNotContain(elementPredicate: cue => cue.Contains(value: word,
                    comparisonType: StringComparison.OrdinalIgnoreCase), customMessage: word);
        }
    }

    /// <summary>
    /// The audit file gets one row per change of the run. The time alone is no change, zombies that only walk give at
    /// most one row per second, and a run that is younger than the last row gives a row.
    /// </summary>
    [Fact]
    public void Audit_Changes_GiveOneRowEach()
    {
        InFolder(use: folder =>
        {
            var file = new CampaignAuditFile(directory: folder);
            string[] waves = ["wave.1"];
            foreach ((long elapsed, string[] known, int x, int health, int rows) in new[]
            {
                (5_000L, Array.Empty<string>(), 100, 40, 1), (5_000, [], 100, 40, 1), (5_100, waves, 100, 40, 2),
                (9_000, waves, 100, 40, 2), (6_099, waves, 90, 40, 2), (6_100, waves, 90, 40, 3),
                (6_200, waves, 90, 30, 4), (6_300, waves, 80, 30, 4), (6_199, waves, 90, 30, 5),
            })
            {
                file.Write(audit: AuditOf(elapsed: elapsed, waves: known, x: x, health: health), ownsRun: true);
                Rows(folder: folder).Length.ShouldBe(expected: rows,
                        customMessage: FormattableString.Invariant(formattable: $"{elapsed} {x} {health}"));
            }

            Rows(folder: folder)[^1].GetProperty(propertyName: "Elapsed").GetInt64().ShouldBe(expected: 6_199);
        });
    }

    /// <summary>
    /// A guest never has the file. The owner of a real run gets one line per row, and every line parses.
    /// </summary>
    [Fact]
    public void Audit_Guest_NeverCreatesTheFile()
    {
        InFolder(use: folder =>
        {
            var file = new CampaignAuditFile(directory: folder);
            for (int step = 0; step < 10; step++)
            {
                file.Write(audit: AuditOf(elapsed: step, waves: [], x: 0, health: step), ownsRun: false);
            }

            file.Write(audit: null, ownsRun: true);
            Directory.EnumerateFileSystemEntries(path: folder).ShouldBeEmpty();
            FoundationSession session = Siege(place: 40_000);
            Hit(session: session, damage: 1, sequence: 1);
            for (int step = 0; step < 50; step++)
            {
                file.Write(audit: session.ReadCampaignAudit(), ownsRun: true);
                session.Step(elapsedMilliseconds: 100);
            }

            Path.GetFileName(path: Directory.GetFiles(path: folder).ShouldHaveSingleItem()).ShouldBe(
                    expected: "campaign-audit.ndjson");
            JsonElement[] rows = Rows(folder: folder);
            rows.Length.ShouldBeInRange(from: 3, to: 20);
            rows[^1].GetProperty(propertyName: "Zombies").GetArrayLength().ShouldBeGreaterThan(expected: 0);
        });
    }

    /// <summary>The audit is read every 100 ms, and at once when the time went back.</summary>
    [Fact]
    public void Audit_Due_IsEvery100Milliseconds()
    {
        var file = new CampaignAuditFile(directory: "");
        long[] times = [0, 99, 100, 199, 50, 149, 150, 1_000];
        times.Where(predicate: at => file.Due(nowMilliseconds: at)).ShouldBe(expected: [0, 100, 50, 150, 1_000]);
    }

    /// <summary>
    /// Up to 64 living and dead people and zombies every record of a real world has the complete world, also when no
    /// time passes.
    /// </summary>
    [Fact]
    public void Log_FewBodies_StaysComplete()
    {
        var rule = new FrameLogRule();
        FoundationSession session = HostileRowsTests.Crowd(zombies: 36, corpses: 20, survivors: 8);
        var brief = FrameBrief.Of(world: CampClockTests.World(session: session), local: Me);
        int bodies = brief.ShouldNotBeNull().People + brief.Zombies + brief.Bodies;
        bodies.ShouldBe(expected: 64);
        for (int now = 0; now < 200; now += 16)
        {
            rule.Complete(session: "run", nowMilliseconds: now, bodies: bodies, captureWaits: false).ShouldBeTrue();
            rule.Complete(session: "run", nowMilliseconds: now, bodies: 0, captureWaits: false).ShouldBeTrue();
        }
    }

    /// <summary>
    /// From 65 on a record is complete every 100 ms, and also the first one, the first of another session, one after a
    /// time that went back, and one that a picture waits for. The next 100 ms count from there.
    /// </summary>
    [Fact]
    public void Log_ManyBodies_IsCompleteEvery100Milliseconds()
    {
        var rule = new FrameLogRule();
        foreach ((string? run, long now, int bodies, bool waits, bool complete) in new[]
        {
            ("run", 0L, 65, false, true), ("run", 99, 65, false, false), ("run", 100, 65, false, true),
            ("run", 199, 65, false, false), ("run", 150, 65, true, true), ("run", 249, 65, false, false),
            ("run", 250, 65, false, true), ("next", 260, 65, false, true), ("next", 300, 65, false, false),
            ("next", 100, 65, false, true), ("next", 199, 500, false, false), ("next", 199, 64, false, true),
            ("next", 298, 65, false, false), (null, 298, 65, false, true),
        })
        {
            rule.Complete(session: run, nowMilliseconds: now, bodies: bodies, captureWaits: waits).ShouldBe(
                    expected: complete, customMessage: FormattableString.Invariant(
                            formattable: $"{run} {now} {bodies}"));
        }
    }

    /// <summary>The brief facts of a real world, as the frame record writes them.</summary>
    [Fact]
    public void Log_Brief_KeepsTheJudgedFacts()
    {
        FoundationSession session = HostileRowsTests.Crowd(zombies: 130, corpses: 40, survivors: 8);
        JsonObject world = JsonNode.Parse(json: CampClockTests.World(session: session).GetRawText())
                .ShouldNotBeNull().AsObject();
        world["Hostiles"].ShouldNotBeNull().AsArray().Count.ShouldBe(expected: 2);
        world["Spits"] = new JsonArray(items: [new JsonObject(), new JsonObject()]);
        world["Impacts"] = new JsonArray(items: [new JsonObject()]);
        world["Corpses"] = new JsonArray(items: [new JsonObject(), new JsonObject(), new JsonObject()]);
        world["Clock"].ShouldNotBeNull()["Night"] = true;
        world["Clock"].ShouldNotBeNull()["Day"] = 3;
        world["Elapsed"] = 1_234;
        JsonElement known = JsonSerializer.SerializeToElement(value: world);
        JsonElement me = known.GetProperty(propertyName: "Actors").EnumerateArray().Single(predicate: row =>
                CampOrderTests.Text(row: row, name: "Id") is Me);
        string place = me.GetProperty(propertyName: "X").GetRawText();
        const string Counts = "\"People\":11,\"Zombies\":130,\"Bodies\":40,\"Spits\":2,\"Impacts\":1}";
        JsonSerializer.Serialize(value: FrameBrief.Of(world: known, local: Me)).ShouldBe(
                expected: "{\"Elapsed\":1234,\"Day\":3,\"Night\":true,\"Survivor\":{\"Id\":\"" + Me
                        + "\",\"X\":" + place + "}," + Counts);
        foreach (string? local in new[] { null, "survivor-99" })
        {
            JsonSerializer.Serialize(value: FrameBrief.Of(world: known, local: local)).ShouldBe(
                    expected: "{\"Elapsed\":1234,\"Day\":3,\"Night\":true,\"Survivor\":null," + Counts);
        }

        FrameBrief.Of(world: null, local: Me).ShouldBeNull();
    }

    /// <summary>
    /// The frame record says how many parts the last world message has and how old it is: none before a run, no age on
    /// the host, and on a guest the time since it was installed.
    /// </summary>
    [Fact]
    public void Log_Wire_ReportsTheLastMessage()
    {
        WireReport.Of(coordinator: null, nowMilliseconds: 500).ShouldBe(expected: new WireReport());
        var room = new SurvivorsPublicationTests.Room { Time = 5_000 };
        FoundationCoordinator guest = room.Join(sender: 2);
        for (int pulse = 0; pulse < 4; pulse++)
        {
            room.Time += 500;
            guest.Update(elapsedMilliseconds: 500);
            room.Exchange(sender: 2, guest: guest, elapsed: 500);
        }

        int parts = room.Host.Publisher.SharedParts;
        parts.ShouldBeGreaterThan(expected: 0);
        WireReport.Of(coordinator: room.Host, nowMilliseconds: room.Time + 900).ShouldBe(expected: new WireReport
        {
            Parts = parts,
        });
        var seen = WireReport.Of(coordinator: guest, nowMilliseconds: guest.Replica.InstalledAt + 70);
        (seen.Parts, seen.AgeMilliseconds).ShouldBe(expected: (parts, 70));
        CampaignObservation report = new CampaignObservation().With(wire: seen);
        JsonSerializer.Serialize(value: report).ShouldContain(expected: FormattableString.Invariant(
                formattable: $"\"Wire\":{{\"Parts\":{parts},\"AgeMilliseconds\":70}}"));
    }

    private const string Me = "survivor-01";

    private static JsonElement AuditOf(long elapsed, string[] waves, int x, int health)
    {
        return JsonSerializer.SerializeToElement(value: new
        {
            Elapsed = elapsed,
            Secret = "7",
            Waves = waves,
            Zombies = new[] { new { Id = "zombie-000001", X = x, Health = health } },
        });
    }

    private static JsonElement[] Rows(string folder)
    {
        return [.. File.ReadAllLines(path: Path.Combine(path1: folder, path2: CampaignAuditFile.Name)).Select(
                selector: line => JsonSerializer.Deserialize<JsonElement>(json: line))];
    }

    /// <summary>Uses a folder of its own and deletes it.</summary>
    private static void InFolder(Action<string> use)
    {
        string folder = Directory.CreateTempSubdirectory(prefix: "kz-audit-").FullName;
        try
        {
            use(obj: folder);
        }
        finally
        {
            Directory.Delete(path: folder, recursive: true);
        }
    }

    /// <summary>
    /// Starts a defended camp by day whose map is explored, so every portal and every zombie is public. The own
    /// survivor stands at the place and the first second is over.
    /// </summary>
    private static FoundationSession Siege(long place)
    {
        var session = FoundationSession.CreateFromResources(sessionId: "scenario", playerId: "host",
                actorId: "actor", secret: "scenario", read: SurvivorsLoadTests.Resource, fixture: "camp-siege");
        session.Step(elapsedMilliseconds: 1_000);
        CampOrderTests.Seed(session: session, edit: root => CampSafetyTests.Move(root: root, id: Me,
                x: CampOrderTests.Relative(session: session, x: place)));
        HostileRowsTests.Explore(session: session);
        return session;
    }

    private static JsonObject Row(JsonArray rows)
    {
        return rows.Select(selector: row => row.ShouldNotBeNull().AsObject()).Single(predicate: row =>
                row["Id"].ShouldNotBeNull().GetValue<string>() is "right.wall.1");
    }

    /// <summary>Damages the first right portal as a driver does it.</summary>
    private static void Hit(FoundationSession session, int damage, long sequence)
    {
        session.DispatchRunAction(identity: (session.Snapshot.SessionId, "local", "host"), key: (Me, 1, sequence),
                kind: "fixture-portal-attack", request: JsonSerializer.SerializeToElement(value: new
                {
                    Target = "right.portal.1",
                    Damage = damage,
                })).status.ShouldBe(expected: "Accepted");
    }

    /// <summary>Gives the sounds of a session whose first world, without an event, has been heard.</summary>
    private static CampaignSounds Primed()
    {
        var sounds = new CampaignSounds(routes: Catalog().Routes);
        sounds.Take(world: World(elapsed: 10_000, at: 60_000, outcome: null, portals: (100_000, null)),
                sessionId: "run", local: Me).ShouldBeEmpty();
        return sounds;
    }

    /// <summary>Hears a world with one portal at 100 u.</summary>
    private static ImmutableArray<CampAudioPlay> Take(CampaignSounds sounds, long elapsed, double at, long destroyed,
            string? local = Me)
    {
        return sounds.Take(world: World(elapsed: elapsed, at: at, outcome: null, portals: (100_000, destroyed)),
                sessionId: "run", local: local);
    }

    /// <summary>Hears a world with an end of the run, and gives the plays as the frame record writes them.</summary>
    private static string[] Hear(CampaignSounds sounds, long elapsed, object? outcome, string? local = Me)
    {
        return [.. sounds.Take(world: World(elapsed: elapsed, at: 60_000, outcome: outcome), sessionId: "run",
                local: local).Select(selector: play => FormattableString.Invariant(
                        formattable: $"{play.EventId}:{play.Kind}:{play.RouteId}"))];
    }

    private static JsonElement World(long elapsed, double at, object? outcome,
            params (double x, long? destroyed)[] portals)
    {
        return JsonSerializer.SerializeToElement(value: new
        {
            Elapsed = elapsed,
            Actors = new[] { new { Id = "survivor-02", X = 100_000.0 }, new { Id = Me, X = at } },
            Portals = portals.Select(selector: (portal, index) => new
            {
                Id = FormattableString.Invariant(formattable: $"right.portal.{index + 1}"),
                X = portal.x,
                DestroyedAt = portal.destroyed,
            }),
            Outcome = outcome,
        });
    }

    private static object Ends(long? victory = null, long? defeat = null, bool dismissed = false)
    {
        return new { VictoryAt = victory, Dismissed = dismissed, DefeatAt = defeat };
    }

    private static CampAudioCatalog Catalog()
    {
        return CampAudio.ParseCatalog(catalog: Packaged(path: CampAudio.CatalogPath));
    }

    private static string InGame(string path)
    {
        return Path.Combine(path1: ProofProtocol.Root, path2: "src/godot-game/game", path3: path);
    }

    private static byte[] Packaged(string path)
    {
        return File.ReadAllBytes(path: InGame(path: path));
    }
}
