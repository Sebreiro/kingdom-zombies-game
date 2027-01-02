using System.Text.Json;
using KingdomZombies.Inspection;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Inventory;

/// <summary>
/// Reads the document that says how items look. The inventory and the items on the ground use the same one, and it is
/// no rule of a run. What an item is called and what it does stands in <see cref="InventoryRules"/>.
/// </summary>
internal static class InventoryDocuments
{
    /// <summary>Gets the table that says where the icon of each item is on the icon sheet.</summary>
    internal static JsonElement Icons(MainThreadGateway gateway)
    {
        gateway.RequireThread();
        return DefinitionReader.Read(bytes: InventoryRules.Bytes(rules: RootResources.Rules,
                path: "content/animation/fits-a.json"), expectedId: "fits-a").GetProperty(propertyName: "icons");
    }
}
