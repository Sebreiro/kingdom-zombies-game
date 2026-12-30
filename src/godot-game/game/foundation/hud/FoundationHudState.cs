using System;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Session;

namespace KingdomZombies.Foundation.Hud;

/// <summary>Reads a single current private HUD publication and derives display-only transitions from it.</summary>
internal sealed class FoundationHudState
{
    /// <summary>The last stretch of daylight, in milliseconds, in which the clock warns of nightfall (UA-5).</summary>
    internal const long NightWarningMilliseconds = 30_000;

    /// <summary>The UI-04 <c>status.warning</c> text glyph drawn beside the clock text, never inside it.</summary>
    internal const string WarningGlyph = "!";

    internal long Generation { get; private init; }
    internal string Survivor { get; private init; } = "";
    internal long Revision { get; private init; }
    internal long RunTime { get; private init; }
    internal decimal Health { get; private init; }
    internal decimal Stamina { get; private init; }
    internal decimal MaximumHealth { get; private init; }
    internal decimal MaximumStamina { get; private init; }
    internal string Rest { get; private init; } = "";
    internal string Load { get; private init; } = "";
    internal decimal Weight { get; private init; }
    internal decimal Soft { get; private init; }
    internal decimal Severe { get; private init; }
    internal decimal Speed { get; private init; }
    internal decimal Cost { get; private init; }
    internal long Money { get; private init; }
    internal HudStateItem? Left { get; private init; }
    internal HudStateItem? Right { get; private init; }
    internal bool LeftAttack { get; private init; }
    internal bool RightAttack { get; private init; }
    internal int? Ammo { get; private init; }
    internal decimal? FlinchAt { get; private init; }

    /// <summary>
    /// Gets how much of the attack interval of the left hand is left, from 1 to 0: its own strike, or the attack of
    /// the whole body when the hand took part in it.
    /// </summary>
    internal decimal LeftShade { get; private init; }

    /// <summary>Gets how much of the attack interval of the right hand is left, from 1 to 0.</summary>
    internal decimal RightShade { get; private init; }

    /// <summary>
    /// Gets when the last strike of the left hand alone began and when that hand is ready again, in the time of the
    /// run. Null before its first strike and after an attack of the whole body.
    /// </summary>
    internal (decimal at, decimal ready)? LeftStrike { get; private init; }

    /// <summary>Gets when the last strike of the right hand alone began and when that hand is ready again.</summary>
    internal (decimal at, decimal ready)? RightStrike { get; private init; }

    /// <summary>Gets the stagger, the fall, the shove and the heavy blow of the survivor.</summary>
    internal required HudStateFight Fight { get; init; }

    /// <summary>Gets what the tile of the left hand shows about the fight.</summary>
    internal HudStateTile LeftTile => new(fight: Fight, wait: LeftShade, windUp: Fight.LeftWindUp);

    /// <summary>Gets what the tile of the right hand shows about the fight.</summary>
    internal HudStateTile RightTile => new(fight: Fight, wait: RightShade, windUp: Fight.RightWindUp);

    /// <summary>Gets what the tile of the shove shows.</summary>
    internal HudStateTile ShoveTile => new(fight: Fight, wait: Fight.ShoveShade);

    internal decimal FoodShade { get; private init; }
    internal ImmutableArray<HudStateItem?> Food { get; private init; } = [];
    internal string SprintBlock { get; private init; } = "";

    internal string WeightText
    {
        get
        {
            decimal rounded = Math.Round(d: Weight, decimals: 2, mode: MidpointRounding.AwayFromZero);
            string displayed = Band(weight: rounded, soft: Soft, severe: Severe);
            return StringComparer.Ordinal.Equals(x: displayed, y: Load) ? Number(value: Weight)
                    : Weight.ToString(format: "0.############################", provider: CultureInfo.InvariantCulture);
        }
    }

    /// <summary>
    /// Gets the next limit the carried weight counts toward: the soft limit while the load is normal, otherwise the
    /// severe one.
    /// </summary>
    internal decimal LoadLimit => Load is "Normal" ? Soft : Severe;

    /// <summary>Gets the carried weight and its next limit, for example "11.4 / 20 kg".</summary>
    internal string LoadText => WeightText + " / " + Number(value: LoadLimit) + " kg";

