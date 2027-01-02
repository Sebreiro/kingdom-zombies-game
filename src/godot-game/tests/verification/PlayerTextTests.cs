using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using KingdomZombies.Foundation;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Menu;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves that the texts come from the catalog in every script, and that their words decide nothing.</summary>
[Trait("Tier", "1")]
public sealed class PlayerTextTests
{
    /// <summary>
    /// A catalog without a row that the game uses is refused with the key of the row. The same holds for a key that no
    /// check at the start knows: the player never gets an empty text for it.
    /// </summary>
    [Fact]
    public void Phase09_E051_MissingKey_Fails()
    {
        foreach (string id in new[] { "hud.blocked.jump.load", "menu.profile.choose", "lan.none", "inventory.title",
            "item.IT-08.name" })
        {
            Failed(action: () => Changed(edit: rows => rows.Remove(item: Row(rows: rows, id: id)))).ShouldBe(
                    expected: "CAMP_COPY_MISSING " + id);
        }

        FoundationCampCopy copy = CampClockTests.Copy();
        Failed(action: () => copy.Text(id: "hud.no-such-row")).ShouldBe(
                expected: "CAMP_COPY_MISSING hud.no-such-row");
        Failed(action: () => copy.Format(id: "lan.no-such-row", arguments: CampCopyArgument.Integer(name: "count",
                value: 1))).ShouldBe(expected: "CAMP_COPY_MISSING lan.no-such-row");
    }

    /// <summary>
    /// A catalog in another language gives exactly its letters, as a whole text and with a value in it. A value keeps
    /// its letters too, and a letter with a mark of its own is not joined into another one.
    /// </summary>
    [Theory]
    [InlineData("chinese")]
    [InlineData("cyrillic")]
    [InlineData("arabic")]
    [InlineData("combined")]
    public void Phase09_E052_OtherScripts_StayExact(string script)
    {
        string word = Word(script: script);
        FoundationCampCopy copy = Changed(edit: rows =>
        {
            Row(rows: rows, id: "hud.load.heavy")["text"] = word;
            Row(rows: rows, id: "spectator.following")["text"] = word + " {name} " + word;
        });
        Runes(text: copy.Text(id: "hud.load.heavy")).ShouldBe(expected: Runes(text: word));
        Runes(text: copy.Format(id: "spectator.following", arguments: CampCopyArgument.Label(name: "name",
                value: word))).ShouldBe(expected: Runes(text: word + " " + word + " " + word));
    }

    /// <summary>A name with braces is a name. The filled text is never read again as a template.</summary>
    [Fact]
    public void Format_NameWithBraces_StaysAName()
    {
        CampClockTests.Copy().Format(id: "hud.player", arguments:
        [
            CampCopyArgument.Integer(name: "number", value: 2),
            CampCopyArgument.Label(name: "name", value: "{number} {name}"),
        ]).ShouldBe(expected: "P2 · {number} {name}");
    }

    /// <summary>
    /// A name in any script is the same name after the profile was written and read again, and so is the label that the
    /// lists and notices show. The longest name of the check has 40 letters.
    /// </summary>
    [Fact]
    public void UI43_OtherScripts_EqualAfterLoad()
    {
        string root = Path.Combine(path1: Path.GetTempPath(), path2: "kz-names-"
                + Guid.NewGuid().ToString(format: "N"));
        try
        {
            string[] names = [Word(script: "chinese"), Word(script: "cyrillic"), Word(script: "arabic"), "さくら",
                string.Concat(values: Enumerable.Repeat(element: "营", count: 40))];
            foreach (string name in names)
            {
                var writer = new LocalProfileService(directory: root, copy: CampClockTests.Copy());
                writer.Load().ShouldBeTrue();
                writer.Rename(displayName: name).ShouldBeTrue(customMessage: writer.FailureReason);
                var reader = new LocalProfileService(directory: root, copy: CampClockTests.Copy());
                reader.Load().ShouldBeTrue(customMessage: reader.FailureReason);
                string loaded = reader.Selected.ShouldNotBeNull().DisplayName;
                Runes(text: loaded).ShouldBe(expected: Runes(text: name));
                FoundationDisplay.IsLine(value: loaded).ShouldBeTrue();
                Runes(text: FoundationDisplay.Line(value: loaded)).ShouldBe(expected: Runes(text: name));
                Runes(text: FoundationDisplay.Label(value: loaded)).ShouldBe(expected: Runes(text: name));
            }
        }
        finally
        {
            if (Directory.Exists(path: root))
            {
                Directory.Delete(path: root, recursive: true);
            }
        }
    }

