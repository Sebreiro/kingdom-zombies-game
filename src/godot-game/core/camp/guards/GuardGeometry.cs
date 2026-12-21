using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using KingdomZombies.Core.Camp.Definitions;
using KingdomZombies.Core.Camp.Sites;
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
    /// Authored art pixels per world unit: the DT-09 <c>pixelsPerUnit</c>, equal to 07-08's
    /// FoundationSpectator.PixelsPerUnit divided by its AuthoredArtScale; the Tier-1 pin keeps them equal (C-07).
    /// </summary>
    internal const long AuthoredPixelsPerUnit = 8;

    /// <summary>World subunits per authored art pixel (125), used to convert DT-10 frames and DT-11 sockets.</summary>
    internal const long SubunitsPerAuthoredPixel = RunWorld.SubunitsPerUnit / AuthoredPixelsPerUnit;

    /// <summary>
    /// The drawn size of a camp archer against its authored guard frames (specification 17.3). The DT-11 projectile
    /// origin is the shoulder-and-bow offset of an archer at authored size, so a release uses it at this factor and
    /// leaves from the bow of the archer as drawn (the presentation's CampArtScale.Archer).
    /// </summary>
    internal const decimal DrawnArcherScale = 0.75m;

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
    /// Gets the release point of a mount's arrow toward a target x: the post plus the body offset, moved by the
    /// release reach toward the target (or along the socket facing when the target is level with the post), at the
    /// release height above the ground.
    /// </summary>
    internal static (decimal x, decimal y) Release(GuardMount mount, RunWorld world, decimal targetX)
    {
        ArgumentNullException.ThrowIfNull(argument: mount);
        ArgumentNullException.ThrowIfNull(argument: world);
        int direction = targetX == mount.PostX ? mount.Facing : Math.Sign(value: targetX - mount.PostX);
        return (mount.PostX + mount.BodyX + direction * mount.ReleaseReach,
                world.Origin.Y + world.GroundContactSubunits + mount.ReleaseY);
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
    /// Converts one DT-11 socket measured from the frame anchor into world subunits; authored y grows downward and
    /// Core y upward, so the release height is the anchor y minus the socket y and the projectile-origin y. The
    /// projectile origin, and so the release reach, is taken at <see cref="DrawnArcherScale"/>.
    /// </summary>
    private static GuardMount Place(string slotId, string structureId, decimal postX, (decimal x, decimal y) anchor,
            GuardSocket socket, GuardProfile profile)
    {
        return new GuardMount(slotId: slotId, structureId: structureId, postX: postX,
                bodyX: (socket.PositionPixels.X - anchor.x) * SubunitsPerAuthoredPixel,
                releaseY: (anchor.y - socket.PositionPixels.Y - (socket.ProjectileOriginPixels.Y * DrawnArcherScale))
                        * SubunitsPerAuthoredPixel,
                releaseReach: socket.ProjectileOriginPixels.X * DrawnArcherScale * SubunitsPerAuthoredPixel,
                facing: socket.Facing, profile: profile);
    }
}
