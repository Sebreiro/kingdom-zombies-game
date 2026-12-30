using System.IO;
using KingdomZombies.Foundation.Fight;

namespace KingdomZombies.Verification.Tests;

/// <summary>The packaged numbers of the fight effects and hits to try them with.</summary>
internal static class FightSamples
{
    internal const double Ground = 540;

    internal static byte[] Document()
    {
        return File.ReadAllBytes(path: Path.Combine(path1: ProofProtocol.Root, path2: "src/godot-game/game",
                path3: FightNumbersReader.DocumentPath));
    }

    internal static FightNumbers Packaged()
    {
        return FightNumbersReader.Read(presentation: Document());
    }

    /// <summary>A bat that hits a person from the left, one second into the run, close to the own survivor.</summary>
    internal static FightImpact Bat(double at = 1000)
    {
        return new FightImpact
        {
            At = at,
            X = 100,
            Y = Ground - 21,
            Ground = Ground,
            Way = (1, 0),
            Blood = FightBlood.Person,
            Damage = 32,
            Force = FightForce.Stagger,
            Distance = 1,
        };
    }
}
