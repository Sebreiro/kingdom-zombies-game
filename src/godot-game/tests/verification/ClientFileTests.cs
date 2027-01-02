using System;
using System.IO;
using System.Linq;
using System.Text;
using KingdomZombies.Foundation;
using KingdomZombies.Foundation.Controls;
using KingdomZombies.Foundation.Hud;
using KingdomZombies.Foundation.Sound.Characters;
using KingdomZombies.Foundation.Sound.Library;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves that the game takes the shipped buttons, the view and the limits of the sounds from its two client files,
/// that a wrong value names its field, and that the shipped values keep the game as it was.
/// </summary>
[Trait("Tier", "1")]
public sealed class ClientFileTests
{
    /// <summary>The shipped file gives every action the buttons that stood in the code before. The two fight actions of
    /// section 17.15 came with the file.</summary>
    [Fact]
    public void Buttons_ShippedFile_AreTheOldOnes()
    {
        ControlBindings shipped = ControlDefaults.Read(preferences: Packaged(path: ControlDefaults.Path));
        (ControlAction action, int primary, int? secondary)[] expected =
        [
            (ControlAction.MoveLeft, 'A', ControlButton.LeftArrow),
            (ControlAction.MoveRight, 'D', ControlButton.RightArrow),
            (ControlAction.Sprint, ControlButton.Shift, null), (ControlAction.Jump, ' ', null),
            (ControlAction.RightHand, ControlButton.LeftMouse, null),
            (ControlAction.LeftHand, ControlButton.RightMouse, null),
            (ControlAction.HeavyBlow, ControlButton.Ctrl, null), (ControlAction.Shove, 'F', null),
            (ControlAction.CancelShot, 'Q', null),
            (ControlAction.Interact, 'E', null), (ControlAction.Inventory, 'I', null),
            (ControlAction.Rotate, 'R', null),
            (ControlAction.QuickMove, ControlButton.Ctrl, null), (ControlAction.Split, ControlButton.Shift, null),
            (ControlAction.Food1, '1', null), (ControlAction.Food2, '2', null), (ControlAction.Food3, '3', null),
            (ControlAction.Food4, '4', null), (ControlAction.Map, 'M', null),
        ];
        expected.Select(selector: row => row.action).ShouldBe(expected: ControlBindings.Actions);
        foreach ((ControlAction action, int primary, int? secondary) in expected)
        {
            shipped.Of(action: action).ShouldBe(expected: new ControlBinding(primary: primary, secondary: secondary),
                    customMessage: action.ToString());
        }

        ControlBindings.Defaults.ShouldBe(expected: shipped);
        new ControlSettings().Current.ShouldBe(expected: shipped);
    }

    /// <summary>
    /// Each name of a button that the file can use. The jump gets it, and the actions that have it by default move
    /// away.
    /// </summary>
    [Theory]
    [InlineData("Up", ControlButton.UpArrow)]
    [InlineData("Down", ControlButton.DownArrow)]
    [InlineData("Left", ControlButton.LeftArrow)]
    [InlineData("Right", ControlButton.RightArrow)]
    [InlineData("Space", ControlButton.Space)]
    [InlineData("Shift", ControlButton.Shift)]
    [InlineData("Ctrl", ControlButton.Ctrl)]
    [InlineData("Alt", ControlButton.Alt)]
    [InlineData("MouseLeft", ControlButton.LeftMouse)]
    [InlineData("MouseMiddle", ControlButton.MiddleMouse)]
    [InlineData("MouseRight", ControlButton.RightMouse)]
    [InlineData("Z", 'Z')]
    [InlineData("0", '0')]
    public void Buttons_EachName_GivesItsButton(string name, int code)
    {
        string json = Encoding.UTF8.GetString(bytes: Packaged(path: ControlDefaults.Path));
        foreach ((int row, string free) in new[] { (0, "T"), (1, "G"), (2, "H"), (4, "J"), (5, "K"),
            (6, "L") })
        {
            json = ConfigurationMutation.With(json: json, path: Defaults(row: row), raw: "[\"" + free + "\"]");
        }

        ControlBindings bindings = Buttons(json: ConfigurationMutation.With(json: json, path: Defaults(row: 3),
                raw: "[\"" + name + "\"]"));
        bindings.Of(action: ControlAction.Jump).ShouldBe(expected: new ControlBinding(primary: code));
    }

