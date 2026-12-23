using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using KingdomZombies.Foundation.Camp;

namespace KingdomZombies.Foundation.Campaign;

/// <summary>
/// Makes the one content that the strip and the large map show, and places it. It reads only the public rows that both
/// maps may show, so neither a picture nor a report can tell more than the team has explored.
/// </summary>
internal static class MapModel
{
    internal const string Camp = "camp";
    internal const string Border = "border";
    internal const string Tower = "tower";
    internal const string Wall = "wall";
    internal const string Portal = "portal";

    /// <summary>A destroyed portal. It keeps its ID and its place.</summary>
    internal const string Ruin = "ruin";
    internal const string Player = "player";

    /// <summary>The width of a player token, and so the smallest way between two of them.</summary>
    internal const double TokenWidth = 24;

    /// <summary>The two entries of the legend that show a player token.</summary>
    internal const string You = "you";
    internal const string Teammate = "teammate";

    /// <summary>The entry of the legend for the dark ground.</summary>
    internal const string Unexplored = "unexplored";

    /// <summary>
    /// Gets the entries of the legend with their text IDs. They are always the same, so the legend tells nothing about
    /// the places that nobody has seen.
    /// </summary>
    internal static ImmutableArray<(string kind, string text)> Legend { get; } =
    [
        (You, "campaign.map.legend.you"), (Teammate, "campaign.map.legend.teammate"),
        (Camp, "campaign.map.legend.camp"), (Portal, "campaign.map.legend.portal"),
        (Ruin, "campaign.map.legend.ruin"), (Wall, "campaign.map.legend.wall"),
        (Tower, "campaign.map.legend.tower"), (Border, "campaign.map.legend.border"),
        (Unexplored, "campaign.map.legend.unexplored"),
    ];

    /// <summary>
    /// Reads the content of the newest public world. Without a world, and before the host has sent the ground, it is
    /// loading. A span or a border that cannot be drawn makes the whole map unavailable. A single marker that cannot be
    /// drawn is left out.
    /// </summary>
    internal static MapContent Read(CampaignViewFrame frame)
    {
        CampaignWorld world = frame.World;
        if (!world.Exists || world.Explored is not { } spans)
        {
            return new MapContent();
        }

        if (world.Borders is not { } borders || !double.IsFinite(d: borders.left) || !double.IsFinite(d: borders.right)
                || spans.Any(predicate: span => !double.IsFinite(d: span.from) || !double.IsFinite(d: span.to)
                        || span.to < span.from))
        {
            return new MapContent { State = MapState.Unavailable };
        }

        IEnumerable<MapMarker> markers =
        [
            new MapMarker { Kind = Border, Id = "border-left", X = borders.left },
            new MapMarker { Kind = Border, Id = "border-right", X = borders.right },
            new MapMarker { Kind = Camp, Id = Camp },
            .. Defenses(world: world, kind: nameof(Tower), marker: Tower),
            .. Defenses(world: world, kind: nameof(Wall), marker: Wall),
            .. world.Portals.Where(predicate: portal => Address(portal: portal.Id) is not null)
                    .Select(selector: portal => new MapMarker
                    {
                        Kind = portal.DestroyedAt is null ? Portal : Ruin,
                        Id = portal.Id,
                        X = portal.X,
                    }),
        ];
        return new MapContent
        {
            State = MapState.Ready,
            Spans = spans,
            Markers =
            [
                .. markers.Where(predicate: marker => OnAxis(x: marker.X) && (marker.Kind is Border or Camp
                        || spans.Any(predicate: span => marker.X >= span.from && marker.X <= span.to))),
                .. Players(world: world),
            ],
        };
    }

    /// <summary>Gets the screen X of a place in units on the strip.</summary>
    internal static double Strip(double units)
    {
        return 640 + (PixelsPerUnit * units);
    }

    /// <summary>
    /// Gets the X of a place in units inside the frame of the large map. The strip begins at the same screen X as that
    /// frame, so this is also the X inside the strip.
    /// </summary>
    internal static double Window(double units)
    {
        return 616 + (PixelsPerUnit * units);
    }

    /// <summary>
    /// Whether the strip shows. It belongs to the HUD, so an open inventory, an open camp window and the defeat screen
    /// hide it (U-49). Nothing else does.
    /// </summary>
    internal static bool ShowsStrip(bool inventory, bool camp, bool defeated)
    {
        return !inventory && !camp && !defeated;
    }

    /// <summary>
    /// Places the player tokens between two edges on the screen. Tokens that would overlap stand side by side in the
    /// order of the player numbers, around the mean of their true places. The own token comes last, so it lies over
    /// the others.
    /// </summary>
    internal static ImmutableArray<MapToken> Tokens(ImmutableArray<MapMarker> players, double left, double right)
    {
        List<ImmutableArray<MapMarker>> groups = [.. players.OrderBy(keySelector: player => player.X)
                .Select(selector: player => ImmutableArray.Create(item: player))];
        int at = 0;
        while (at + 1 < groups.Count)
        {
            if (First(group: groups[index: at + 1]) - First(group: groups[index: at])
                    < groups[index: at].Length * TokenWidth)
            {
                groups[index: at] = groups[index: at].AddRange(items: groups[index: at + 1]);
                groups.RemoveAt(index: at + 1);
                at = 0;
            }
            else
            {
                at++;
            }
        }

        return [.. groups.SelectMany(selector: group => group.OrderBy(keySelector: player => player.Slot)
                .Select(selector: (player, index) => new MapToken
                {
                    Slot = player.Slot,
                    Own = player.Own,
                    Center = First(group: group) + (index * TokenWidth),
                    Tick = Strip(units: player.X / SubunitsPerUnit),
                })).OrderBy(keySelector: token => token.Own)];

        double First(ImmutableArray<MapMarker> group)
        {
            double way = (group.Length - 1) * TokenWidth;
            double mean = group.Average(selector: player => Strip(units: player.X / SubunitsPerUnit));
            return Math.Max(val1: left + (TokenWidth / 2),
                    val2: Math.Min(val1: right - (TokenWidth / 2) - way, val2: mean - (way / 2)));
        }
    }

