using System;
using System.IO;
using KingdomZombies.Foundation;
using KingdomZombies.Foundation.Controls;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves the file of the buttons: it reads back equal, never stops the game, is repaired the same way every time and
/// stays whole when a save is refused.
/// </summary>
[Trait("Tier", "1")]
public sealed class ControlSettingsTests
{
    /// <summary>Each change is in use and saved at once, and another start of the game reads it back.</summary>
    [Fact]
    public void ControlSettings_EveryChange_IsSavedAtOnce()
    {
        string directory = Folder();
        ControlSettings settings = Restored(directory: directory);
        settings.Current.ShouldBe(expected: ControlBindings.Defaults);
        File.Exists(path: Stored(directory: directory)).ShouldBeFalse();
        settings.Reset();
        File.Exists(path: Stored(directory: directory)).ShouldBeFalse();
        settings.Assign(action: ControlAction.Jump, field: ControlField.Primary, code: 68).ShouldBe(
                expected: [ControlAction.MoveRight]);
        settings.Clear(action: ControlAction.Food4, field: ControlField.Primary);
        Restored(directory: directory).Current.ShouldBe(expected: settings.Current);
        File.ReadAllText(path: Stored(directory: directory)).ShouldBe(expected:
                """
                {"schema":1,"bindings":{"MoveLeft":[65,4194319],"MoveRight":[null,4194321],
                "Sprint":[4194325,null],"Jump":[68,null],"RightHand":[-1,null],"LeftHand":[-2,null],
                "HeavyBlow":[4194326,null],"Shove":[70,null],"CancelShot":[81,null],"Interact":[69,null],
                "Inventory":[73,null],"Rotate":[82,null],"QuickMove":[4194326,null],"Split":[4194325,null],
                "Food1":[49,null],"Food2":[50,null],"Food3":[51,null],"Food4":[null,null],"Map":[77,null]}}
                """.ReplaceLineEndings(replacementText: ""));
        settings.Reset();
        Restored(directory: directory).Current.ShouldBe(expected: ControlBindings.Defaults);
        Directory.GetFiles(path: directory).Length.ShouldBe(expected: 1);
    }

    /// <summary>A corrupt, empty, oversized or newer file gives the shipped buttons; a change replaces it.</summary>
    [Fact]
    public void ControlFile_Damaged_GivesTheDefaults()
    {
        string directory = Folder();
        foreach (string damaged in new[] { "", "{", "null", "[]", "7", "{}", """{"schema":1}""",
            """{"schema":1,"bindings":[]}""", """{"schema":"1","bindings":{"Jump":[70,null]}}""",
            """{"schema":2,"bindings":{"Jump":[70,null]}}""", """{"schema":1,"bindings":{}}""",
            """{"schema":1,"bindings":{"Jump":[70,null]},"\ud800x":0}""",
            """{"\ud800xxxxx":0,"schema":1,"binding":{}}""", """{"schema":1,"bindings":{"\ud800x":[70,null]}}""",
            new(c: ' ', count: LocalSettingsFile.MaximumBytes + 1) })
        {
            File.WriteAllText(path: Stored(directory: directory), contents: damaged);
            Restored(directory: directory).Current.ShouldBe(expected: ControlBindings.Defaults,
                    customMessage: damaged[..Math.Min(val1: damaged.Length, val2: 40)]);
            ControlSettings repaired = Restored(directory: directory);
            _ = repaired.Assign(action: ControlAction.Jump, field: ControlField.Primary, code: 70);
            repaired.SaveFailed.ShouldBeFalse();
            Restored(directory: directory).Current.ShouldBe(expected: repaired.Current);
        }
    }

    /// <summary>An action with an invalid entry, such as Escape or the wheel, gets its own defaults.</summary>
    [Fact]
    public void ControlFile_InvalidAction_GetsItsDefaults()
    {
        string directory = Folder();
        File.WriteAllText(path: Stored(directory: directory), contents: """
                {"schema":1,"bindings":{"Jump":[70,null],"Attack":[-4,null],"Sprint":[4194305,71],"Rotate":[84],
                "Interact":"E","Inventory":[1.5,null],"Food1":[null,null],"Food2":[0,null],"Split":[-2,75],
                "QuickMove":[-1,null],"Other":[90,null]}}
                """);
        ControlBindings expected = ControlBindings.Defaults.Assign(action: ControlAction.Jump,
                field: ControlField.Primary, code: 70).bindings.Clear(action: ControlAction.Food1,
                        field: ControlField.Primary);
        Restored(directory: directory).Current.ShouldBe(expected: expected);
    }

