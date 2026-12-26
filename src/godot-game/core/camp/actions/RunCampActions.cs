using System.Collections.Immutable;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using KingdomZombies.Core.Campaign.Army;
using KingdomZombies.Core.Inventory;
using KingdomZombies.Core.Population;
using KingdomZombies.Core.Session;
using static KingdomZombies.Core.Camp.Actions.CampBuildActions;
using static KingdomZombies.Core.Camp.Actions.CampClearActions;
using static KingdomZombies.Core.Camp.Actions.CampEconomyActions;
using static KingdomZombies.Core.Camp.Actions.CampWorkActions;

namespace KingdomZombies.Core.Camp.Actions;

/// <summary>Routes each camp command kind to its owning handler through the receipt-fenced session commit.</summary>
internal static class RunCampActions
{
    /// <summary>Submits one camp command; the wire dispatcher calls this entry.</summary>
    internal static (CampActionStatus status, bool replayed) Submit(FoundationSession session,
            ItemActionController controller, long sequence, string kind, JsonElement request)
    {
        if (request.ValueKind != JsonValueKind.Object)
        {
            return (CampActionStatus.InvalidAction, false);
        }

        return session.ApplyCampAction(controller: controller, sequence: sequence, kind: kind,
                prepare: (current, actor) => Dispatch(current: current, actor: actor, kind: kind, request: request));
    }

    internal static ImmutableArray<CampActionEligibility> Eligibilities(RunPublication root,
            RunSurvivor actor)
    {
        return
        [
            .. EconomyEligibility(root: root, actor: actor), .. BuildEligibility(root: root, actor: actor),
            .. ClearEligibility(root: root, actor: actor), .. WorkEligibility(root: root, actor: actor),
            .. RallyActions.Eligibility(root: root, actor: actor),
        ];
    }

    /// <summary>Reads one strict request record for an owner handler.</summary>
    internal static T Parse<T>(JsonElement request)
            where T : class
    {
        return request.Deserialize<T>(options: _strict) ?? throw new InvalidDataException(message: "RUN_CAMP_REQUEST");
    }

    private static readonly JsonSerializerOptions _strict = new()
    {
        AllowDuplicateProperties = false,
        RespectNullableAnnotations = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    };

    private static PreparedCampAction Dispatch(RunPublication current, RunSurvivor actor,
            string kind, JsonElement request)
    {
        return kind switch
        {
            "camp-recruit" => Recruit(current: current, actor: actor, request: request),
            "camp-role" => ChangeRole(current: current, actor: actor, request: request),
            "camp-sell" => Sell(current: current, actor: actor, request: request),
            "camp-build" => Build(current: current, actor: actor, request: request),
            "camp-upgrade" => Upgrade(current: current, actor: actor, request: request),
            "camp-repair" => Repair(current: current, actor: actor, request: request),
            "camp-rebuild" => Rebuild(current: current, actor: actor, request: request),
            "camp-clear" => Clear(current: current, actor: actor, request: request),
            "camp-bell" => Bell(current: current, actor: actor, request: request),
            "camp-craft" => Craft(current: current, actor: actor, request: request),
            "camp-uncraft" => Uncraft(current: current, actor: actor, request: request),
            "camp-assault" => RallyActions.Assault(current: current, actor: actor, request: request),
            "camp-recall" => RallyActions.Recall(current: current, actor: actor, request: request),
            _ => new PreparedCampAction(status: CampActionStatus.InvalidAction, candidate: null),
        };
    }
}