    /// <summary>
    /// Each refused action has its text and its marked part. The texts are the ones from before the catalog. The parts
    /// are those that the first words of the text chose then: "Too much" the load, "Not enough" the stamina.
    /// </summary>
    [Theory]
    [InlineData("attack", "Cooldown", "hud.blocked.attack.cooldown", "Hands", "Attack cooling down.")]
    [InlineData("attack", "InsufficientStamina", "hud.blocked.attack.stamina", "Hands",
            "Not enough stamina to attack.")]
    [InlineData("attack", "BrokenWeapon", "hud.blocked.attack.broken", "Hands",
            "Weapon broken. Free that hand or change weapons.")]
    [InlineData("attack", "HandsBusy", "hud.blocked.attack.hands", "Hands", "That hand holds no weapon.")]
    [InlineData("attack", "IncompatibleHands", "hud.blocked.attack.hands", "Hands", "That hand holds no weapon.")]
    [InlineData("food", "Cooldown", "hud.blocked.food.cooldown", "None", "Food cooling down.")]
    [InlineData("food", "StaleFood", "hud.blocked.food.stale", "None", "Food stack unavailable. Assign carried food.")]
    [InlineData("food", "InvalidFood", "hud.blocked.food.stale", "None",
            "Food stack unavailable. Assign carried food.")]
    [InlineData("jump", "Overloaded", "hud.blocked.jump.load", "Load", "Too much weight to jump.")]
    [InlineData("jump", "InsufficientStamina", "hud.blocked.jump.stamina", "Stamina", "Not enough stamina to jump.")]
    [InlineData("sprint", "Overloaded", "hud.blocked.sprint.load", "Load", "Too much weight to sprint.")]
    [InlineData("sprint", "InsufficientStamina", "hud.blocked.sprint.stamina", "Stamina",
            "Not enough stamina to sprint.")]
    public void Notice_RefusedAction_HasItsTextAndPart(string kind, string status, string key, string part, string text)
    {
        (string found, HudNoticePart marked) = HudNotices.For(kind: kind, status: status).ShouldNotBeNull();
        (found, marked.ToString()).ShouldBe(expected: (key, part));
        CampClockTests.Copy().Text(id: found).ShouldBe(expected: text);
        if (kind is "jump" or "sprint")
        {
            bool load = text.StartsWith(value: "Too much", comparisonType: StringComparison.Ordinal);
            bool stamina = text.StartsWith(value: "Not enough", comparisonType: StringComparison.Ordinal);
            (load, stamina).ShouldBe(expected: (marked is HudNoticePart.Load, marked is HudNoticePart.Stamina));
        }
    }

    /// <summary>An action that works, a slow answer and an action without a notice say nothing.</summary>
    [Theory]
    [InlineData("attack", "Accepted")]
    [InlineData("attack", "EmptyAmmo")]
    [InlineData("jump", "Cooldown")]
    [InlineData("sprint", "")]
    [InlineData("food", "Overloaded")]
    [InlineData("respawn", "Early")]
    public void Notice_OtherAnswer_IsNone(string kind, string status)
    {
        HudNotices.For(kind: kind, status: status).ShouldBeNull();
    }

    /// <summary>A code of the status gives its word, and the hint says where the survivor stands.</summary>
    [Fact]
    public void Hud_CodesAndPlaces_GiveTheirWords()
    {
        FoundationCampCopy copy = CampClockTests.Copy();
        _loads.Select(selector: code => HudCopy.Load(code: code, copy: copy)).ShouldBe(expected: _loads);
        _rests.Select(selector: code => HudCopy.Rest(code: code, copy: copy)).ShouldBe(expected: _rests);
        World(inside: true, safe: false, near: true).ShouldBe(
                expected: "I\nShared stash in reach. Rest is unsafe with an enemy nearby.");
        World(inside: true, safe: true, near: true).ShouldBe(expected: "I\nShared stash in reach. Safe to rest.");
        World(inside: false, safe: true, near: false).ShouldBe(
                expected: "I\nShared stash out of reach. Rest is unsafe outside camp.");
        HudCopy.World(place: null, copy: copy, instructions: "I").ShouldBe(expected: "I");
        HudCopy.World(place: null, copy: copy, instructions: "I", reach: "R").ShouldBe(expected: "I\nR");
    }

    /// <summary>The fault of a service shows as its text, and no fault as no text. A key never shows.</summary>
    [Fact]
    public void Service_Fault_ShowsItsText()
    {
        FoundationCampCopy copy = CampClockTests.Copy();
        FoundationServices.Explain(failure: "", copy: copy).ShouldBeEmpty();
        foreach (string key in new[] { "menu.profile.name-needed", "menu.profile.load-failed",
            "menu.profile.save-failed", "lan.unavailable" })
        {
            string text = FoundationServices.Explain(failure: key, copy: copy);
            text.ShouldContain(expected: " ", customMessage: key);
            text.ShouldNotContain(expected: key, customMessage: key);
        }
    }

    /// <summary>In English a code of the status and its word are the same.</summary>
    private static readonly string[] _loads = ["Normal", "Heavy", "Overloaded"];
    private static readonly string[] _rests = ["Unsafe", "Resting", "Recovering"];

    /// <summary>Gets a word in another script. The names of the test cases stay plain letters.</summary>
    private static string Word(string script)
    {
        return script switch
        {
            "chinese" => "王小明的营地",
            "cyrillic" => "Анна",
            "arabic" => "أحمد",
            _ => "e\u0301\u0327 \u1100\u1161",
        };
    }

    private static string World(bool inside, bool safe, bool near)
    {
        return HudCopy.World(place: (0, inside, safe, near), copy: CampClockTests.Copy(), instructions: "I");
    }

    private static Rune[] Runes(string text)
    {
        return [.. text.EnumerateRunes()];
    }

    private static string Failed(Func<object> action)
    {
        return Should.Throw<InvalidDataException>(actual: () => action()).Message;
    }

    /// <summary>Gets the shipped catalog with a change.</summary>
    private static FoundationCampCopy Changed(Action<JsonArray> edit)
    {
        JsonNode catalog = JsonNode.Parse(utf8Json: File.ReadAllBytes(path: Path.Combine(path1: ProofProtocol.Root,
                path2: "src/godot-game/game/content/text/en.json"))).ShouldNotBeNull();
        edit(obj: catalog["rows"].ShouldNotBeNull().AsArray());
        return FoundationCampCopy.Parse(catalog: Encoding.UTF8.GetBytes(s: catalog.ToJsonString()),
                catalogId: "TXT-01");
    }

    private static JsonNode Row(JsonArray rows, string id)
    {
        return rows.Single(predicate: row => StringComparer.Ordinal.Equals(x: (string?)row?["id"], y: id))
                .ShouldNotBeNull();
    }
}
