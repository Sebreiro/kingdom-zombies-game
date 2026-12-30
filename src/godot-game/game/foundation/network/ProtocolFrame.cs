using System;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Session;

namespace KingdomZombies.Foundation.Network;

/// <summary>
/// Checks the run frame of an envelope against its kind: the frame header, the action and view fields, the
/// scope and the public world part.
/// </summary>
internal static class ProtocolFrame
{
    /// <summary>Checks that a baseline names the run and the entry of the guest, and that no other kind does.</summary>
    internal static bool ValidJoin(FoundationEnvelope envelope)
    {
        return envelope.Kind is "baseline"
                ? JoinedState.Fits(name: envelope.SessionName) && JoinedState.Read(word: envelope.Entry) is not null
                : envelope.SessionName.Length == 0 && envelope.Entry.Length == 0;
    }

    /// <summary>
    /// Checks the frame of an envelope. The content of a "document-part" is left to <see cref="DocumentParts"/>,
    /// because a wrong one must end the join and not only be dropped.
    /// </summary>
    internal static bool ValidRunFrame(FoundationEnvelope envelope, bool identity)
    {
        if (envelope.Game is not { } frame)
        {
            return envelope.Kind is not ("action" or "action-result" or "view-part" or "view-revoke" or "world-part"
                    or "notice" or "document-part");
        }

        if (BadFrame(envelope: envelope, frame: frame))
        {
            return false;
        }

        return envelope.Kind switch
        {
            "action" => ActionOrder(envelope: envelope, frame: frame, identity: identity),
            "action-result" => ResultFrame(envelope: envelope, frame: frame, identity: identity),
            "view-part" => ViewPartFrame(frame: frame, identity: identity),
            "view-revoke" => ViewRevokeFrame(frame: frame, identity: identity),
            "state" or "baseline" => StateFrame(frame: frame),
            "world-part" => ValidPublicPart(frame: frame),
            "notice" => identity && ProtocolNotice.Valid(frame: frame),
            "document-part" => identity,
            _ => false,
        };
    }

    /// <summary>Gets whether a frame names no view and no part of one.</summary>
    internal static bool NoViewScope(FoundationRunFrame frame)
    {
        return frame.Scope.Length == 0 && frame.View == 0 && frame.Token == 0 && frame.Part == 0 && frame.Parts == 0;
    }

    /// <summary>Gets whether a frame names no action and no answer to one.</summary>
    internal static bool NoActionFields(FoundationRunFrame frame)
    {
        return frame.Action.Length == 0 && frame.Status.Length == 0 && frame.Survivor.Length == 0 && !frame.Replayed;
    }

    private static bool BadFrame(FoundationEnvelope envelope, FoundationRunFrame frame)
    {
        return frame.Epoch < 0 || frame.View < 0 || frame.Token < 0 || frame.Part < 0 || frame.Parts < 0
                || frame.Survivor.Length > 128 || frame.Rows.IsDefault
                || frame.Rows.Length > FoundationProtocol.MaximumViewRows
                || frame.Body is { ValueKind: not JsonValueKind.Object }
                || envelope.Label.Length > 0 || envelope.Direction != 0
                || frame.Rows.Any(predicate: row => row.ValueKind != JsonValueKind.Object);
    }

    private static bool ActionOrder(FoundationEnvelope envelope, FoundationRunFrame frame, bool identity)
    {
        return identity && envelope.Sequence > 0 && ValidAction(frame: frame)
                && frame.Status.Length == 0 && !frame.Replayed && NoViewScope(frame: frame);
    }

    private static bool ResultFrame(FoundationEnvelope envelope, FoundationRunFrame frame, bool identity)
    {
        return identity && envelope.Sequence > 0 && frame.Status.Length is >= 1 and <= 32
                && KnownAction(action: frame.Action) && frame.Body is null && frame.Rows.IsEmpty
                && frame.Epoch > 0 && (frame.Action is "respawn" ? frame.Survivor.Length == 0
                        : frame.Survivor.Length > 0) && NoViewScope(frame: frame);
    }

    private static bool ViewPartFrame(FoundationRunFrame frame, bool identity)
    {
        return identity && ValidScope(scope: frame.Scope) && frame.View > 0 && frame.Body is not null
                && frame.Parts is >= 1 and <= FoundationProtocol.MaximumViewParts && frame.Part < frame.Parts
                && NoActionFields(frame: frame) && ProtocolScope.ValidScopeBody(frame: frame);
    }

    private static bool ViewRevokeFrame(FoundationRunFrame frame, bool identity)
    {
        return identity && ValidScope(scope: frame.Scope) && frame.View > 0 && frame.Body is null
                && frame.Rows.IsEmpty && frame.Part == 0 && frame.Parts == 0 && NoActionFields(frame: frame)
                && frame.Epoch == 0 && frame.Token == 0;
    }

    private static bool StateFrame(FoundationRunFrame frame)
    {
        return frame.Body is { } body && frame.Rows.IsEmpty && NoActionFields(frame: frame)
                && NoViewScope(frame: frame) && frame.Epoch == 0 && FoundationProtocol.ValidateWorld(body: body);
    }

    private static bool ValidAction(FoundationRunFrame frame)
    {
        return KnownAction(action: frame.Action) && frame.Epoch > 0 && frame.Rows.IsEmpty
                && frame.Body is { } body && (frame.Action is "respawn"
                        ? frame.Survivor.Length == 0 && !body.EnumerateObject().Any()
                        : frame.Survivor.Length > 0);
    }

    private static bool KnownAction(string action)
    {
        return action is "move" or "attack" or "draw" or "shove" or "bag" or "food" or "select" or "browse" or "close"
                or "drop" or "quick" or "place" or "merge" or "respawn" or "window" or "assign" or "workspace"
                or "nearby-page" or "external-items-page" or "camp-view"
#if DEBUG
                || action is "fixture-portal-attack"
#endif
                || FoundationCampProtocol.ActionKinds.Contains(item: action, equalityComparer: StringComparer.Ordinal);
    }

    private static bool ValidScope(string scope)
    {
        return scope is "status" or "nearby" or "own" or "external" or "camp"
                || FoundationProtocol.WindowScope(scope: scope, external: false)
                || FoundationProtocol.WindowScope(scope: scope, external: true);
    }

    private static bool ValidPublicPart(FoundationRunFrame frame)
    {
        if (frame.Body is not { } header || frame.Epoch != 0 || frame.View != 0 || frame.Token != 0
                || frame.Scope.Length != 0 || !NoActionFields(frame: frame) || frame.Rows.IsEmpty
                || frame.Parts is < 1 or > FoundationPublicWorld.MaximumParts || frame.Part >= frame.Parts)
        {
            return false;
        }

        FoundationProtocol.Shape(value: header, names: ["Elapsed", "OriginX", "Ground", "CampLeft", "CampRight",
            "Clock", "Outcome"]);
        FoundationCampProtocol.ValidateClock(clock: header.GetProperty(propertyName: "Clock"));
        CampaignProtocol.ValidateOutcome(outcome: header.GetProperty(propertyName: "Outcome"));
        foreach (JsonElement row in frame.Rows)
        {
            FoundationProtocol.Shape(value: row, names: ["Collection", "Row"]);
            FoundationProtocol.ValidatePublicRow(collection: FoundationProtocol.Text(value: row, name: "Collection"),
                    row: row.GetProperty(propertyName: "Row"));
        }

        return true;
    }
}
