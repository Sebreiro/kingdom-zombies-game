using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.World;

/// <summary>
/// Finds what an archer that no player drives is about to shoot at, so that its bow is up and drawn before the arrow
/// leaves. The host shoots without a public draw: at a zombie near the archer, or at the animal of a hunter that has
/// reached its stance.
/// </summary>
internal static class ArcherSight
{
    /// <summary>Gets the point such an archer looks at, on the start of the arc that its arrow takes.</summary>
    internal static (double x, double y)? For(EquipmentProjectionSubject archer, EquipmentProjectionFrame frame,
            IReadOnlyDictionary<string, (double x, double y)> prey)
    {
        if (archer.Crowned || archer.Hostile || !FoundationEquipmentProjection.HasBow(subject: archer)
                || !FoundationEquipmentProjection.CanDraw(subject: archer))
        {
            return null;
        }

        (double x, double y)? target = null;
        double nearest = DangerSubunits;
        foreach (EquipmentProjectionSubject other in frame.Actors)
        {
            double distance = Math.Abs(value: other.At.x - archer.At.x);
            if (other.Hostile && distance <= nearest)
            {
                nearest = distance;
                target = (other.At.x, other.At.y + CentreSubunits);
            }
        }

        if (target is null && prey.TryGetValue(key: archer.Id, value: out (double x, double y) animal)
                && Math.Abs(value: animal.x - archer.At.x) <= StanceSubunits)
        {
            target = animal;
        }

        return target is { } point
                ? ArrowPath.Sight(release: ArrowPath.Release(feet: archer.At), target: point) : null;
    }

    /// <summary>Gets the living animal of each hunter of a public world with camp rows.</summary>
    internal static ImmutableDictionary<string, (double x, double y)> Prey(JsonElement world)
    {
        if (!world.TryGetProperty(propertyName: "People", value: out JsonElement people)
                || !world.TryGetProperty(propertyName: "Wildlife", value: out JsonElement animals))
        {
            return [];
        }

        double height = world.GetProperty(propertyName: "Ground").GetDouble() + AnimalSubunits;
        var places = animals.EnumerateArray().ToDictionary(
                keySelector: row => row.GetProperty(propertyName: "Id").GetString() ?? "",
                elementSelector: row => (x: row.GetProperty(propertyName: "X").GetDouble(), y: height),
                comparer: StringComparer.Ordinal);
        return people.EnumerateArray().Where(predicate: row => row.GetProperty(propertyName: "Activity")
                .GetString() is "Hunting" && places.ContainsKey(key: row.GetProperty(propertyName: "TargetId")
                        .GetString() ?? "")).ToImmutableDictionary(
                                keySelector: row => row.GetProperty(propertyName: "Id").GetString() ?? "",
                                elementSelector: row => places[row.GetProperty(propertyName: "TargetId").GetString()
                                        ?? ""], keyComparer: StringComparer.Ordinal);
    }

    /// <summary>The distance at which a hostile alarms a survivor.</summary>
    private const double DangerSubunits = 12_000;

    /// <summary>The far end of a hunter's shooting window.</summary>
    private const double StanceSubunits = 15_000;

    /// <summary>The height a survivor aims at: the middle of a body.</summary>
    private const double CentreSubunits = 1000;

    /// <summary>About the middle of an animal.</summary>
    private const double AnimalSubunits = 500;
}