    /// <summary>A wrong list of buttons is refused with the file and the field, and nothing takes its place.</summary>
    [Theory]
    [InlineData("bindings.18", null, "bindings")]
    [InlineData("bindings.18.action", "\"fly\"", "bindings.18.action")]
    [InlineData("bindings.18.action", "\"jump\"", "bindings.18.action")]
    [InlineData("bindings.18.action", null, "bindings.18.action")]
    [InlineData("bindings.18.defaults", null, "bindings.18.defaults")]
    [InlineData("bindings.18.defaults", "[]", "bindings.18.defaults")]
    [InlineData("bindings.18.defaults", "[\"M\",\"N\",\"B\"]", "bindings.18.defaults")]
    [InlineData("bindings.18.defaults", "[\"M\",\"M\"]", "bindings.18.defaults.1")]
    [InlineData("bindings.18.defaults.0", "\"Escape\"", "bindings.18.defaults.0")]
    [InlineData("bindings.18.defaults.0", "\"m\"", "bindings.18.defaults.0")]
    [InlineData("bindings.18.defaults.0", "7", "bindings.18.defaults.0")]
    [InlineData("bindings.18.defaults.0", "\"E\"", "bindings.18.defaults.0")]
    [InlineData("bindings.9.defaults.0", "\"MouseLeft\"", "bindings.9.defaults.0")]
    [InlineData("bindings.10.defaults.0", "\"MouseRight\"", "bindings.10.defaults.0")]
    [InlineData("bindings.11.defaults.0", "\"MouseLeft\"", "bindings.11.defaults.0")]
    [InlineData("bindings", "{}", "bindings")]
    [InlineData("id", "\"DT-24\"", "id")]
    [InlineData("version", "2", "version")]
    public void Buttons_WrongFile_NamesTheField(string path, string? raw, string field)
    {
        string json = Encoding.UTF8.GetString(bytes: Packaged(path: ControlDefaults.Path));
        string changed = raw is null ? ConfigurationMutation.Without(json: json, path: path)
                : ConfigurationMutation.With(json: json, path: path, raw: raw);
        Refusal(read: () => Buttons(json: changed)).ShouldStartWith(
                expected: "CONTROL_DEFAULTS content/config/local-preferences.json " + field + " ");
    }

    /// <summary>A file that is no JSON object is refused for both readers.</summary>
    [Theory]
    [InlineData("")]
    [InlineData("{")]
    [InlineData("[]")]
    [InlineData("null")]
    public void Files_NoObject_AreRefused(string json)
    {
        Refusal(read: () => Buttons(json: json)).ShouldStartWith(expected: "CONTROL_DEFAULTS " + ControlDefaults.Path);
        Refusal(read: () => Presentation(json: json)).ShouldStartWith(
                expected: "PRESENTATION " + PresentationSettings.Path);
    }

    /// <summary>
    /// Another shipped button reaches a player without own buttons, a reset, and an own file that does not have this
    /// action. The own buttons of a player stay.
    /// </summary>
    [Fact]
    public void Buttons_OtherDefault_IsUsed()
    {
        string json = Encoding.UTF8.GetString(bytes: Packaged(path: ControlDefaults.Path));
        ControlBindings defaults = Buttons(json: ConfigurationMutation.With(json: json, path: Defaults(row: 9),
                raw: "[\"K\"]"));
        string directory = Path.Combine(path1: WorkspacePaths.Temp(purpose: "client-files"),
                path2: Guid.NewGuid().ToString(format: "N"));
        Directory.CreateDirectory(path: directory);
        try
        {
            var file = new ControlBindingFile(directory: directory);
            var settings = new ControlSettings();
            settings.Restore(file: file, defaults: defaults);
            settings.Current.Of(action: ControlAction.Interact).First.ShouldBe(expected: 'K');

            settings.Assign(action: ControlAction.Interact, field: ControlField.Primary, code: 'T').ShouldBeEmpty();
            settings.Reset();
            settings.Current.ShouldBe(expected: defaults);

            File.WriteAllText(path: Path.Combine(path1: directory, path2: ControlBindingFile.FileName),
                    contents: """{"schema":1,"bindings":{"Jump":[74,null]}}""");
            settings.Restore(file: file, defaults: defaults);
            settings.Current.Of(action: ControlAction.Interact).First.ShouldBe(expected: 'K');
            settings.Current.Of(action: ControlAction.Jump).First.ShouldBe(expected: 'J');
        }
        finally
        {
            Directory.Delete(path: directory, recursive: true);
        }
    }