    /// <summary>
    /// A file from the time of one attack button keeps that button for the right hand, and the newer actions get
    /// their shipped buttons that are still free: the shove stays without one, because its F is taken. The
    /// name of today wins over the old one, and the next save writes only the names of today.
    /// </summary>
    [Fact]
    public void ControlFile_FormerAttackName_IsTheRightHand()
    {
        string directory = Folder();
        File.WriteAllText(path: Stored(directory: directory), contents: """
                {"schema":1,"bindings":{"MoveLeft":[65,4194319],"MoveRight":[68,4194321],"Sprint":[4194325,null],
                "Jump":[32,null],"Attack":[70,-3],"Interact":[69,null],"Inventory":[73,null],"Rotate":[82,null],
                "QuickMove":[4194326,null],"Split":[4194325,null],"Food1":[49,null],"Food2":[50,null],
                "Food3":[51,null],"Food4":[52,null],"Map":[77,null]}}
                """);
        ControlSettings settings = Restored(directory: directory);
        settings.Current.Of(action: ControlAction.RightHand).ShouldBe(expected: new ControlBinding(primary: 70,
                secondary: ControlButton.MiddleMouse));
        settings.Current.Of(action: ControlAction.LeftHand).ShouldBe(expected: new ControlBinding(
                primary: ControlButton.RightMouse));
        settings.Current.Of(action: ControlAction.CancelShot).ShouldBe(expected: new ControlBinding(primary: 81));
        settings.Current.Of(action: ControlAction.HeavyBlow).ShouldBe(expected: new ControlBinding(
                primary: ControlButton.Ctrl));
        settings.Current.Unset.ShouldBe(expected: [ControlAction.Shove]);
        settings.Clear(action: ControlAction.Food4, field: ControlField.Primary);
        string saved = File.ReadAllText(path: Stored(directory: directory));
        saved.ShouldContain(expected: "\"RightHand\":[70,-3]");
        saved.ShouldNotContain(expected: "\"Attack\"");
        Restored(directory: directory).Current.ShouldBe(expected: settings.Current);
        File.WriteAllText(path: Stored(directory: directory), contents: """
                {"schema":1,"bindings":{"Attack":[70,null],"RightHand":[71,null],"Jump":[-2,null],"Sprint":[81,null]}}
                """);
        ControlBindings both = Restored(directory: directory).Current;
        both.Of(action: ControlAction.RightHand).ShouldBe(expected: new ControlBinding(primary: 71));
        both.InWorld(code: 70).ShouldBe(expected: ControlAction.Shove);
        both.Unset.ShouldBe(expected: [ControlAction.LeftHand, ControlAction.CancelShot]);
    }

    /// <summary>
    /// A file from before the heavy blow and the shove, whose player already used Ctrl and F in the world. The old
    /// actions keep both buttons, the two new ones wait without one, and the page names them. The player can give them
    /// other buttons, and that is saved.
    /// </summary>
    [Fact]
    public void ControlFile_OldFileUsesCtrlAndF_NewActionsWaitWithoutAButton()
    {
        string directory = Folder();
        File.WriteAllText(path: Stored(directory: directory), contents: """
                {"schema":1,"bindings":{"Jump":[4194326,null],"Interact":[70,null],"QuickMove":[4194326,null]}}
                """);
        ControlSettings settings = Restored(directory: directory);
        settings.Current.InWorld(code: ControlButton.Ctrl).ShouldBe(expected: ControlAction.Jump);
        settings.Current.InWorld(code: 70).ShouldBe(expected: ControlAction.Interact);
        settings.Current.Of(action: ControlAction.QuickMove).ShouldBe(expected: new ControlBinding(
                primary: ControlButton.Ctrl));
        settings.Current.Unset.ShouldBe(expected: [ControlAction.HeavyBlow, ControlAction.Shove]);
        _ = settings.Assign(action: ControlAction.HeavyBlow, field: ControlField.Primary, code: 71);
        _ = settings.Assign(action: ControlAction.Shove, field: ControlField.Primary, code: 72);
        ControlBindings again = Restored(directory: directory).Current;
        again.ShouldBe(expected: settings.Current);
        again.Unset.ShouldBeEmpty();
        (again.InWorld(code: 71), again.InWorld(code: 72)).ShouldBe(expected: (ControlAction.HeavyBlow,
                ControlAction.Shove));
    }

