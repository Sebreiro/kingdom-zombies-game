using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using KingdomZombies.Core.Content;
using KingdomZombies.Foundation;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Menu;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Foundation.Setup;
using KingdomZombies.Multiplayer.Abstractions;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Exercises ordinary service behavior through the production adapters. A LAN row runs each test without a tier by its
/// name, because it opens sockets or writes a proof.
/// </summary>
public sealed class FoundationLanServicesTests
{
    /// <summary>Manual addresses use the same bounded numeric IPv4 grammar as transport.</summary>
    [Fact]
    public async Task Endpoints_DiscoveryAndManualQueries_FollowContract()
    {
        FoundationEndpoint.TryParse(value: "127.0.0.1:1", address: out string address, port: out int port)
                .ShouldBeTrue();
        address.ShouldBe(expected: "127.0.0.1");
        port.ShouldBe(expected: 1);
        FoundationEndpoint.TryParse(value: "127.0.0.1", address: out _, port: out port).ShouldBeTrue();
        port.ShouldBe(expected: 47778);
        foreach (string invalid in new[] { "::1", "localhost", "127.1", "127.0.0.1:0", "127.0.0.1:65536" })
        {
            FoundationEndpoint.TryParse(value: invalid, address: out _, port: out _).ShouldBeFalse();
        }

        CheckBrowser();
        await RealMulticastFanout();
        ProofProtocol.Record(id: "adapters.discovery", diagnostic: "IPV4_SELECTION_GENERATION_EXPIRY_CODEC");
    }

    /// <summary>Restart, equal names, writer contention and failed publication preserve exact ownership.</summary>
    [Fact]
    public void Profiles_PersistedValues_AreAtomicAndExact()
    {
        string directory = Path.Combine(path1: WorkspacePaths.Temp(purpose: "lan-checks"),
                path2: "profile-tests", path3: Guid.NewGuid().ToString(format: "N"));
        var service = new LocalProfileService(directory: directory, copy: CampClockTests.Copy());
        service.Load().ShouldBeTrue();
        service.Selected.ShouldNotBeNull().DisplayName.ShouldBe(expected: "Player 1");
        string first = service.Selected?.PlayerId ?? throw new InvalidOperationException(message: "PROFILE");
        service.Rename(displayName: "Élodie 生存者").ShouldBeTrue();
        var restarted = new LocalProfileService(directory: directory, copy: CampClockTests.Copy());
        restarted.Load().ShouldBeTrue();
        restarted.Selected.ShouldNotBeNull().PlayerId.ShouldBe(expected: first);
        restarted.Selected.ShouldNotBeNull().DisplayName.ShouldBe(expected: "Élodie 生存者");
        restarted.Create().ShouldBeTrue();
        restarted.Rename(displayName: "Élodie 生存者").ShouldBeTrue();
        string fullName = string.Concat(values: Enumerable.Repeat(element: "生存者😀", count: 128));
        restarted.Rename(displayName: fullName).ShouldBeTrue();
        var longRestart = new LocalProfileService(directory: directory, copy: CampClockTests.Copy());
        longRestart.Load().ShouldBeTrue();
        longRestart.Selected.ShouldNotBeNull().DisplayName.ShouldBe(expected: fullName);
        restarted.Selected.ShouldNotBeNull().PlayerId.ShouldNotBe(expected: first, comparer: StringComparer.Ordinal);
        restarted.Choose(playerId: first.ToUpperInvariant()).ShouldBeFalse();
        restarted.Choose(playerId: first).ShouldBeTrue();
        foreach (string empty in new[] { "", " \t", "\u007F", "\u0080 \u0001" })
        {
            restarted.Rename(displayName: empty).ShouldBeFalse();
            Told(service: restarted).ShouldBe(expected: "Enter a display name to continue.");
        }

        restarted.Rename(displayName: "Élodie 生存者").ShouldBeTrue();
        CheckProfileFailures(directory: directory, first: first);
        ProofProtocol.Record(id: "adapters.profiles", diagnostic: "SCHEMA1_ATOMIC_LOCKED_EXACT_RESTART_RECOVERY");
    }