    /// <summary>With the shipped file the view and the sounds are those of before.</summary>
    [Fact]
    public void Presentation_ShippedFile_KeepsTheView()
    {
        var shipped = PresentationSettings.Read(presentation: Packaged(path: PresentationSettings.Path));
        PresentationSettings.Current.ShouldBe(expected: shipped);
        shipped.SmoothingSeconds.ShouldBe(expected: 0.15);
        WorldCamera.Zoom.ShouldBe(expected: 2.5);
        FoundationSpectator.CameraLimitPixels.ShouldBe(expected: 4_864);
        SoundVoices.Maximum.ShouldBe(expected: 24);
        SoundCues.All.Max(selector: cue => SoundRank.Overlap(cue: cue)).ShouldBe(expected: 4);
        WorldCamera.Follow(shown: 10, target: 110, seconds: 0.15, settings: shipped).ShouldBe(
                expected: 10 + (100 * (1 - Math.Exp(d: -1))), tolerance: 1e-12);
    }

    /// <summary>Each of the four values changes what its reader does.</summary>
    [Fact]
    public void Presentation_OtherValue_ChangesTheResult()
    {
        WorldCamera.ZoomOf(settings: Changed(field: "camera.horizontalUnits", raw: "64")).ShouldBe(expected: 1.25);
        WorldCamera.Follow(shown: 0, target: 1, seconds: 0.3,
                settings: Changed(field: "camera.smoothingSeconds", raw: "0.3")).ShouldBe(
                        expected: 1 - Math.Exp(d: -1), tolerance: 1e-12);
        Playing(settings: Changed(field: "audio.gameplayConcurrentLimit", raw: "6"), same: false).ShouldBe(expected: 6);
        Playing(settings: PresentationSettings.Current, same: false).ShouldBe(expected: 24);
        Playing(settings: PresentationSettings.Current, same: true).ShouldBe(expected: 4);
        PresentationSettings one = Changed(field: "audio.repeatedEffectLimit", raw: "1");
        Playing(settings: one, same: true).ShouldBe(expected: 1);
        SoundCues.All.ShouldAllBe(elementPredicate: cue => SoundRank.Overlap(cue: cue, settings: one) == 1);
    }

    /// <summary>Both ends of each range load, and a value beyond them names its field.</summary>
    [Theory]
    [InlineData("camera.horizontalUnits", "20", "80", "19.999", "80.001")]
    [InlineData("camera.smoothingSeconds", "0.01", "2", "0.009", "2.001")]
    [InlineData("audio.gameplayConcurrentLimit", "4", "64", "0", "65")]
    [InlineData("audio.repeatedEffectLimit", "1", "16", "0", "17")]
    public void Presentation_Range_HasTwoEnds(string field, string minimum, string maximum, string below, string above)
    {
        Changed(field: field, raw: minimum).ShouldNotBe(expected: Changed(field: field, raw: maximum));
        foreach (string raw in new[] { below, above, "null", "\"4\"", "{}", "1e999" })
        {
            Refusal(read: () => Changed(field: field, raw: raw)).ShouldStartWith(
                    expected: "PRESENTATION content/config/presentation.json " + field + " ");
        }
    }