    /// <summary>Gets how much of the next limit is used, from 0 to 1. An overloaded survivor always has 1.</summary>
    internal decimal LoadFraction => Load is "Overloaded" ? 1
            : LoadLimit > 0 ? Math.Clamp(value: Weight / LoadLimit, min: 0, max: 1) : 0;

    internal static FoundationHudState? Read(FoundationRunView view, string survivor, long generation)
    {
        JsonElement header = view.Header;
        if (generation <= 0 || view.Epoch != generation
                || !StringComparer.Ordinal.Equals(x: Text(value: header, field: "SurvivorId"), y: survivor)
                || header.GetProperty(propertyName: "Hud") is not { ValueKind: JsonValueKind.Object } hud)
        {
            return null;
        }

        long elapsed = header.GetProperty(propertyName: "RootTime").GetInt64();
        bool leftAttack = hud.GetProperty(propertyName: nameof(LeftAttack)).GetBoolean();
        bool rightAttack = hud.GetProperty(propertyName: nameof(RightAttack)).GetBoolean();
        decimal body = Sweep(elapsed: elapsed, from: Optional(value: hud, field: "AttackAt"),
                due: Optional(value: hud, field: "AttackReady"));
        (decimal at, decimal ready)? left = Strike(hud: hud, hand: "Left");
        (decimal at, decimal ready)? right = Strike(hud: hud, hand: "Right");
        return new FoundationHudState
        {
            Survivor = survivor,
            Generation = generation,
            Revision = view.Revision,
            RunTime = elapsed,
            Health = Take(value: header, field: "Health"),
            Stamina = Take(value: header, field: "Stamina"),
            MaximumHealth = Take(value: header, field: "MaximumHealth"),
            MaximumStamina = Take(value: header, field: "MaximumStamina"),
            Rest = Text(value: hud, field: "Rest"),
            Load = Text(value: hud, field: "Load"),
            Weight = Take(value: hud, field: "Weight"),
            Soft = Take(value: hud, field: "Soft"),
            Severe = Take(value: hud, field: "Severe"),
            Speed = Take(value: hud, field: "Speed"),
            Cost = Take(value: hud, field: "Cost"),
            Money = hud.GetProperty(propertyName: nameof(Money)).GetInt64(),
            Left = ReadItem(value: hud.GetProperty(propertyName: nameof(Left))),
            Right = ReadItem(value: hud.GetProperty(propertyName: nameof(Right))),
            LeftAttack = leftAttack,
            RightAttack = rightAttack,
            Ammo = (int?)Optional(value: hud, field: "Ammo"),
            FlinchAt = Optional(value: hud, field: "FlinchAt"),
            LeftShade = Math.Max(val1: leftAttack ? body : 0, val2: Sweep(elapsed: elapsed, from: left?.at,
                    due: left?.ready)),
            RightShade = Math.Max(val1: rightAttack ? body : 0, val2: Sweep(elapsed: elapsed, from: right?.at,
                    due: right?.ready)),
            LeftStrike = left,
            RightStrike = right,
            Fight = HudStateFight.Read(hud: hud, elapsed: elapsed, leftAt: left?.at, rightAt: right?.at),
            FoodShade = Sweep(elapsed: elapsed, from: Optional(value: hud, field: "FoodAt"),
                    due: Optional(value: hud, field: "FoodReady")),
            Food = [.. hud.GetProperty(propertyName: nameof(Food)).EnumerateArray().Select(selector: ReadItem)],
            SprintBlock = Text(value: hud, field: "SprintBlock"),
        };
    }