    /// <summary>An unavailable selected provider cannot bind cached ownership into a new coordinator.</summary>
    [Fact]
    public void Providers_IndependentServices_UseProductionComposition()
    {
        var identity = new FoundationIdentityReplacement(profile: new PlayerProfile(
                playerId: Guid.NewGuid().ToString(format: "N"), displayName: "Equal", ordinal: 1),
                failureReason: "Identity unavailable");
        using var discovery = new LanDiscoveryService();
        var services = new FoundationServices(identity: identity, discovery: discovery,
                connection: () => new FoundationHarnessConnection());
        Should.Throw<InvalidOperationException>(actual: () => services.Create(connected: true,
                nowMilliseconds: () => 0)).Message.ShouldBe(expected: "Identity unavailable");
        var known = new FoundationServices(identity: new FoundationIdentityReplacement(profile: new PlayerProfile(
                playerId: "p", displayName: "Known", ordinal: 1)), discovery: discovery,
                connection: () => new FoundationHarnessConnection());
        Should.Throw<InvalidOperationException>(actual: () => known.Create(connected: true,
                nowMilliseconds: () => 0)).Message.ShouldBe(expected: FoundationServices.VersionMissing);
        known.Create(connected: false, nowMilliseconds: () => 0).PlayerId.ShouldBe(expected: "p");
        FoundationServiceSubstitutionProof.Run();
    }

    /// <summary>
    /// The list says how many play of how many, and which session has a place. A lost run with four players is lost and
    /// not full. The first difference of the games comes before both.
    /// </summary>
    [Fact, Trait("Tier", "1")]
    public void Phase09_E027_PlayersOfFour_ShowTheirState()
    {
        State(row: Row(occupied: 3)).ShouldBe(expected: ("3/4 players · In progress", "Can join"));
        State(row: Row(occupied: 4)).ShouldBe(expected: ("4/4 players · In progress", "Full"));
        State(row: Row(occupied: 3, availability: "Full")).state.ShouldBe(expected: "Full");
        State(row: Row(occupied: 2, limit: 2)).ShouldBe(expected: ("2/2 players · In progress", "Full"));
        State(row: Row(occupied: 4, availability: "Unavailable")).state.ShouldBe(expected: "The camp has fallen");
        State(row: Row(occupied: 4, content: "other")).state.ShouldBe(expected: "Incompatible: other game content");
        State(row: Row(occupied: 4, content: "other", release: "1.4.0")).state.ShouldBe(
                expected: "Incompatible: host has release 1.4.0");
        State(row: Row(occupied: 4, content: "other", release: "1.4.0", protocol: 12)).state.ShouldBe(
                expected: "Incompatible: host has network version 12");
        FoundationBrowser.Refusal(row: Row(occupied: 1, protocol: 12, release: "1.4.0"), own: PeerVersion.Unknown)
                .ShouldBe(expected: new SessionRefusal(reason: SessionReason.Protocol, hostProtocol: 12,
                        hostRelease: "1.4.0"));
        FoundationBrowser.Refusal(row: Row(occupied: 1, protocol: 12), own: null).ShouldBe(
                expected: SessionRefusal.None);
    }

    /// <summary>Two sessions with one name stay two rows, and the address of the host tells them apart.</summary>
    [Fact, Trait("Tier", "1")]
    public void Phase09_E028_EqualNames_StayTwoRows()
    {
        FoundationBrowser browser = Listed(rows: [Row(id: "b", address: "192.168.1.3"),
            Row(id: "a", address: "192.168.1.2")]);
        browser.Rows.Select(selector: row => row.SessionName).ShouldBe(expected: ["Equal", "Equal"]);
        browser.Rows.Select(selector: row => FoundationCopy.Host(row: row, copy: CampClockTests.Copy())).ShouldBe(
                expected: ["Host: Equal · 192.168.1.2", "Host: Equal · 192.168.1.3"]);
        FoundationCopy.Host(row: Row(host: ""), copy: CampClockTests.Copy()).ShouldBe(expected: "192.168.1.2");
    }

