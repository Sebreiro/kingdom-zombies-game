using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Saves;
using KingdomZombies.Core.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves that an older save opens in the present game and that its file stays as it is. No older format was ever
/// released, so the tests make one: format 0 lacks a setting, and in it the bow is one cell shorter. They build it from
/// a save of today.
/// </summary>
[Trait("Tier", "1")]
public sealed class SaveConversionTests : IDisposable
{
    /// <summary>
    /// E-22: an older save lies on the disk and is opened twice. Both runs are equal, the setting that it lacks has its
    /// value, and the file has the same bytes as before.
    /// </summary>
    [Fact]
    public void Phase09_E022_OlderFormat_FileStaysEqual()
    {
        byte[] older = Older(session: WithBowAtTheEdge(bow: out _));
        _ = Directory.CreateDirectory(path: _folder);
        string path = Path.Combine(path1: _folder, path2: "00000001-manual.kzsave");
        File.WriteAllBytes(path: path, bytes: older);
        byte[][] captures = [.. Enumerable.Range(start: 0, count: 2).Select(selector: _ =>
        {
            byte[] file = File.ReadAllBytes(path: path);
            SaveContainer.Check(file: file, conversions: Chain).reason.ShouldBe(expected: SaveReason.None);
            SavedRun saved = SaveContainer.Read(file: file, conversions: Chain);
            saved.Settings.RetaliationPercent.ShouldBe(expected: 100);
            return Opened(saved: saved).CaptureRunSnapshot();
        })];
        captures[1].ShouldBe(expected: captures[0]);
        new FileInfo(fileName: path).Length.ShouldBe(expected: older.Length);
        File.ReadAllBytes(path: path).ShouldBe(expected: older);
    }

    /// <summary>
    /// Every item of the older save is there with the same kind, quantity, condition and place. The bow lies at the
    /// edge of a page, where the longer one of today has no room, and keeps the size that it had.
    /// </summary>
    [Fact]
    public void OlderFormat_AllItemsAreThere()
    {
        FoundationSession session = WithBowAtTheEdge(bow: out InventoryItem bow);
        FoundationSession opened = Opened(saved: SaveContainer.Read(file: Older(session: session),
                conversions: Chain));
        opened.Inventory.Items.OrderBy(keySelector: item => item.Id).ShouldBe(expected:
                session.Inventory.Items.OrderBy(keySelector: item => item.Id));
        opened.Definitions.Items["IT-07"].Footprint.ShouldBe(expected: new GridSize(width: 2, height: 5));
        SurvivorsInventoryTests.Find(session: opened, id: bow.Id).Location.ShouldBeOfType<StashCell>().Footprint
                .ShouldBe(expected: new GridSize(width: 2, height: 4));
        opened.Inventory.SavedLayout.ShouldNotBeNull().Items[bow.Id].legacy.ShouldBeTrue();
        opened.Step(elapsedMilliseconds: 1000);
        SurvivorsInventoryTests.Find(session: opened, id: bow.Id).ShouldBe(expected: bow);
    }

    /// <summary>
    /// Two steps run one after the other, the older one first. A number that no step touches keeps its written text.
    /// Without one of the steps the format is not covered, and no file names a format below 0.
    /// </summary>
    [Fact]
    public void OlderFormat_TwoSteps_RunInOrder()
    {
        var calls = new List<int>();
        Func<JsonObject, JsonObject> Noted(int step)
        {
            return content =>
            {
                calls.Add(item: step);
                content["last"] = step;
                return content;
            };
        }

        SaveConversions both = Steps((-1, Noted(step: -1)), (0, Noted(step: 0)));
        both.Covers(format: -1).ShouldBeTrue();
        both.Covers(format: 0).ShouldBeTrue();
        both.Covers(format: 1).ShouldBeTrue();
        both.Covers(format: -2).ShouldBeFalse();
        both.Covers(format: 2).ShouldBeFalse();
        Steps((-1, Noted(step: -1))).Covers(format: -1).ShouldBeFalse();
        Steps((0, Noted(step: 0))).Covers(format: -1).ShouldBeFalse();
        byte[] body = both.Convert(format: -1, body: """{"a":1.50,"b":[1E+2]}"""u8.ToArray());
        calls.ShouldBe(expected: [-1, 0]);
        Encoding.UTF8.GetString(bytes: body).ShouldBe(expected: """{"a":1.50,"b":[1E+2],"last":0}""");
        (SaveHeader? header, SaveReason reason) = SaveContainer.Check(file: Older(session: SaveStoreTests.Started(),
                format: -1), conversions: both);
        header.ShouldBeNull();
        reason.ShouldBe(expected: SaveReason.Changed);
    }