    /// <summary>
    /// Reads the public camp clock header and world time into the clock text, or null while no phase is scheduled or
    /// the header has no stage. The text names no remaining time; only the last stretch of daylight warns.
    /// </summary>
    internal static HudStateClockView? ReadClock(JsonElement? world, FoundationCampCopy copy)
    {
        if (world is not { ValueKind: JsonValueKind.Object } root
                || !root.TryGetProperty(propertyName: "Clock", value: out JsonElement clock)
                || clock.ValueKind != JsonValueKind.Object
                || !clock.TryGetProperty(propertyName: "PhaseEndsAt", value: out JsonElement ends)
                || ends.ValueKind != JsonValueKind.Number
                || !clock.TryGetProperty(propertyName: "Stage", value: out JsonElement shown)
                || shown.ValueKind != JsonValueKind.Number || !shown.TryGetInt32(value: out int stage))
        {
            return null;
        }

        int day = clock.GetProperty(propertyName: "Day").GetInt32();
        bool night = clock.GetProperty(propertyName: "Night").GetBoolean();
        long elapsed = root.GetProperty(propertyName: "Elapsed").GetInt64();
        long remaining = ends.GetInt64() - elapsed;
        bool warning = !night && remaining is > 0 and <= NightWarningMilliseconds;
        string id = night ? "camp.clock.night" : warning ? "campaign.clock.night-close" : "camp.clock.day";
        string text = copy.Format(id: id, arguments: [CampCopyArgument.Integer(name: "day", value: day),
            CampCopyArgument.Integer(name: "stage", value: stage)]);
        return new HudStateClockView(day: day, night: night, stage: stage, warning: warning, text: text);
    }

    /// <summary>
    /// Gets the height of the clock plate for the lines of its text, and the top of the hint below it: each line has
    /// 24 px, and the hint moves down by as much as the plate grows (UA-6).
    /// </summary>
    internal static (int height, int hintTop) ClockPlate(int lines)
    {
        const int Line = 24;
        const int HintGap = 12;
        int height = Line * Math.Max(val1: 1, val2: lines);
        return (height, height + HintGap);
    }

    /// <summary>
    /// Gets the top of the clock plate in the bottom row of a full screen: the row, or as far above it as a taller
    /// plate needs to end 2 px above the edge of the window.
    /// </summary>
    internal static int CoveredClockTop(int rowTop, int plateHeight, int screenHeight)
    {
        const int EdgeGap = 2;
        return Math.Min(val1: rowTop, val2: screenHeight - EdgeGap - plateHeight);
    }

    /// <summary>
    /// Whether a direct child of the run HUD shows in the ordinary layout. A player without a survivor sees only the
    /// clock. The load meter belongs to the layout under a full screen.
    /// </summary>
    internal static bool ShowsPart(bool living, string part)
    {
        return living ? part is not "Load" : part is "ClockBackplate";
    }

    internal static bool ShowsDamage(FoundationHudState? previous, FoundationHudState next)
    {
        return previous is not null && previous.Generation == next.Generation && next.Revision >= previous.Revision
                && StringComparer.Ordinal.Equals(x: previous.Survivor, y: next.Survivor)
                && next.Health > 0 && next.Health < previous.Health && next.FlinchAt.HasValue
                && next.FlinchAt != previous.FlinchAt;
    }

    /// <summary>
    /// Whether the HUD's Open inventory button is a keyboard focus stop. While the camp window or a site panel captures
    /// input (<paramref name="capture"/> names the disable reason) it is not (07-CONTEXT D-38): Godot's Tab order runs
    /// through the whole scene tree and a disabled button keeps its focus mode, so Tab past the panel's last control
    /// would land on the button, whose focus the HUD releases, and keyboard focus would be lost (07-31 Run 5 F55).
    /// Without a panel it is one. In the own inventory the HUD hides the button, so it takes no focus there.
    /// </summary>
    internal static bool OpenFocusStop(bool browsing, string? capture)
    {
        return !browsing || capture is null;
    }

    internal bool QuietEmptyHand(bool left)
    {
        return Ammo == 0 && (left ? Right?.Definition : Left?.Definition) is "IT-07";
    }

    /// <summary>
    /// Gets which hand tiles the notice of a refused attack marks. The attack of one hand marks the tile of that hand
    /// alone, whatever it holds. An attack of the whole body and a draw of the bow name no hand: they mark the hands
    /// that take part in an attack of the whole body, which is the hand with the bow for an archer. A notice about
    /// food, or no notice, marks no hand.
    /// </summary>
    internal (bool left, bool right) RefusedHands(string? kind, string? hand)
    {
        if (kind is not "attack")
        {
            return (false, false);
        }

        return hand switch
        {
            "left" => (true, false),
            "right" => (false, true),
            _ => (LeftAttack, RightAttack),
        };
    }

    /// <summary>
    /// Gets which tiles the notice of a refused request marks: the hands of <see cref="RefusedHands"/>, or the tile of
    /// the shove.
    /// </summary>
    internal (bool left, bool right, bool shove) RefusedTiles(string? kind, string? hand)
    {
        (bool left, bool right) = RefusedHands(kind: kind, hand: hand);
        return (left, right, kind is "shove");
    }

