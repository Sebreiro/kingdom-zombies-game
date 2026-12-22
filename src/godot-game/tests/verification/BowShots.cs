using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Session;
using Shouldly;

namespace KingdomZombies.Verification.Tests;

/// <summary>Shoots the bow of a player in a test the way a player does: draw, wait and release.</summary>
internal static class BowShots
{
    /// <summary>The time from the start of a draw to the full draw of the delivered bow, in milliseconds.</summary>
    internal const long FullDraw = 800;

    /// <summary>Draws the bow fully toward the aim, which takes 0.8 s of the run, and releases the arrow.</summary>
    internal static CombatOutcome Loose(FoundationSession session, CombatAim aim, long sequence = 1,
            ItemActionController? controller = null)
    {
        ItemActionController shooter = controller ?? SurvivorsMeleeTests.Control();
        session.Postures.Draw(controller: shooter, sequence: sequence, drawn: true, aim: aim)
                .ShouldBe(expected: CombatStatus.Accepted);
        session.Step(elapsedMilliseconds: FullDraw);
        return session.Attack(controller: shooter, sequence: sequence, aim: aim);
    }

    /// <summary>
    /// Gets the aim of a player who holds the bow high enough for the arrow to pass the target. The bow points at the
    /// aim and the arrow falls below that line, so the player aims above a far target.
    /// </summary>
    internal static CombatAim Raised(FoundationSession session, decimal x, decimal y, decimal share = 1,
            string owner = SurvivorsMeleeTests.Owner)
    {
        RunPublication root = CampSeamTests.Root(session: session);
        ProjectileDefinition arrow = root.Definitions.Combat.Arrow;
        (decimal x, decimal y) release = RunProjectiles.Release(world: root.World,
                shooter: SurvivorsMeleeTests.Survivor(session: session, id: owner));
        (decimal across, decimal up) = ArrowLaunch.Arc(origin: release, target: (x, y), speed: arrow.Speed * share,
                gravity: arrow.Gravity).ShouldNotBeNull();
        return new CombatAim(x: (double)(release.x + across * Lead), y: (double)(release.y + up * Lead));
    }

    private const decimal Lead = 1000;
}
