using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Foundation.Campaign;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Proofs;
using Model = KingdomZombies.Foundation.Camp.FoundationCampInteraction;

namespace KingdomZombies.Foundation.Camp.Tabs;

/// <summary>
/// Presents the camp site panel flow (UA-3, UA-4): it opens the panel on the nearest site in reach, applies the access
/// rules (AC-41) and the live updates of its view, switches the site, steps Escape (E168) and sends the visible priced
/// block through the window's single submit. The engine-free <see cref="FoundationCampSites"/> decides every text and
/// enabled flag; <see cref="FoundationSitePanel"/> draws the panel.
/// </summary>
internal sealed class CampSiteFlow : IDisposable
{
    public void Dispose()
    {
        _site.Dispose();
    }

    internal CampSiteFlow(FoundationCampWindow owner, Control root, MainThreadGateway gateway,
            Func<FoundationCoordinator?> coordinator, FoundationCampLayout layout, FoundationCampCopy copy, Model model,
            CampNotice notice, InventoryPaneHold hold)
    {
        _owner = owner;
        _gateway = gateway;
        _coordinator = coordinator;
        _copy = copy;
        _model = model;
        _hudNotice = notice;
        _site = new FoundationSitePanel(root: root, gateway: gateway, layout: layout, copy: copy,
                order: PlaceSiteOrder, choose: ChooseSite, toggle: ToggleSiteList, close: CloseFromSite,
                bench: PressBench, picture: id => owner.LoadedArt.Picture(definition: id), hold: hold);
    }

    /// <summary>Gets the site view of the last update, whose feedback ID the window observation records.</summary>
    internal CampOrderView? SiteView => _siteView;

    /// <summary>
    /// Applies the site panel's access rules (AC-41) from the in-reach list of the local control's camp scope: an
    /// epoch change, a disconnect, spectating or a cleared clearing closes it silently, and the open site leaving the
    /// list (an open Wall, Tower or camp building stays while within 3 u) closes it with camp.access.site and its
    /// remembered label. While it stays open, a guest request resolves and the panel updates. A malformed scope closes
    /// it with the recoverable-failure line (UIC-09). It runs on every frame for every player, so it also announces the
    /// alarm of the bell: last, so no notice of a panel that closes in the same frame hides it.
    /// </summary>
    internal void ObserveSite(long epoch, bool connected)
    {
        try
        {
            ImmutableArray<string>? sites = connected ? FoundationCampSites.InReach(readback: Readback,
                    epoch: epoch, survivor: _coordinator()?.LocalRunControl?.survivorId, open: _model.Site) : null;
            bool cleared = _model.Site is { } open && FoundationCampSites.Cleared(world: Readback?.World, site: open);
            string label = _siteLabel ?? _model.Site ?? "";
            CampWindowClosing closing = _model.SiteState.ObserveSites(sites: sites, cleared: cleared, epoch: epoch,
                    connected: connected);
            if (closing is CampWindowClosing.Silent)
            {
                CloseSite(notice: null);
            }
            else if (closing is CampWindowClosing.AccessLost)
            {
                CloseSite(notice: _copy.Format(id: Model.SiteAccessCopy, arguments: [CampCopyArgument
                        .Label(name: "site", value: label)]));
            }
            else if (_model.Site is not null)
            {
                _owner.Reject(outcome: _model.Requests.Resolve(feedback: _owner.CampFeedback(), now: Now));
                UpdateSite();
            }
        }
        catch (Exception error) when (error is InvalidDataException or JsonException or KeyNotFoundException
                or InvalidOperationException)
        {
            if (_model.Site is not null)
            {
                CloseSite(notice: _copy.Text(id: Model.UnavailableCopy));
            }

            _ = _model.SiteState.ObserveSites(sites: null, cleared: false, epoch: epoch, connected: false);
        }

        AnnounceAlarm();
    }

    /// <summary>
    /// Opens the site panel on the chosen site, else on the nearest one in reach (UA-3), with a fresh event watermark.
    /// </summary>
    internal bool OpenSite()
    {
        if (!_model.SiteState.ShowSite(epoch: Epoch))
        {
            return false;
        }

        _sites.Reset();
        _siteView = null;
        _siteLabel = null;
        _site.Open(theme: _owner.LoadedArt.Theme);
        UpdateSite();
        return true;
    }

    /// <summary>Closes the site panel and its model state, then shows any notice in the HUD notice slot.</summary>
    internal void CloseSite(string? notice)
    {
        _site.Close();
        _model.SiteState.CloseSite();
        _sites.Reset();
        _siteView = null;
        _siteLabel = null;
        if (notice is not null)
        {
            _hudNotice.ShowNotice(text: notice);
        }
    }

    /// <summary>Steps Escape on the site panel: leave the site list first, then close the panel (E168).</summary>
    internal void StepSite()
    {
        if (_model.SiteStep() is CampWindowEscapeStep.LeaveList)
        {
            ToggleSiteList();
            return;
        }

        _owner.Sounds.Add(key: "ui-cancel");
        CloseSite(notice: null);
    }

