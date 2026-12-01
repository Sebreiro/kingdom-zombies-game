using System;
using System.Collections.Immutable;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace KingdomZombies.Core;

/// <summary>Routes each camp command kind to its owning handler through the receipt-fenced session commit.</summary>
internal static partial class RunCampActions
{
    /// <summary>Submits one camp command; the wire dispatcher calls this entry.</summary>
    internal static (RunCamp.Status status, bool replayed) Submit(FoundationSession session,
            RunItemActions.Controller controller, long sequence, string kind, JsonElement request)
    {
        if (request.ValueKind != JsonValueKind.Object)
        {
            return (RunCamp.Status.InvalidAction, false);
        }

        return session.ApplyCampAction(controller: controller, sequence: sequence, kind: kind,
                prepare: (current, actor) => Dispatch(current: current, actor: actor, kind: kind, request: request));
    }

    internal static ImmutableArray<Eligibility> Eligibilities(FoundationSession.RunPublication root,
            RunPopulation.Survivor actor)
    {
        return
        [
            .. EconomyEligibility(root: root, actor: actor), .. BuildEligibility(root: root, actor: actor),
            .. ClearEligibility(root: root, actor: actor),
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

    private static RunCamp.Prepared Dispatch(FoundationSession.RunPublication current, RunPopulation.Survivor actor,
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
            _ => new RunCamp.Prepared(status: RunCamp.Status.InvalidAction, candidate: null),
        };
    }

    private static Eligibility Unavailable(string kind)
    {
        return new Eligibility(kind: kind, targetId: null, price: null, status: RunCamp.Status.Unavailable);
    }

    private static RunCamp.Prepared NotImplemented(FoundationSession.RunPublication current,
            RunPopulation.Survivor actor, JsonElement request)
    {
        ArgumentNullException.ThrowIfNull(argument: current);
        ArgumentNullException.ThrowIfNull(argument: actor);
        _ = request.ValueKind;
        return new RunCamp.Prepared(status: RunCamp.Status.Unavailable, candidate: null);
    }

    internal sealed record Eligibility
    {
        internal Eligibility(string kind, string? targetId, int? price, RunCamp.Status status)
        {
            Kind = kind;
            TargetId = targetId;
            Price = price;
            Status = status;
        }

        internal string Kind { get; }
        internal string? TargetId { get; }
        internal int? Price { get; }
        internal RunCamp.Status Status { get; }
    }
}
