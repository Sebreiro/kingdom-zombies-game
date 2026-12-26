using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using KingdomZombies.Foundation.Camp;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Style;

namespace KingdomZombies.Proofs;

/// <summary>
/// Shows every notice of a run in the engine and reports its box after the layout has settled: the texts of the shipped
/// catalog and the longer ones that stand for a later translation. The font is that of the engine, because the theme of
/// the game needs imported pictures.
/// </summary>
public sealed partial class NoticeProof : Node
{
    /// <summary>Adds the notices when the scene enters the tree.</summary>
    public override void _Ready()
    {
        ProofSequence.Gateway.RequireThread();
        Show();
    }

    /// <summary>Reports the boxes some frames later and ends the process.</summary>
    public override void _Process(double delta)
    {
        ProofSequence.Gateway.RequireThread();
        if (++_frame != Settled)
        {
            return;
        }

        Report();
        GetTree().Quit();
    }

    private const int Settled = 4;
    private static readonly string[] _refusals = ["campaign.rally.send-failed", "campaign.rally.recall-failed"];
    private static readonly string[] _reasons =
    [
        "campaign.rally.blocked.changed", "campaign.rally.blocked.none", "campaign.rally.blocked.out",
        "campaign.rally.blocked.reach", "campaign.rally.blocked.ready", "campaign.rally.blocked.returning",
        "campaign.rally.blocked.target", "campaign.rally.blocked.unavailable", "campaign.rally.recall-late",
        "camp.money.need",
    ];

    private readonly List<(string catalog, string id, Label label)> _shown = [];
    private int _frame;

    private void Show()
    {
        ProofSequence.Gateway.RequireThread();
        var layout = new FoundationCampLayout(gateway: ProofSequence.Gateway);
        var root = new Control();
        AddChild(node: root);
        foreach ((string file, string catalog) in new[] { ("en", "TXT-01"), ("expanded", "TXT-02") })
        {
            byte[] bytes = Godot.FileAccess.GetFileAsBytes(path: "res://content/text/" + file + ".json");
            foreach ((string id, string text) in Texts(copy: FoundationCampCopy.Parse(catalog: bytes,
                    catalogId: catalog)))
            {
                Label label = layout.LabelAt(parent: root, text: text, at: new InventoryModelRect(x: 24, y: 76,
                        width: 580, height: 36));
                StyleDecor.Notice(gateway: ProofSequence.Gateway, label: label, theme: null);
                _shown.Add(item: (file, id, label));
            }
        }
    }

    /// <summary>Lists the notices with the widest numbers that the shipped prices and squads give.</summary>
    private static IEnumerable<(string id, string text)> Texts(FoundationCampCopy copy)
    {
        yield return (FoundationCampInteraction.AccessCopy, copy.Text(id: FoundationCampInteraction.AccessCopy));
        yield return (FoundationCampInteraction.UnavailableCopy, copy.Text(
                id: FoundationCampInteraction.UnavailableCopy));
        yield return (FoundationCampInteraction.SiteAccessCopy, copy.Format(
                id: FoundationCampInteraction.SiteAccessCopy, arguments: [CampCopyArgument.Label(name: "site",
                        value: "Training ground")]));
        yield return ("inventory.unavailable", "Inventory unavailable. Reopen it to try again.");
        yield return ("inventory.closer", "Move closer to a reachable inventory.");
        foreach ((string id, string reason) in _refusals.SelectMany(
                collectionSelector: _ => _reasons, resultSelector: (id, reason) => (id, reason)))
        {
            yield return (id + " " + reason, copy.Format(id: id, arguments: [CampCopyArgument.Label(name: "reason",
                    value: Reason(copy: copy, id: reason))]));
        }
    }

    private static string Reason(FoundationCampCopy copy, string id)
    {
        return id switch
        {
            "campaign.rally.blocked.none" => copy.Format(id: id, arguments: [CampCopyArgument.Integer(name: "needed",
                    value: 5)]),
            "campaign.rally.blocked.ready" => copy.Format(id: id, arguments:
            [
                CampCopyArgument.Integer(name: "count", value: 4), CampCopyArgument.Integer(name: "needed", value: 5),
            ]),
            "camp.money.need" => copy.Format(id: id, arguments:
            [
                CampCopyArgument.Integer(name: "price", value: 250),
                CampCopyArgument.Integer(name: "money", value: 249),
            ]),
            _ => copy.Text(id: id),
        };
    }

    private void Report()
    {
        ProofSequence.Gateway.RequireThread();
        foreach ((string catalog, string id, Label label) in _shown)
        {
            GD.Print(what: ["ENGINE_NOTICE " + JsonSerializer.Serialize(value: new
            {
                catalog,
                id,
                text = label.Text,
                width = label.Size.X,
                height = label.Size.Y,
                lines = label.GetLineCount(),
            })]);
        }
    }
}