    /// <summary>
    /// Without a session the list says so. An empty and a wrong address have their own texts, and an address works also
    /// while no session is found.
    /// </summary>
    [Fact, Trait("Tier", "1")]
    public void Phase09_E029_NoSessionOrAddress_SaysSo()
    {
        FoundationBrowser browser = Listed(rows: []);
        browser.Selected.ShouldBeNull();
        browser.Feedback(copy: CampClockTests.Copy()).ShouldStartWith(expected: "No LAN sessions found");
        CampClockTests.Copy().Text(id: "lan.address.empty").ShouldBe(expected: "Enter a host address first.");
        CampClockTests.Copy().Text(id: "lan.address.invalid").ShouldBe(
                expected: "This is not a valid address. Example: 192.168.1.20");
        FoundationEndpoint.TryParse(value: "", address: out _, port: out _).ShouldBeFalse();
        FoundationEndpoint.TryParse(value: "192.168.1.20", address: out _, port: out _).ShouldBeTrue();
    }

    /// <summary>A name of 40 letters of any language goes through the network into the list without a change.</summary>
    [Fact, Trait("Tier", "1")]
    public void Phase09_E030_FortyCharacters_StayWhole()
    {
        foreach (string letter in new[] { "\u751f", "\u0416", "\U0001F600" })
        {
            string name = string.Concat(values: Enumerable.Repeat(element: letter, count: 40));
            SessionAdvertisement sent = Row(name: FoundationDisplay.Label(value: name));
            SessionAdvertisement got = DiscoveryCodec.Decode(bytes: DiscoveryCodec.Encode(advertisement: sent),
                    address: "192.168.1.2") ?? throw new InvalidOperationException(message: "ROW");
            Listed(rows: [got]).Rows.Single().SessionName.ShouldBe(expected: name);
        }
    }

    /// <summary>The list keeps its order for every order of the network: by name, then by session ID.</summary>
    [Fact, Trait("Tier", "1")]
    public void Phase09_E031_EveryRefresh_KeepsTheOrder()
    {
        SessionAdvertisement[] rows = [Row(id: "3", name: "B"), Row(id: "2", name: "A"), Row(id: "1", name: "B"),
            Row(id: "4", name: "a")];
        for (int turn = 0; turn < rows.Length; turn++)
        {
            FoundationBrowser browser = Listed(rows: [.. rows.Skip(count: turn), .. rows.Take(count: turn)]);
            browser.Rows.Select(selector: row => row.SessionId).ShouldBe(expected: ["2", "1", "3", "4"]);
            browser.Refresh();
            browser.Rows.Select(selector: row => row.SessionId).ShouldBe(expected: ["2", "1", "3", "4"]);
        }
    }

    /// <summary>
    /// The list has a text while it is empty. The address field stands above this text, so it names no direction.
    /// </summary>
    [Fact, Trait("Tier", "1")]
    public void Phase09_E049_EmptyList_HasAText()
    {
        Listed(rows: []).Feedback(copy: CampClockTests.Copy()).ShouldBe(
                expected: "No LAN sessions found\nRefresh to search again, or enter a host address.");
        new FoundationBrowser().Feedback(copy: CampClockTests.Copy()).ShouldBe(
                expected: "Searching for LAN sessions…");
        Listed(rows: [Row(id: "a"), Row(id: "b")]).Feedback(copy: CampClockTests.Copy()).ShouldBe(
                expected: "2 sessions");
    }

    /// <summary>
    /// A search that fails is an error until it works again. Nothing else that the line tells is an error, also not a
    /// chosen session that went away.
    /// </summary>
    [Fact, Trait("Tier", "1")]
    public void Publish_SearchFails_IsAnErrorUntilItWorks()
    {
        using var discovery = new LanDiscoveryService();
        var browser = new FoundationBrowser();
        browser.Replace(service: discovery);
        browser.Failed.ShouldBeFalse();
        foreach ((string? selected, SessionAdvertisement[] rows, string error, bool failed, string text) in
                new (string?, SessionAdvertisement[], string, bool, string)[]
        {
            (null, [Row(id: "a")], "", false, "1 session"),
            ("a", [Row(id: "a")], "lan.unavailable", true, "LAN discovery is unavailable."),
            (null, [], "lan.unavailable", false, "This session is no longer available."),
            (null, [], "", false, "This session is no longer available."),
            ("", [], "lan.unavailable", true, "LAN discovery is unavailable."),
            (null, [], "", false, "No LAN sessions found"),
        })
        {
            if (selected is not null)
            {
                browser.Select(sessionId: selected);
            }

            browser.Publish(generation: discovery.Generation, rows: rows, error: error).ShouldBeTrue();
            browser.Feedback(copy: CampClockTests.Copy()).ShouldStartWith(expected: text);
            browser.Failed.ShouldBe(expected: failed, customMessage: text);
        }
    }