    /// <summary>
    /// Builds the open site's view from the latest readback and applies it to the panel, with the in-reach sites as
    /// selector choices. The first update reads the building facts and the numbers of the products. Without the scope,
    /// the survivor or the world, the panel shows its opening line (UIC-04).
    /// </summary>
    internal void UpdateSite()
    {
        if (_model.Site is not { } site)
        {
            return;
        }

        try
        {
            _sites.Facts = CampBuildingLoader.Load(gateway: _gateway);
            _sites.ItemLines ??= id => new InventoryTexts(copy: _copy).Lines(facts: _owner.LoadedArt.Facts.Of(
                    definition: id));
            _sites.Open(watermark: CampRosterReader.LastEvent(world: Readback?.World));
            CampOrderView? view = !_model.SitePending && Readback is { World: { } world } readback
                    && _coordinator()?.LocalRunControl?.survivorId is { } survivor ? _sites.Build(copy: _copy,
                            readback: readback, epoch: Epoch, survivor: survivor, generation: Epoch, site: site,
                            result: _model.Requests.Result(tab: CampWindowTab.Main, now: Now),
                            inFlight: _model.InFlight, now: Now) : null;
            _siteView = view;
            _siteLabel = view?.Title ?? _siteLabel;
            ImmutableArray<(string Id, string Label)> choices = Readback?.World is { } labels
                    ? [.. _model.Sites.Select(selector: id => (id, CampRosterWording.SiteLabel(copy: _copy,
                            world: labels, siteId: id)))] : [];
            _site.Apply(view: view, choices: choices, list: _model.SiteList, pending: view is null);
        }
        catch (Exception error) when (error is InvalidDataException or JsonException or KeyNotFoundException
                or InvalidOperationException)
        {
            CloseSite(notice: _copy.Text(id: Model.UnavailableCopy));
        }
    }

    /// <summary>
    /// Gets the world hint reach line while every panel is closed (UA-6): the number of several targets, else the main
    /// building or the site in reach by its label.
    /// </summary>
    internal string? ReachHint()
    {
        return _model.ReachId switch
        {
            null => null,
            Model.SiteHintCopy => SiteHint(),
            Model.CountHintCopy => TargetText.Hint(copy: _copy, count: _model.Current?.Targets ?? 0),
            { } id => _copy.Text(id: id),
        };
    }

    private readonly FoundationCampWindow _owner;
    private readonly MainThreadGateway _gateway;
    private readonly Func<FoundationCoordinator?> _coordinator;
    private readonly FoundationCampCopy _copy;
    private readonly Model _model;
    private readonly CampNotice _hudNotice;
    private readonly FoundationSitePanel _site;
    private readonly FoundationCampSites _sites = new();
    private readonly CampAlarmWatch _alarm = new();
    private CampOrderView? _siteView;
    private string? _siteLabel;

    private FoundationRunReadback? Readback => _owner.Readback;
    private long Epoch => _owner.Epoch;
    private long Now => _owner.Now;

    /// <summary>Formats the site reach hint with the nearest in-reach site's label (UA-6).</summary>
    private string? SiteHint()
    {
        try
        {
            return Readback?.World is { } world && !_model.Sites.IsEmpty ? _copy.Format(id: Model.SiteHintCopy,
                    arguments: [CampCopyArgument.Label(name: "site", value: CampRosterWording
                            .SiteLabel(copy: _copy, world: world, siteId: _model.Sites[0]))]) : null;
        }
        catch (InvalidDataException)
        {
            return null;
        }
    }

    /// <summary>
    /// Shows the notice of an alarm that started or ended, with a panel open or closed, also to a player without a
    /// survivor. A malformed world announces nothing here; the panels that read it close by their own rule. The watch
    /// follows the attempt id of the connection, which each run and each join gets anew, and forgets what it saw while
    /// the host is away: the first world after that can hold an old change.
    /// </summary>
    private void AnnounceAlarm()
    {
        try
        {
            string? run = _coordinator() is { WaitingForHost: false } coordinator ? coordinator.Link.Attempt : null;
            if (_alarm.Observe(alarm: CampBellLines.Alarm(world: Readback?.World), run: run) is { } news)
            {
                _hudNotice.ShowNotice(text: _copy.Text(id: news), milliseconds: CampAlarmWatch.NoticeMilliseconds);
            }
        }
        catch (Exception error) when (error is InvalidDataException or JsonException or KeyNotFoundException
                or InvalidOperationException)
        {
            return;
        }
    }

    private void CloseFromSite()
    {
        _owner.Sounds.Add(key: "ui-cancel");
        CloseSite(notice: null);
    }

    /// <summary>Switches the panel to another site in reach (UIC-19); a new site gets a fresh watermark.</summary>
    private void ChooseSite(string id)
    {
        _model.Requests.Dismiss(tab: CampWindowTab.Main);
        _sites.Dismiss();
        if (!_model.Sites.Contains(item: id, equalityComparer: StringComparer.Ordinal))
        {
            return;
        }

        bool change = !StringComparer.Ordinal.Equals(x: _model.Site, y: id);
        _model.SiteState.ChooseSite(id: id);
        if (change)
        {
            _sites.Reset();
            _siteView = null;
            _siteLabel = null;
        }

        UpdateSite();
    }

    private void ToggleSiteList()
    {
        _model.Requests.Dismiss(tab: CampWindowTab.Main);
        _sites.Dismiss();
        _model.SiteState.ToggleSiteList();
        UpdateSite();
    }

    /// <summary>Submits the terms of a tile of the workshop bench: one press, no money, no confirmation.</summary>
    private void PressBench(CampWindowTerms terms)
    {
        _model.Requests.Dismiss(tab: CampWindowTab.Main);
        _sites.Dismiss();
        _owner.Submit(tab: CampWindowTab.Main, terms: terms);
    }

    /// <summary>Submits exactly the visible priced block of the open site (D-12: no confirmation).</summary>
    private void PlaceSiteOrder(string kind)
    {
        _model.Requests.Dismiss(tab: CampWindowTab.Main);
        _sites.Dismiss();
        if (_siteView is { } view)
        {
            _owner.Submit(tab: CampWindowTab.Main, terms: FoundationCampSites.Order(view: view, kind: kind));
        }
    }
}
