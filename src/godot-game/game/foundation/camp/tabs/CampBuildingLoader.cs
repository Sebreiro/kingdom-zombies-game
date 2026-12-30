using System.IO;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Proofs;

namespace KingdomZombies.Foundation.Camp.Tabs;

/// <summary>
/// Gets the building facts by the rules that count now, on the main thread. The file is parsed once for each set of
/// rules.
/// </summary>
internal static class CampBuildingLoader
{
    internal static CampBuildingFacts Load(MainThreadGateway gateway)
    {
        gateway.RequireThread();
        return _facts.Value;
    }

    private static readonly RuleCache<CampBuildingFacts> _facts = new(source: RootResources.Rules, build: Parse);

    private static CampBuildingFacts Parse()
    {
        return RootResources.Rules.Read(path: CampBuildingFacts.Path)
                is { Length: > 0 and <= CampBuildingFacts.MaximumBytes } bytes
                ? CampBuildingFacts.Parse(document: bytes)
                : throw new InvalidDataException(message: CampBuildingFacts.Code + " size " + CampBuildingFacts.Path);
    }
}