    /// <summary>A format below the present one that nobody can convert is refused, and the message has its number.
    /// </summary>
    [Fact]
    public void OlderFormat_WithoutAStep_IsChanged()
    {
        byte[] older = Older(session: SaveStoreTests.Started());
        foreach (SaveConversions? steps in new[] { null, SaveConversions.Shipped, Steps((-1, content => content)) })
        {
            (SaveHeader? header, SaveReason reason) = SaveContainer.Check(file: older, conversions: steps);
            header.ShouldBeNull();
            reason.ShouldBe(expected: SaveReason.Changed);
            SaveException error = Should.Throw<SaveException>(actual: () => SaveContainer.Read(file: older,
                    conversions: steps));
            (error.Reason, error.Message).ShouldBe(expected: (SaveReason.Changed, "SAVE_HEADER_FORMAT 0"));
        }
    }

    /// <summary>
    /// A step fails, or gives something that is no good run. The save is refused with the reason of its fault, and what
    /// a step gives passes every check of an ordinary save.
    /// </summary>
    [Fact]
    public void OlderFormat_BrokenStep_IsChanged()
    {
        byte[] older = Older(session: SaveStoreTests.Started());
        foreach (Exception fault in new Exception[] { new InvalidDataException(message: "odd"),
            new KeyNotFoundException(message: "odd") })
        {
            SaveException error = Refused(file: older, step: _ => throw fault);
            (error.Reason, error.Message).ShouldBe(expected: (SaveReason.Changed, "SAVE_CONVERSION_STEP 0"));
            error.InnerException.ShouldBeSameAs(expected: fault);
        }

        (Action<JsonObject> spoil, SaveReason reason, string message)[] rows =
        [
            (body => Files(body: body).Remove(propertyName: ItemsPath).ShouldBeTrue(), SaveReason.Changed,
                "SAVED_RUN_DOCUMENTS " + ItemsPath),
            (body => SaveFileTests.List(parent: body, "run", "Inventory", "Items")[0].ShouldNotBeNull()["DefinitionId"]
                = "IT-999", SaveReason.UnknownContent, "RUN_SNAPSHOT_DEFINITION IT-999"),
            (body => body["more"] = "".PadLeft(totalWidth: SaveContainer.MaximumBodyBytes, paddingChar: 'a'),
                SaveReason.Changed, "SAVE_BODY_SIZE"),
        ];
        foreach ((Action<JsonObject> spoil, SaveReason reason, string message) in rows)
        {
            SaveException error = Refused(file: older, step: body =>
            {
                JsonObject present = Present(body: body);
                spoil(obj: present);
                return present;
            });
            (error.Reason, error.Message).ShouldBe(expected: (reason, message));
        }
    }

    /// <summary>
    /// The first release has nothing older than itself. Whoever adds a step also adds the kept save of that format.
    /// </summary>
    [Fact]
    public void Shipped_HasNoStep_InTheFirstRelease()
    {
        SaveConversions.Shipped.Covers(format: SaveContainer.Format).ShouldBeTrue();
        SaveConversions.Shipped.Covers(format: SaveContainer.Format - 1).ShouldBeFalse();
        SaveContainer.Format.ShouldBe(expected: 1);
        SaveContainer.Compatibility.ShouldBe(expected: 1);
    }

    /// <summary>Deletes the folder of the test.</summary>
    public void Dispose()
    {
        SaveListTests.Clear(folder: _folder);
    }

