using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation.Automation;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>Proves which zombies a draw record looks for, and by which IDs it finds their figures.</summary>
[Trait("Tier", "1")]
public sealed class DrawnZombiesTests
{
    /// <summary>
    /// The camera stands at 40 u of a world whose origin is at 10 u, so its middle is at 50 u. Rigs exist up to 28 u
    /// from it: the zombie at that distance is looked for and the one a step farther is not. A body is found by its
    /// corpse first and by the zombie that it was second.
    /// </summary>
    [Fact]
    public void Near_LivingAndDead_AreThoseThatCanHaveARig()
    {
        using var document = JsonDocument.Parse(json: """
                {"OriginX": 10000, "Ground": 0,
                "Hostiles": [{"Id": "h1", "Ids": ["zombie-1", "zombie-2", "zombie-3", "zombie-4"],
                "X": [2200, 2199, 7800, 7801], "Bits": [0, 0, 0, 0], "Looks": ["", "", "", ""], "Strikes": [],
                "Flinches": [], "Heights": []},
                {"Id": "h2", "Ids": ["zombie-5"], "X": [5000], "Bits": [0], "Looks": [""], "Strikes": [],
                "Flinches": [], "Heights": []}],
                "Bodies": [{"Id": "b1", "Ids": ["zombie-8", "zombie-9"], "Targets": ["corpse-8", "corpse-9"],
                "X": [5000, 9000], "Bits": [0, 0], "Looks": ["", ""], "Heights": [], "Died": [1, 2]}]}
                """);

        DrawnZombies.Near(world: document.RootElement, camera: 640).Select(selector: zombie => zombie.kind + " "
                + zombie.id + " " + string.Join(separator: ',', values: zombie.figures)).ShouldBe(expected:
                [
                    "Hostiles zombie-1 zombie-1", "Hostiles zombie-3 zombie-3", "Hostiles zombie-5 zombie-5",
                    "Bodies zombie-8 corpse-8,zombie-8",
                ]);
    }
}
