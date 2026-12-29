using System.Collections.Immutable;

namespace KingdomZombies.Foundation.Sound.Library;

/// <summary>Every generated sound the game plays by name. A test keeps the lists equal to the document.</summary>
internal static class SoundCues
{
    internal const string MusicDay = "music.day";
    internal const string MusicNight = "music.night";
    internal const string MusicTension = "music.tension";
    internal const string AmbienceDay = "ambience.day";
    internal const string AmbienceNight = "ambience.night";

    /// <summary>The sound that lets a player hear a new effects volume: short, plain and neither high nor low.
    /// </summary>
    internal const string Sample = "arrow.hit.wood";

    internal static ImmutableArray<string> Music { get; } = [MusicDay, MusicNight, MusicTension];

    internal static ImmutableArray<string> Ambience { get; } = [AmbienceDay, AmbienceNight];

    internal static ImmutableArray<string> All { get; } =
    [
        "step.ground.walk", "step.ground.run", "step.ground.back", "step.wood.walk", "step.wood.run", "step.wood.back",
        "step.stone.walk", "step.stone.run", "step.stone.back", "step.metal.walk", "step.metal.run", "step.metal.back",
        "step.grass.walk", "step.grass.run", "step.grass.back", "step.leaves.walk", "step.leaves.run",
        "step.leaves.back", "step.gravel.walk", "step.gravel.run", "step.gravel.back", "step.mud.walk", "step.mud.run",
        "step.mud.back", "step.ash.walk", "step.ash.run", "step.ash.back",
        "jump.takeoff", "land.light", "land.heavy", "turn.scuff", "turn.skid", "cloth.move", "cloth.turn", "gear.move",
        "breath.calm.in", "breath.calm.out", "breath.run.in", "breath.run.out", "breath.tired.in", "breath.tired.out",
        "effort.strike", "effort.jump", "effort.rise", "hurt", "death.breath", "death.fall",
        "swing.fist.right", "swing.fist.left", "swing.knife.right", "swing.knife.left", "swing.machete.right",
        "swing.machete.left", "swing.club.right", "swing.club.left", "swing.bat.right", "swing.bat.left",
        "hit.flesh.fist", "hit.flesh.blade", "hit.flesh.blunt", "hit.cloth", "hit.armor.light", "hit.armor.plate",
        "hit.wall.wood", "hit.wall.metal",
        "heavy.fist.right", "heavy.fist.left", "heavy.knife.right", "heavy.knife.left", "heavy.machete.right",
        "heavy.machete.left", "heavy.club.right", "heavy.club.left", "heavy.bat.right", "heavy.bat.left",
        "kick.swing", "kick.hit", "fall.body", "blood.splat",
        "break.wood", "break.metal", "break.cloth",
        "bow.draw", "bow.letdown", "bow.release.weak", "bow.release.full", "arrow.pass", "arrow.hit.ground", Sample,
        "arrow.hit.metal", "arrow.hit.flesh",
        "bag.open", "bag.search", "bag.close", "pocket.open", "pocket.search", "pocket.close", "hand.grab",
        "equip.cloth", "equip.armor", "equip.weapon", "eat.bite", "eat.chew", "eat.swallow",
        "zombie.step", "zombie.moan", "zombie.attack", "zombie.claw", "zombie.hurt", "zombie.rise", "zombie.death",
        "zombie.burst",
        "spit.gather", "spit.release", "spit.hit",
        "camp.bell", "saw.stroke", "workshop.work", "forage.dig",
    ];
}
