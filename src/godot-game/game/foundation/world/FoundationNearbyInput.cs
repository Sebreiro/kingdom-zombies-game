using System;
using System.Text.Json;
using KingdomZombies.Foundation.Session;

namespace KingdomZombies.Foundation.World;

/// <summary>
/// Turns a press into a request about what the controlled survivor has at hand: the one target nearby or the food of a
/// quick slot. It reads only views of the survivor's present control.
/// </summary>
internal sealed class FoundationNearbyInput
{
    internal FoundationNearbyInput(Func<FoundationCoordinator?> coordinator)
    {
        _coordinator = coordinator;
    }

    /// <summary>Gets or sets the newest views of the session, or null without a world.</summary>
    internal FoundationRunReadback? Readback { get; set; }

    /// <summary>Selects the target nearby if there is exactly one.</summary>
    internal void Select(long? epoch)
    {
        if (View(scope: "nearby", epoch: epoch) is not { } view || view.Rows.Length != 1
                || view.Header.GetProperty(propertyName: "Count").GetInt32() != 1)
        {
            return;
        }

        JsonElement target = view.Rows[0];
        _ = _coordinator()?.SubmitRunAction(kind: "select", request: JsonSerializer.SerializeToElement(value: new
        {
            TargetKind = target.GetProperty(propertyName: "Kind").GetString(),
            TargetId = target.GetProperty(propertyName: "Id").GetString(),
        }));
    }

    /// <summary>Eats from a quick slot, or says that it is empty.</summary>
    internal void UseFood(long? epoch, int slot)
    {
        if (View(scope: "own", epoch: epoch) is not { } own)
        {
            return;
        }

        foreach (JsonElement row in own.Header.GetProperty(propertyName: "Quick").EnumerateArray())
        {
            if (row.GetProperty(propertyName: "Slot").GetInt32() != slot
                    || row.GetProperty(propertyName: "Stamp").GetString() is not { } stamp)
            {
                continue;
            }

            _ = _coordinator()?.SubmitRunAction(kind: "food", request: JsonSerializer.SerializeToElement(value: new
            {
                Item = new { Id = row.GetProperty(propertyName: "ItemId").GetInt64(), Stamp = stamp },
                QuickSlot = slot,
            }));
            return;
        }

        _coordinator()?.MissingQuickFood();
    }

    private readonly Func<FoundationCoordinator?> _coordinator;

    private FoundationRunView? View(string scope, long? epoch)
    {
        return Readback?.Views.TryGetValue(key: scope, value: out FoundationRunView? view) == true
                && view.Epoch == epoch ? view : null;
    }
}