    /// <summary>
    /// The two limits belong together: one sound cannot play more often than all sounds. A single voice is allowed, a
    /// table without voices is not. A missing part and another file are refused too.
    /// </summary>
    [Fact]
    public void Presentation_LimitsAndIdentity_AreChecked()
    {
        string single = ConfigurationMutation.With(json: Shipped(), path: "audio.repeatedEffectLimit", raw: "1");
        Presentation(json: ConfigurationMutation.With(json: single, path: "audio.gameplayConcurrentLimit", raw: "1"))
                .SoundLimit.ShouldBe(expected: 1);
        foreach ((string field, string json) in new[]
        {
            ("audio.gameplayConcurrentLimit", ConfigurationMutation.With(json: single,
                    path: "audio.gameplayConcurrentLimit", raw: "0")),
            ("audio.repeatedEffectLimit", ConfigurationMutation.With(json: Shipped(),
                    path: "audio.gameplayConcurrentLimit", raw: "3")),
            ("audio", ConfigurationMutation.Without(json: Shipped(), path: "audio")),
            ("camera", ConfigurationMutation.With(json: Shipped(), path: "camera", raw: "7")),
            ("id", ConfigurationMutation.With(json: Shipped(), path: "id", raw: "\"DT-16\"")),
            ("version", ConfigurationMutation.With(json: Shipped(), path: "version", raw: "2")),
        })
        {
            Refusal(read: () => Presentation(json: json)).ShouldStartWith(
                    expected: "PRESENTATION content/config/presentation.json " + field + " ");
        }
    }

    /// <summary>The copies inside the program are the packaged files, and a wrong name is told.</summary>
    [Fact]
    public void ShippedFile_Copies_AreThePackagedFiles()
    {
        foreach (string path in new[] { ControlDefaults.Path, PresentationSettings.Path })
        {
            ShippedFile.Read(path: path).ShouldBe(expected: Packaged(path: path));
            Packaged(path: path).Length.ShouldBeLessThan(expected: 2_500);
        }

        Refusal(read: () => ShippedFile.Read(path: "content/config/none.json")).ShouldBe(
                expected: "SHIPPED_FILE content/config/none.json");
    }

    private static string Defaults(int row)
    {
        return FormattableString.Invariant(formattable: $"bindings.{row}.defaults");
    }

    private static ControlBindings Buttons(string json)
    {
        return ControlDefaults.Read(preferences: Encoding.UTF8.GetBytes(s: json));
    }

    private static PresentationSettings Presentation(string json)
    {
        return PresentationSettings.Read(presentation: Encoding.UTF8.GetBytes(s: json));
    }

    /// <summary>
    /// Gets the shipped settings with another value. The text takes the place of a mark, because a number like 1e999
    /// does not survive a parser.
    /// </summary>
    private static PresentationSettings Changed(string field, string raw)
    {
        string marked = ConfigurationMutation.With(json: Shipped(), path: field, raw: "\"the-new-value\"");
        return Presentation(json: marked.Replace(oldValue: "\"the-new-value\"", newValue: raw,
                comparisonType: StringComparison.Ordinal));
    }

    /// <summary>Gets how many voices sound after many equally loud ones asked for a place.</summary>
    private static int Playing(PresentationSettings settings, bool same)
    {
        var voices = new SoundVoices(settings: settings);
        for (int voice = 0; voice < 100; voice++)
        {
            _ = voices.Admit(cue: same ? "hurt" : "hurt." + voice, rank: 4, loudness: 1, now: voice, limit: 100);
        }

        return voices.Count;
    }

    private static string Refusal(Func<object> read)
    {
        return Should.Throw<InvalidDataException>(actual: () => _ = read()).Message;
    }

    private static string Shipped()
    {
        return Encoding.UTF8.GetString(bytes: Packaged(path: PresentationSettings.Path));
    }

    private static byte[] Packaged(string path)
    {
        return File.ReadAllBytes(path: Path.Combine(path1: ProofProtocol.Root, path2: "src/godot-game/game",
                path3: path));
    }
}
