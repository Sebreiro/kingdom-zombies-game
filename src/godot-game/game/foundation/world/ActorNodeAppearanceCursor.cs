using System.Text.Json;
using System.Threading;
using KingdomZombies.Foundation.Inventory;

namespace KingdomZombies.Foundation.World;

internal sealed class ActorNodeAppearanceCursor
{
    internal EquipmentProjectionFrame? Current => _current;

    internal bool Install(long revision, JsonElement world)
    {
        lock (_gate)
        {
            if (revision < 0 || revision <= (_current?.Revision ?? -1))
            {
                return false;
            }

            EquipmentProjectionFrame candidate = FoundationEquipmentProjection.Read(
                    revision: revision, world: world);
            if (candidate.Elapsed < (_current?.Elapsed ?? 0))
            {
                return false;
            }

            _current = candidate;
            return true;
        }
    }

    private readonly Lock _gate = new();
    private volatile EquipmentProjectionFrame? _current;
}
