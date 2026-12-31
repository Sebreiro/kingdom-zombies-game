using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Session;

namespace KingdomZombies.Foundation.Automation;

/// <summary>
/// The rule files that count now, read the way the screens read them. They are read only when a record is written.
/// </summary>
internal sealed record RulesObservation
{
    /// <summary><paramref name="facts"/> gives the numbers of the items as a screen gets them.</summary>
    internal RulesObservation(RuleSource rules, Func<InventoryItemFacts> facts)
    {
        _rules = rules;
        _facts = facts;
    }

    /// <summary>Gets a number that rises whenever other files count.</summary>
    [JsonInclude]
    internal int Version => _rules.Version;

    /// <summary>
    /// Gets the damage of the club as the details of the item count it, or null when the file of this computer is
    /// broken.
    /// </summary>
    [JsonInclude]
    internal string? Club
    {
        get
        {
            try
            {
                return _facts().Of(definition: "IT-04").FirstOrDefault() is { } damage ? "Damage " + damage.Value
                        : null;
            }
            catch (Exception error) when (error is InvalidDataException or JsonException)
            {
                return null;
            }
        }
    }

    private readonly RuleSource _rules;
    private readonly Func<InventoryItemFacts> _facts;
}
