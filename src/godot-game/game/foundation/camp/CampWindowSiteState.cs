using System;
using System.Collections.Immutable;
using System.Linq;
using KingdomZombies.Foundation.Campaign;

namespace KingdomZombies.Foundation.Camp;

/// <summary>
/// The camp window's site panel state: the sites in reach for the current control epoch, the site the open panel
/// shows, its list and pending flags, and the epoch the panel opened in. The model reads it through its own members,
/// and the site flow changes it through <see cref="FoundationCampInteraction.SiteState"/>.
/// </summary>
internal sealed class CampWindowSiteState
{
    internal CampWindowSiteState(FoundationCampInteraction owner)
    {
        _owner = owner;
    }

    /// <summary>Gets the sites in reach for the current control epoch, nearest first (empty without it).</summary>
    internal ImmutableArray<string> Sites { get; set; } = [];

    /// <summary>Gets the site the open site panel shows, or null while the panel is closed.</summary>
    internal string? Site { get; private set; }

    /// <summary>Gets whether the site panel's in-reach site list is open.</summary>
    internal bool SiteList { get; private set; }

    /// <summary>Gets whether the open site panel waits for the current epoch's camp scope (UIC-04).</summary>
    internal bool SitePending { get; private set; }

    /// <summary>
    /// Stores the in-reach list and returns how an open site panel must close (AC-41): another epoch, epoch 0 or a
    /// lost connection closes silently; an absent scope keeps it pending; a cleared clearing closes silently; the
    /// site leaving the list closes with access lost. Only the list, the epoch and the connection are inputs, so
    /// nonlethal damage never closes the panel.
    /// </summary>
    internal CampWindowClosing ObserveSites(ImmutableArray<string>? sites, bool cleared, long epoch, bool connected)
    {
        Sites = connected && sites is { } list ? list : [];
        if (Site is null)
        {
            SitePending = false;
            return CampWindowClosing.None;
        }

        if (!connected || epoch <= 0 || epoch != _siteEpoch)
        {
            return CampWindowClosing.Silent;
        }

        SitePending = sites is null;
        if (SitePending)
        {
            return CampWindowClosing.None;
        }

        return cleared ? CampWindowClosing.Silent : Sites.Contains(item: Site, equalityComparer: StringComparer.Ordinal)
                ? CampWindowClosing.None : CampWindowClosing.AccessLost;
    }

    /// <summary>
    /// Opens the site panel on the chosen site, or on the nearest one in reach without a choice; false when it is out
    /// of reach or the window is open.
    /// </summary>
    internal bool ShowSite(long epoch)
    {
        string? site = _owner.Aim is { Kind: TargetKind.Site } aim ? aim.Id : Sites.FirstOrDefault();
        if (site is null || !Sites.Contains(item: site, equalityComparer: StringComparer.Ordinal) || _owner.Open
                || epoch <= 0)
        {
            return false;
        }

        Site = site;
        SiteList = false;
        SitePending = false;
        _siteEpoch = epoch;
        return true;
    }

    /// <summary>Switches the open site panel to a site in reach and closes the list (UIC-19).</summary>
    internal void ChooseSite(string id)
    {
        if (Site is null || !Sites.Contains(item: id, equalityComparer: StringComparer.Ordinal))
        {
            throw new ArgumentOutOfRangeException(paramName: nameof(id), message: "CAMP_SITE_CHOICE: " + id);
        }

        Site = id;
        SiteList = false;
    }

    internal void ToggleSiteList()
    {
        SiteList = Site is not null && !SiteList;
    }

    /// <summary>Closes the site panel and clears its request tracker, as the window close does.</summary>
    internal void CloseSite()
    {
        Site = null;
        SiteList = false;
        SitePending = false;
        _siteEpoch = 0;
        _owner.Requests.Clear();
    }

    private readonly FoundationCampInteraction _owner;
    private long _siteEpoch;
}