    /// <summary>
    /// Gets the players of the large map in the order of their numbers. Each has a row of its own, so nobody moves
    /// aside.
    /// </summary>
    internal static ImmutableArray<MapMarker> Lanes(MapContent content)
    {
        return [.. content.Markers.Where(predicate: marker => marker.Kind is Player)
                .OrderBy(keySelector: marker => marker.Slot)];
    }

    /// <summary>
    /// Gets the X of a name beside a token: right of it, or left of it when the name would leave the frame.
    /// </summary>
    internal static double NameLeft(double tokenX, double width)
    {
        const double Gap = (TokenWidth / 2) + 8;
        double right = tokenX + Gap;
        return right + width <= NameEdge ? right : tokenX - Gap - width;
    }

    /// <summary>
    /// Leaves out of a content what needs no new text: the ground, the defenses, the places of the players and whether
    /// a portal is destroyed. Two contents with equal rows have the same labels.
    /// </summary>
    internal static MapContent Rows(MapContent content)
    {
        return content with
        {
            Spans = [],
            Markers = [.. content.Markers.Where(predicate: marker => marker.Kind is Portal or Ruin or Player)
                    .Select(selector: marker => marker.Kind is Player ? marker with { X = 0 }
                            : marker with { Kind = Portal })],
        };
    }

    /// <summary>Gets the text ID of the line below the legend.</summary>
    internal static string Note(MapContent content)
    {
        return content.State switch
        {
            MapState.Ready => "campaign.map.note",
            MapState.Loading => "campaign.map.loading",
            _ => "campaign.map.unavailable",
        };
    }

    /// <summary>Gets the name of a portal, for example "Portal 2 (left)", from the side and the number in its ID.
    /// </summary>
    internal static string PortalName(FoundationCampCopy copy, string portal)
    {
        return Address(portal: portal) is not { } known ? "" : copy.Format(id: "campaign.portal.name", arguments:
        [
            CampCopyArgument.Integer(name: "number", value: known.number),
            CampCopyArgument.Label(name: "side", value: copy.Text(id: known.side is "left" ? "camp.side.left"
                    : "camp.side.right")),
        ]);
    }

    /// <summary>Gets the text beside the token of a player on the large map.</summary>
    internal static string LaneName(FoundationCampCopy copy, MapMarker player)
    {
        var slot = CampCopyArgument.Integer(name: "slot", value: player.Slot);
        return player.Own ? copy.Format(id: "campaign.map.you", arguments: [slot])
                : copy.Format(id: "campaign.map.player", arguments:
                        [slot, CampCopyArgument.Label(name: "name", value: player.Name)]);
    }

    /// <summary>
    /// Gets the report of the maps from the drawn content. It has no name of a player, and while the large map is
    /// closed it still says what the strip shows.
    /// </summary>
    internal static MapReport Report(MapContent content, bool open)
    {
        return new MapReport
        {
            Open = open,
            Explored = [.. content.Spans.SelectMany(selector: span => new[] { span.from, span.to })],
            Markers = [.. content.Markers.Select(selector: marker => new MapMarkerReport
            {
                Kind = marker.Kind,
                Id = marker.Id,
                X = marker.X,
            })],
        };
    }

    private const double SubunitsPerUnit = 1000;
    private const double PixelsPerUnit = 1.9;

    /// <summary>How far the axis reaches to each side, in units.</summary>
    private const double HalfAxis = 320;
    private const int MostPlayers = 4;

    /// <summary>The right end of the names inside the frame of the large map.</summary>
    private const double NameEdge = 1224;

    /// <summary>Gets the finished walls or towers.</summary>
    private static IEnumerable<MapMarker> Defenses(CampaignWorld world, string kind, string marker)
    {
        return world.Sites.Where(predicate: site => Same(left: site.Kind, right: kind)
                && site.State is "Completed" && site.Id.Length > 0)
                .Select(selector: site => new MapMarker { Kind = marker, Id = site.Id, X = site.X });
    }

    private static IEnumerable<MapMarker> Players(CampaignWorld world)
    {
        return world.Players.Where(predicate: player => player.Slot is >= 1 and <= MostPlayers && OnAxis(x: player.X))
                .DistinctBy(keySelector: player => player.Slot).OrderBy(keySelector: player => player.Slot)
                .Select(selector: player => new MapMarker
                {
                    Kind = Player,
                    Id = "player-" + player.Slot.ToString(provider: CultureInfo.InvariantCulture),
                    X = player.X,
                    Slot = player.Slot,
                    Name = player.Name,
                    Own = player.Own,
                });
    }

    /// <summary>Gets the side and the number in the ID of a portal, or null for an ID of another form.</summary>
    private static (string side, int number)? Address(string portal)
    {
        return portal.Split(separator: '.') is [("left" or "right") and string side, "portal", string digits]
                && int.TryParse(s: digits, style: NumberStyles.None, provider: CultureInfo.InvariantCulture,
                        result: out int number) && number > 0 ? (side, number) : null;
    }

    /// <summary>Whether a place is on the axis. A value that is not finite never is.</summary>
    private static bool OnAxis(double x)
    {
        return Math.Abs(value: x) <= HalfAxis * SubunitsPerUnit;
    }

    private static bool Same(string left, string right)
    {
        return StringComparer.Ordinal.Equals(x: left, y: right);
    }
}
