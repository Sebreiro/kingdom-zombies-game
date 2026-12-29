using System.Linq;
using KingdomZombies.Core.Content;
using KingdomZombies.Foundation.Menu;
using KingdomZombies.Foundation.Setup;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves the rules of the run settings screen.</summary>
[Trait("Tier", "1")]
public sealed class SetupModelTests
{
    /// <summary>The screen opens with the values of the files, and Enter starts at once.</summary>
    [Fact]
    public void Setup_NewRun_StartsWithTheFileValues()
    {
        SetupModel model = New();
        model.Rows.Select(selector: row => row.Text).ShouldBe(expected: ["2", "10", "5", "3", "100", "100"]);
        model.Form.Name.ShouldBe(expected: "Player 1's camp");
        model.Focus.ShouldBe(expected: SetupFocus.Start);
        model.Press(key: RunMenuKey.Accept).ShouldBeFalse();
        (model.Starting, model.CanStart).ShouldBe(expected: (true, false));
        (model.Due(), model.Due(), model.Due()).ShouldBe(expected: (false, true, false));
        model.Form.Settings.ShouldBe(expected: RunSettings.From(documents: RunSettingsTests.Shipped()));
    }

    /// <summary>A typed night gets into the values of the run.</summary>
    [Fact]
    public void Type_StartNight_IsInTheRun()
    {
        SetupModel model = New();
        model.Form.Type(row: RunSetting.StartNight, text: "4");
        model.Form.Settings?.StartNight.ShouldBe(expected: 4);
    }

    private static SetupModel New(bool hosted = false, string profile = "Player 1")
    {
        return new SetupModel(copy: CampClockTests.Copy(), hosted: hosted, profile: profile,
                documents: RunSettingsTests.Shipped());
    }
}