    /// <summary>
    /// A host of an older game does not tell its release and its limit. It stays in the list and cannot be joined. A
    /// field with a wrong form is no session, and nothing breaks.
    /// </summary>
    [Fact, Trait("Tier", "1")]
    public void Advert_OldAndWrongForms_AreReadOrDropped()
    {
        string good = System.Text.Encoding.UTF8.GetString(bytes: DiscoveryCodec.Encode(advertisement: Row(limit: 2)));
        SessionAdvertisement? Read(string from, string to)
        {
            good.ShouldContain(expected: from);
            return DiscoveryCodec.Decode(bytes: System.Text.Encoding.UTF8.GetBytes(s: good.Replace(oldValue: from,
                    newValue: to, comparisonType: StringComparison.Ordinal)), address: "192.168.1.2");
        }

        (Read(from: ",\"limit\":2", to: "")?.Limit, Read(from: ":2}", to: ":3}")?.Limit).ShouldBe(expected: (4, 3));
        SessionAdvertisement old = Read(from: ",\"release\":\"0\"", to: "")
                ?? throw new InvalidOperationException(message: "OLD_HOST");
        old.Release.ShouldBeEmpty();
        State(row: old).state.ShouldBe(expected: "Incompatible: host has release ?");
        string content = PeerVersion.Unknown.Content;
        (string from, string to)[] wrong =
        [
            ("\"limit\":2", "\"limit\":0"), ("\"limit\":2", "\"limit\":5"), ("\"limit\":2", "\"limit\":\"2\""),
            ("\"limit\":2", "\"limit\":2.5"), ("\"release\":\"0\"", "\"release\":7"),
            ("\"release\":\"0\"", "\"release\":\"" + content[..33] + "\""),
            ("\"release\":\"0\"", "\"release\":\"a\\nb\""), (content, content + "0"),
        ];
        foreach ((string from, string to) in wrong)
        {
            Read(from: from, to: to).ShouldBeNull(customMessage: to);
        }
    }

    /// <summary>
    /// A name with a line break or another control character is no session, so no row and no detail line grows over
    /// the controls below. Every other letter stays allowed.
    /// </summary>
    [Fact, Trait("Tier", "1")]
    public void Advert_ControlCharactersInAName_AreDropped()
    {
        foreach (char letter in "\n\r\t\0\u001b\u007f\u0085\u2028\u2029")
        {
            string name = "a" + letter + "b";
            Heard(row: Row(name: name)).ShouldBeNull(customMessage: "name " + (int)letter);
            Heard(row: Row(host: name)).ShouldBeNull(customMessage: "host " + (int)letter);
        }

        foreach (string name in new[]
        {
            "Old Mill", "\u5e9f\u571f", "e\u0301", "\U0001F468\u200D\U0001F469", "a\u00a0b",
        })
        {
            SessionAdvertisement read = Heard(row: Row(name: name, host: name)).ShouldNotBeNull();
            (read.SessionName, read.HostLabel).ShouldBe(expected: (name, name));
        }

        Heard(row: Row(host: "")).ShouldNotBeNull();
    }