    /// <summary>
    /// Gets the text of the notice of a refused request, or null when it says nothing. <paramref name="text"/> is what
    /// <see cref="BlockedNotice"/> gave for the answer of the host, or empty for a rejected one. The answer does not
    /// tell that the survivor is down or staggers, so then the state of the survivor names the reason.
    /// </summary>
    internal string? Notice(string kind, string text)
    {
        bool waits = text.Length == 0 || StringComparer.Ordinal.Equals(x: text, y: BlockedNotice(kind: kind,
                status: "Cooldown"));
        if (waits && Fight.Fall.HasValue)
        {
            return "Knocked down. Wait until you stand.";
        }

        bool staggers = waits && text.Length > 0 && Fight.Held && kind is "attack" or "shove";
        return staggers ? "Staggered. Wait a moment." : text.Length == 0 ? null : text;
    }

    internal static string? BlockedNotice(string kind, string status)
    {
        return (kind, status) switch
        {
            ("attack", "Cooldown") => "Attack cooling down.",
            ("attack", "InsufficientStamina") => "Not enough stamina to attack.",
            ("attack", "BrokenWeapon") => "Weapon broken. Free that hand or change weapons.",
            ("attack", "HandsBusy" or "IncompatibleHands") => "That hand holds no weapon.",
            ("shove", "Cooldown") => "Shove cooling down.",
            ("shove", "InsufficientStamina") => "Not enough stamina to shove.",
            ("food", "Cooldown") => "Food cooling down.",
            ("food", "StaleFood" or "InvalidFood") => "Food stack unavailable. Assign carried food.",
            ("jump", "Overloaded") => "Too much weight to jump.",
            ("jump", "InsufficientStamina") => "Not enough stamina to jump.",
            ("sprint", "Overloaded") => "Too much weight to sprint.",
            ("sprint", "InsufficientStamina") => "Not enough stamina to sprint.",
            _ => null,
        };
    }

    internal static string Number(decimal value)
    {
        return value.ToString(format: "0.##", provider: CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Gets how much of the time between two moments is left, from 1 to 0. It is 0 without an end, and 1 when only the
    /// end is known and lies ahead.
    /// </summary>
    internal static decimal Sweep(long elapsed, decimal? from, decimal? due)
    {
        if (due is not { } end || end <= elapsed)
        {
            return 0;
        }

        return from is { } start && end > start
                ? Math.Clamp(value: (end - elapsed) / (end - start), min: 0, max: 1) : 1;
    }

    /// <summary>Reads a number that can be null.</summary>
    internal static decimal? Optional(JsonElement value, string field)
    {
        JsonElement result = value.GetProperty(propertyName: field);
        return result.ValueKind == JsonValueKind.Null ? null : result.GetDecimal();
    }

    private static string Band(decimal weight, decimal soft, decimal severe)
    {
        return weight >= severe ? "Overloaded" : weight > soft ? "Heavy" : "Normal";
    }

    /// <summary>Reads the last strike of one hand, "Left" or "Right"; null while the status tells none.</summary>
    private static (decimal at, decimal ready)? Strike(JsonElement hud, string hand)
    {
        return Optional(value: hud, field: hand + "At") is { } at
                && Optional(value: hud, field: hand + "Ready") is { } ready ? (at, ready) : null;
    }

    private static HudStateItem? ReadItem(JsonElement value)
    {
        return value.ValueKind == JsonValueKind.Null ? null : new HudStateItem(
                id: value.GetProperty(propertyName: "Id").GetInt64(), definition: Text(value: value,
                        field: "DefinitionId"), icon: Text(value: value, field: "CanonicalIcon"),
                quantity: value.GetProperty(propertyName: "Quantity").GetInt32(),
                condition: Optional(value: value, field: "Condition"),
                maximum: Optional(value: value, field: "MaximumCondition"));
    }

    private static string Text(JsonElement value, string field)
    {
        return value.GetProperty(propertyName: field).GetString() ?? "";
    }

    private static decimal Take(JsonElement value, string field)
    {
        return value.GetProperty(propertyName: field).GetDecimal();
    }
}