    /// <summary>Gets the chain of the made-up format: it adds the setting and makes the bow one cell longer.</summary>
    internal static SaveConversions Chain { get; } = Steps((0, Present));

    /// <summary>Starts a run with a bow at the edge of a stash page of its own.</summary>
    internal static FoundationSession WithBowAtTheEdge(out InventoryItem bow)
    {
        FoundationSession session = SaveStoreTests.Started();
        InventoryItem seed = SurvivorsInventoryTests.Seed(session: session, definitionId: "IT-07");
        StashCell edge = SurvivorsInventoryTests.Cell(session: session, item: seed,
                page: ((StashCell)seed.Location).Page, x: 8, y: 6);
        SurvivorsInventoryTests.Move(session: session, source: seed, target: edge).ShouldBeTrue();
        bow = seed with { Location = edge };
        return session;
    }

    /// <summary>Gives the present moment of a run as a file of the made-up format.</summary>
    internal static byte[] Older(FoundationSession session, int format = 0)
    {
        JsonObject body = JsonNode.Parse(utf8Json: SaveStoreTests.Pinned(session: session).ToBody()).ShouldNotBeNull()
                .AsObject();
        body["settings"].ShouldNotBeNull().AsObject().Remove(propertyName: "retaliationPercent").ShouldBeTrue();
        byte[] bytes = Encoding.UTF8.GetBytes(s: body.ToJsonString());
        using var stream = new MemoryStream();
        using (var zip = new GZipStream(stream: stream, compressionLevel: CompressionLevel.Fastest, leaveOpen: true))
        {
            zip.Write(buffer: bytes);
        }

        byte[] packed = stream.ToArray();
        JsonObject header = SaveFileTests.Parts(file: SaveFileTests.Good).header;
        header["format"] = format;
        header["bodyLength"] = packed.Length;
        header["bodyLimit"] = bytes.Length;
        header["bodySha256"] = Convert.ToHexStringLower(inArray: SHA256.HashData(source: packed));
        return SaveFileTests.Joined(header: Encoding.UTF8.GetBytes(s: header.ToJsonString()), packed: packed);
    }

    /// <summary>Opens a save for the player who made it.</summary>
    internal static FoundationSession Opened(SavedRun saved)
    {
        return RunResume.Open(saved: saved, sessionId: "second-session", playerId: "player", actorId: "actor",
                label: "Player 1");
    }

    /// <summary>Makes a chain of these steps.</summary>
    internal static SaveConversions Steps(params (int format, Func<JsonObject, JsonObject> step)[] steps)
    {
        return new SaveConversions(steps: steps.ToImmutableDictionary(keySelector: row => row.format,
                elementSelector: row => row.step));
    }

    private const string ItemsPath = "content/config/items.json";
    private readonly string _folder = SaveStoreTests.Folder();

    /// <summary>The step of the made-up format 0.</summary>
    private static JsonObject Present(JsonObject body)
    {
        body["settings"].ShouldNotBeNull()["retaliationPercent"] = 100;
        JsonObject files = Files(body: body);
        JsonNode items = JsonNode.Parse(json: files[ItemsPath].ShouldNotBeNull().GetValue<string>()).ShouldNotBeNull();
        SaveFileTests.List(parent: items, "definitions").Single(predicate: row => row.ShouldNotBeNull()["id"]
                .ShouldNotBeNull().GetValue<string>() is "IT-07").ShouldNotBeNull()["footprint"].ShouldNotBeNull()[1]
                = 5;
        files[ItemsPath] = items.ToJsonString();
        return body;
    }

    private static JsonObject Files(JsonObject body)
    {
        return body["documents"].ShouldNotBeNull().AsObject();
    }

    private static SaveException Refused(byte[] file, Func<JsonObject, JsonObject> step)
    {
        SaveConversions chain = Steps((0, step));
        SaveContainer.Check(file: file, conversions: chain).reason.ShouldBe(expected: SaveReason.None);
        return Should.Throw<SaveException>(actual: () => SaveContainer.Read(file: file, conversions: chain));
    }
}