    /// <summary>
    /// A save or a profile that a person changed can hold any name. The host still tells one that every guest reads.
    /// </summary>
    [Fact, Trait("Tier", "1")]
    public void Advert_EveryOwnName_IsHeard()
    {
        var room = new SurvivorsPublicationTests.Room();
        string many = string.Concat(values: Enumerable.Repeat(element: "\U0001F9DF", count: 300));
        foreach ((string run, string host, string shown) in new[]
        {
            ("Old\nMill\u2028", "Ki\tm", "Old Mill"), ("   ", "Kim", "Kim"), ("\n", "K\nm", "K m"),
            (many, many, string.Concat(values: Enumerable.Repeat(element: "\U0001F9DF", count: 40))),
        })
        {
            SessionAdvertisement read = Heard(row: RunAdvert.Of(snapshot: room.Host.Snapshot.ShouldNotBeNull(),
                    sessionName: run, profile: new PlayerProfile(playerId: "p", displayName: host, ordinal: 1),
                    places: ("Available", 4), port: 47778, own: PeerVersion.Unknown)).ShouldNotBeNull();
            read.SessionName.ShouldBe(expected: shown);
            (read.SessionName + read.HostLabel).Any(predicate: char.IsControl).ShouldBeFalse();
        }
    }

    /// <summary>
    /// The session file of this computer says how long it waits. The text of an attempt that took too long names the
    /// same number.
    /// </summary>
    [Fact, Trait("Tier", "1")]
    public void Create_SessionFile_SetsBothLimits()
    {
        foreach ((int loss, int join) in new[] { (10, 30), (3, 5) })
        {
            long now = 0;
            var port = new FoundationHarnessConnection();
            using var discovery = new LanDiscoveryService();
            var services = new FoundationServices(identity: new FoundationIdentityReplacement(profile:
                    new PlayerProfile(playerId: "p", displayName: "Known", ordinal: 1)), discovery: discovery,
                    connection: () => port)
            {
                Own = PeerVersion.Unknown,
            };
            FoundationCoordinator guest = services.Create(connected: true, nowMilliseconds: () => now,
                    session: Limits(loss: loss, join: join));
            guest.Lifetime.LossMilliseconds.ShouldBe(expected: loss * 1000);
            guest.Join(address: "192.168.1.2", port: 47778);
            now = (join * 1000) - 1;
            guest.Update(elapsedMilliseconds: 0);
            guest.Finished.ShouldBeFalse();
            now++;
            guest.Update(elapsedMilliseconds: 0);
            guest.End.Reason.ShouldBe(expected: SessionReason.Timeout);
            services.Explain(refusal: guest.End, copy: CampClockTests.Copy()).ShouldContain(
                    expected: "within " + join + " seconds");
        }
    }