    /// <summary>
    /// A button stored twice stays with the first action, and a default that a stored button has taken stays empty.
    /// </summary>
    [Fact]
    public void ControlFile_Conflicts_AreRepairedInOrder()
    {
        string directory = Folder();
        File.WriteAllText(path: Stored(directory: directory), contents: """
                {"schema":1,"bindings":{"Interact":[74,65],"Jump":[74,74],"Rotate":[74,75],"QuickMove":[75,32]}}
                """);
        ControlBindings repaired = Restored(directory: directory).Current;
        repaired.Of(action: ControlAction.Jump).ShouldBe(expected: new ControlBinding(primary: 74));
        repaired.Of(action: ControlAction.Interact).ShouldBe(expected: new ControlBinding(secondary: 65));
        repaired.Of(action: ControlAction.MoveLeft).ShouldBe(expected: new ControlBinding(
                secondary: ControlButton.LeftArrow));
        repaired.Of(action: ControlAction.Rotate).ShouldBe(expected: new ControlBinding(primary: 74, secondary: 75));
        repaired.Of(action: ControlAction.QuickMove).ShouldBe(expected: new ControlBinding(secondary: 32));
        repaired.Of(action: ControlAction.MoveRight).ShouldBe(expected: ControlBindings.Defaults.Of(
                action: ControlAction.MoveRight));
    }

    /// <summary>The file of a newer game stays until a change, which keeps a copy of it.</summary>
    [Fact]
    public void ControlFile_Newer_IsKeptBeforeAChange()
    {
        const string Newer = """{"schema":2,"bindings":[1]}""";
        string directory = Folder();
        File.WriteAllText(path: Stored(directory: directory), contents: Newer);
        ControlSettings settings = Restored(directory: directory);
        File.ReadAllText(path: Stored(directory: directory)).ShouldBe(expected: Newer);
        settings.Clear(action: ControlAction.Jump, field: ControlField.Primary);
        settings.SaveFailed.ShouldBeFalse();
        File.ReadAllText(path: Path.Combine(path1: directory, path2: "controls.schema-2.json")).ShouldBe(
                expected: Newer);
        Restored(directory: directory).Current.ShouldBe(expected: settings.Current);
    }

    /// <summary>
    /// A refused save keeps the old file and the new buttons, and the same choice is saved again later.
    /// </summary>
    [Fact]
    public void ControlSettings_RefusedSave_KeepsTheChoice()
    {
        string directory = Folder();
        Restored(directory: directory).Clear(action: ControlAction.Jump, field: ControlField.Primary);
        string before = File.ReadAllText(path: Stored(directory: directory));
        bool refuse = true;
        var settings = new ControlSettings();
        settings.Restore(file: new ControlBindingFile(directory: directory, publish: (source, target) =>
        {
            if (refuse)
            {
                throw new UnauthorizedAccessException(message: "Injected");
            }

            File.Move(sourceFileName: source, destFileName: target, overwrite: true);
        }));
        settings.Reset();
        settings.SaveFailed.ShouldBeTrue();
        settings.Current.ShouldBe(expected: ControlBindings.Defaults);
        File.ReadAllText(path: Stored(directory: directory)).ShouldBe(expected: before);
        Directory.GetFiles(path: directory).Length.ShouldBe(expected: 1);
        refuse = false;
        settings.Reset();
        settings.SaveFailed.ShouldBeFalse();
        Restored(directory: directory).Current.ShouldBe(expected: ControlBindings.Defaults);
    }

    private static ControlSettings Restored(string directory)
    {
        var settings = new ControlSettings();
        settings.Restore(file: new ControlBindingFile(directory: directory));
        return settings;
    }

    private static string Stored(string directory)
    {
        return Path.Combine(path1: directory, path2: "controls.json");
    }

    private static string Folder()
    {
        string directory = Path.Combine(path1: WorkspacePaths.Temp(purpose: "control-settings"),
                path2: Guid.NewGuid().ToString(format: "N"));
        _ = Directory.CreateDirectory(path: directory);
        return directory;
    }
}
