using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Camp.Sites;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.World;
using static KingdomZombies.Core.Camp.Guards.RunCampGuards;

namespace KingdomZombies.Core.Camp.Guards;

/// <summary>
/// Derives where the camp guards stand and shoot from: the authored-pixel scale of DT-10 frames and DT-11 sockets,
/// the guard mounts of every structure that fields archers, and the release point of a mount's arrow.
/// </summary>
internal static class GuardGeometry
{
    /// <summary>
    /// Authored art pixels per world unit: the <c>pixelsPerUnit</c> of world/map.json, equal to 07-08's
    /// FoundationSpectator.PixelsPerUnit divided by its AuthoredArtScale; the Tier-1 pin keeps them equal (C-07).
    /// </summary>
    internal const long AuthoredPixelsPerUnit = 8;

    /// <summary>World subunits per authored art pixel (125), used to convert DT-10 frames and DT-11 sockets.</summary>
    internal const long SubunitsPerAuthoredPixel = RunWorld.SubunitsPerUnit / AuthoredPixelsPerUnit;

    /// <summary>
    /// Lists the guard mounts of every structure that fields archers, in ordinal slot ID order: each socket of a
    /// tower whose same-ID Defense row is Completed and Living and whose completed tier is 1 to 3, and each DT-11
    /// attachment of a Main structure whose completed tier reaches the configured main tier and whose Defense row is
    /// Completed and Living.
    /// </summary>
    internal static ImmutableArray<GuardMount> Mounts(CampSitesState sites, RunWorld world, RunDefinitions definitions)
    {
        ArgumentNullException.ThrowIfNull(argument: sites);
        ArgumentNullException.ThrowIfNull(argument: world);
        ArgumentNullException.ThrowIfNull(argument: definitions);
        var mounts = new List<GuardMount>();
        foreach (CampStructure structure in sites.Structures)
        {
            if (!Standing(world: world, id: structure.Id))
            {
                continue;
            }

            if (structure.Kind == SiteKind.Tower
                    && structure.CompletedTier is >= 1 and <= RunCampSites.HighestTier)
            {
                mounts.AddRange(collection: TowerMounts(structure: structure, definitions: definitions));
            }
            else if (structure.Kind == SiteKind.Main
                    && structure.CompletedTier >= definitions.Camp.Guards.MainAttachments.CompletedMainTier)
            {
                mounts.AddRange(collection: MainMounts(structure: structure, definitions: definitions));
            }
        }

        return [.. mounts.OrderBy(keySelector: mount => mount.SlotId, comparer: StringComparer.Ordinal)];
    }

    /// <summary>
    /// Gets the release point of a mount's arrow (specification 17.4): the archer's feet raised by the release height
    /// of every character (<see cref="RunProjectiles.ReleaseHeightSubunits"/>), because an archer is drawn as one.
    /// </summary>
    internal static (decimal x, decimal y) Release(GuardMount mount, RunWorld world)
    {
        ArgumentNullException.ThrowIfNull(argument: mount);
        ArgumentNullException.ThrowIfNull(argument: world);
        return (mount.PostX + mount.BodyX, world.Origin.Y + world.GroundContactSubunits + mount.FeetY
                + RunProjectiles.ReleaseHeightSubunits);
    }

    private static bool Standing(RunWorld world, string id)
    {
        return RunCampSites.DefenseOf(world: world, id: id) is { Completed: true, Living: true };
    }

    private static IEnumerable<GuardMount> TowerMounts(CampStructure structure, RunDefinitions definitions)
    {
        StructureTier tier = RunCampSites.TierOf(definitions: definitions,
                kind: SiteKind.Tower, tier: structure.CompletedTier);
        GuardSettings guards = definitions.Camp.Guards;
        (decimal x, decimal y) anchor = Anchor(tier: tier);
        GuardProfile profile = guards.Profile(tier: structure.CompletedTier);
        return guards.Sockets[tier.Id].Select(selector: socket => Place(
                slotId: SlotId(structureId: structure.Id, socketId: socket.Id), structureId: structure.Id,
                postX: structure.X, anchor: anchor, socket: socket, profile: profile));
    }

    /// <summary>
    /// Places the completed main building's DT-11 attachments (C-07 attachment half). Each attachment is a platform
    /// of the profile-tier tower frame at its authored position; the main frame's centre is the mean of the platform
    /// anchors (the positions sit symmetrically around it), so each post lies at the main x plus the anchor offset
    /// from that centre. The archer comes from the platform tier's first socket, measured from the platform anchor.
    /// Attachments have no Defense row and share the main building's health.
    /// </summary>
    private static IEnumerable<GuardMount> MainMounts(CampStructure structure, RunDefinitions definitions)
    {
        GuardSettings guards = definitions.Camp.Guards;
        MainAttachments attached = guards.MainAttachments;
        StructureTier platform = definitions.Camp.Structures.Tier(
                kind: StructureKind.Tower, tier: attached.ProfileTier);
        (decimal x, decimal y) anchor = Anchor(tier: platform);
        GuardSocket socket = guards.Sockets[platform.Id][0];
        GuardProfile profile = guards.Profile(tier: attached.ProfileTier);
        decimal centre = attached.Attachments.Sum(selector: item => item.PositionPixels.X + anchor.x)
                / attached.Attachments.Length;
        return attached.Attachments.OrderBy(keySelector: item => item.Id, comparer: StringComparer.Ordinal)
                .Select(selector: item => Place(slotId: SlotId(structureId: structure.Id, socketId: item.Id),
                        structureId: structure.Id,
                        postX: structure.X + (item.PositionPixels.X + anchor.x - centre) * SubunitsPerAuthoredPixel,
                        anchor: anchor, socket: socket, profile: profile));
    }

    /// <summary>
    /// Gets the frame anchor of a tower tier in authored pixels: the bottom-centre of its DT-10 collision rect,
    /// which stands on the structure's ground point.
    /// </summary>
    private static (decimal x, decimal y) Anchor(StructureTier tier)
    {
        PixelRect body = tier.CollisionPixels
                ?? throw new InvalidDataException(message: "RUN_CAMP_GUARD_FRAME");
        return (body.X + (decimal)body.Width / 2, body.Y + body.Height);
    }

    /// <summary>
    /// Converts one DT-11 socket measured from the frame anchor into world subunits: the socket is where the archer's
    /// feet stand. Authored y grows downward and Core y upward, so their height is the anchor y minus the socket y.
    /// </summary>
    private static GuardMount Place(string slotId, string structureId, decimal postX, (decimal x, decimal y) anchor,
            GuardSocket socket, GuardProfile profile)
    {
        return new GuardMount(slotId: slotId, structureId: structureId, postX: postX,
                bodyX: (socket.PositionPixels.X - anchor.x) * SubunitsPerAuthoredPixel,
                feetY: (anchor.y - socket.PositionPixels.Y) * SubunitsPerAuthoredPixel, profile: profile);
    }
}