    internal static SessionSettings Limits(int loss, int join)
    {
        string file = File.ReadAllText(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/content/config/session-save.json"));
        file = file.Replace(oldValue: "\"connectionLossSeconds\": 10", newValue: "\"connectionLossSeconds\": " + loss,
                comparisonType: StringComparison.Ordinal);
        file = file.Replace(oldValue: "\"joinTimeoutSeconds\": 30", newValue: "\"joinTimeoutSeconds\": " + join,
                comparisonType: StringComparison.Ordinal);
        var limits = SessionSettings.Parse(json: System.Text.Encoding.UTF8.GetBytes(s: file));
        (limits.ConnectionLossSeconds, limits.JoinTimeoutSeconds).ShouldBe(expected: (loss, join));
        return limits;
    }

    internal static SessionAdvertisement Advertisement(string id)
    {
        return new SessionAdvertisement(sessionId: id, sessionName: "Equal 生存者", hostLabel: "Equal",
                address: "127.0.0.1", port: 47778, occupied: 1, availability: "Available",
                protocol: PeerVersion.Unknown.Protocol, content: PeerVersion.Unknown.Content,
                release: PeerVersion.Unknown.Release, limit: 4);
    }

    private static (string players, string state) State(SessionAdvertisement row)
    {
        FoundationCampCopy copy = CampClockTests.Copy();
        return (FoundationCopy.Players(row: row, copy: copy), FoundationCopy.State(refusal: FoundationBrowser.Refusal(
                row: row, own: PeerVersion.Unknown), copy: copy));
    }

    private static FoundationBrowser Listed(SessionAdvertisement[] rows)
    {
        using var discovery = new LanDiscoveryService();
        var browser = new FoundationBrowser();
        browser.Replace(service: discovery);
        browser.Publish(generation: discovery.Generation, rows: rows, error: "").ShouldBeTrue();
        return browser;
    }

    /// <summary>Sends an advert and gives what another player reads of it.</summary>
    private static SessionAdvertisement? Heard(SessionAdvertisement row)
    {
        return DiscoveryCodec.Decode(bytes: DiscoveryCodec.Encode(advertisement: row), address: "192.168.1.2");
    }

    private static SessionAdvertisement Row(string id = "id", string name = "Equal", string address = "192.168.1.2",
            string host = "Equal", int occupied = 1, int limit = 4, string availability = "Available",
            string release = "0",
            string? content = null, int protocol = FoundationProtocol.Version)
    {
        return new SessionAdvertisement(sessionId: id, sessionName: name, hostLabel: host, address: address,
                port: 47778, occupied: occupied, availability: availability, protocol: protocol,
                content: content ?? PeerVersion.Unknown.Content, release: release, limit: limit);
    }

    private static async Task RealMulticastFanout()
    {
        using var host1 = new LanDiscoveryService();
        using var host2 = new LanDiscoveryService();
        using var browser1 = new LanDiscoveryService();
        using var browser2 = new LanDiscoveryService();
        string first = Guid.NewGuid().ToString(format: "N");
        string second = Guid.NewGuid().ToString(format: "N");
        host1.Advertise(advertisement: Advertisement(id: first));
        host2.Advertise(advertisement: Advertisement(id: second));
        var clock = System.Diagnostics.Stopwatch.StartNew();
        bool both = false;
        while (clock.ElapsedMilliseconds < 5000 && !both)
        {
            host1.Update(nowMilliseconds: clock.ElapsedMilliseconds);
            host2.Update(nowMilliseconds: clock.ElapsedMilliseconds);
            SessionAdvertisement[] one = [.. browser1.Update(nowMilliseconds: clock.ElapsedMilliseconds)];
            SessionAdvertisement[] two = [.. browser2.Update(nowMilliseconds: clock.ElapsedMilliseconds)];
            both = HasBoth(rows: one, first: first, second: second)
                    && HasBoth(rows: two, first: first, second: second);
            await Task.Delay(millisecondsDelay: 10, cancellationToken: TestContext.Current.CancellationToken);
        }

        both.ShouldBeTrue(customMessage: host1.FailureReason + host2.FailureReason
                + browser1.FailureReason + browser2.FailureReason);
        host1.Advertise(advertisement: null);
        host2.Advertise(advertisement: null);
        browser1.Update(nowMilliseconds: 10000).Any(predicate: row => StringComparer.Ordinal.Equals(
                x: row.SessionId, y: first)).ShouldBeFalse();
    }

    private static bool HasBoth(SessionAdvertisement[] rows, string first, string second)
    {
        return rows.Any(predicate: row => StringComparer.Ordinal.Equals(x: row.SessionId, y: first))
                && rows.Any(predicate: row => StringComparer.Ordinal.Equals(x: row.SessionId, y: second));
    }

    private static void CheckBrowser()
    {
        using var discovery = new LanDiscoveryService();
        var browser = new FoundationBrowser();
        browser.Replace(service: discovery);
        SessionAdvertisement one = Advertisement(id: "one");
        SessionAdvertisement two = Advertisement(id: "two");
        browser.Publish(generation: discovery.Generation, rows: [one, one, two], error: "").ShouldBeTrue();
        browser.Rows.Count.ShouldBe(expected: 2);
        browser.Select(sessionId: "two");
        browser.Publish(generation: discovery.Generation, rows: [two, one], error: "");
        browser.Selected.ShouldNotBeNull().SessionId.ShouldBe(expected: "two");
        browser.Publish(generation: "obsolete", rows: [], error: "late").ShouldBeFalse();
        browser.Selected.ShouldNotBeNull().SessionId.ShouldBe(expected: "two");
        browser.Publish(generation: discovery.Generation, rows: [one], error: "");
        browser.Selected.ShouldBeNull();
        browser.Feedback(copy: CampClockTests.Copy()).ShouldStartWith(expected: "This session is no longer available.");
        browser.Publish(generation: discovery.Generation, rows: [one], error: "");
        browser.Feedback(copy: CampClockTests.Copy()).ShouldStartWith(expected: "This session is no longer available.");
        browser.Refresh();
        browser.Publish(generation: discovery.Generation, rows: [one], error: "");
        browser.Feedback(copy: CampClockTests.Copy()).ShouldBe(expected: "1 session");
        DiscoveryCodec.Decode(bytes: DiscoveryCodec.Encode(advertisement: one), address: "192.168.1.2")
                .ShouldNotBeNull().Address.ShouldBe(expected: "192.168.1.2");
        DiscoveryCodec.Decode(bytes: new byte[4097], address: "127.0.0.1").ShouldBeNull();
        DiscoveryCodec.Decode(bytes: "{}"u8.ToArray(), address: "127.0.0.1").ShouldBeNull();
        string longName = string.Concat(values: Enumerable.Repeat(element: "生存者😀", count: 128));
        FoundationDisplay.Label(value: longName).EndsWith(value: '…')
                .ShouldBeTrue();
        var longAdvertisement = new SessionAdvertisement(sessionId: "long", sessionName: FoundationDisplay.Label(
                value: longName), hostLabel: FoundationDisplay.Label(value: longName), address: "127.0.0.1",
                port: 47778, occupied: 4, availability: "Full", protocol: 1, content: PeerVersion.Unknown.Content,
                release: new string(c: '9', count: PeerVersion.MaximumReleaseLength), limit: 4);
        DiscoveryCodec.Encode(advertisement: longAdvertisement).Length.ShouldBeLessThanOrEqualTo(expected: 4096);
    }

    /// <summary>Gets what the player reads about the last fault of the profiles.</summary>
    private static string Told(LocalProfileService service)
    {
        return FoundationServices.Explain(failure: service.FailureReason, copy: CampClockTests.Copy());
    }

    private static void CheckProfileFailures(string directory, string first)
    {
        string path = Path.Combine(path1: directory, path2: "profiles.json");
        byte[] before = File.ReadAllBytes(path: path);
        var failed = new LocalProfileService(directory: directory, copy: CampClockTests.Copy(), publish: (_, _) =>
                throw new IOException(message: "Injected atomic-publication failure"));
        failed.Load().ShouldBeTrue();
        failed.Rename(displayName: "Changed").ShouldBeFalse();
        Told(service: failed).ShouldBe(expected: "Could not save this profile. Try again or choose another profile.");
        failed.Selected.ShouldNotBeNull().PlayerId.ShouldBe(expected: first);
        File.ReadAllBytes(path: path).ShouldBe(expected: before);
        var bounded = new LocalProfileService(directory: directory, copy: CampClockTests.Copy());
        bounded.Load().ShouldBeTrue();
        bounded.Rename(displayName: new string(c: '界', count: 1048576)).ShouldBeFalse();
        File.ReadAllBytes(path: path).ShouldBe(expected: before);
        using (var writer = new FileStream(path: Path.Combine(path1: directory, path2: "profiles.lock"),
                mode: FileMode.Open, access: FileAccess.ReadWrite, share: FileShare.None))
        {
            failed.Create().ShouldBeFalse();
            File.ReadAllBytes(path: path).ShouldBe(expected: before);
        }

        foreach (string corrupt in new[] { "{", "{\"schema\":1,\"selected\":\"bad\",\"profiles\":[]}",
            "{\"schema\":1,\"selected\":\"bad\",\"profiles\":[{\"name\":\"Name\",\"ordinal\":1}]}" })
        {
            File.WriteAllText(path: path, contents: corrupt);
            var broken = new LocalProfileService(directory: directory, copy: CampClockTests.Copy());
            broken.Load().ShouldBeFalse();
            Told(service: broken).ShouldBe(
                    expected: "Could not load this profile. Choose another profile or create a new profile.");
            broken.Selected.ShouldBeNull();
            File.ReadAllText(path: path).ShouldBe(expected: corrupt);
            broken.Create().ShouldBeTrue();
            broken.Selected.ShouldNotBeNull().PlayerId.ShouldNotBe(expected: first, comparer: StringComparer.Ordinal);
            Directory.GetFiles(path: directory, searchPattern: "profiles.corrupt.*.json").Length.ShouldBeGreaterThan(
                    expected: 0);
        }
    }
}
