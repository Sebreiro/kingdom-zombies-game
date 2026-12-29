using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using KingdomZombies.Core.Combat;
using KingdomZombies.Core.Content;
using KingdomZombies.Core.Session;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Network;
using KingdomZombies.Foundation.Session;
using Shouldly;
using Xunit;

namespace KingdomZombies.Verification.Tests;

/// <summary>
/// Proves the count of the items inside a container on its private item row (quick task 261229-h2s). The host tells
/// how many items lie directly inside every container that a player sees, also while it is closed. The client accepts
/// only a row with a count that can be true, reads it, and draws again when only the count changed. The mark on the
/// icon of a filled bag and the "Holds" line of its details come from this number.
/// </summary>
[Trait("Tier", "1")]
public sealed class ItemContentCountTests
{
    /// <summary>
    /// The survivor of the bow fixture wears a backpack with a pouch, arrows and a bow; the pouch holds berries. The
    /// backpack tells 3 and not 4, because the berries lie in the pouch; the pouch tells 1; the empty pockets of the
    /// shirt and the trousers tell 0; an item without storage tells null. Every row has the field, the rows of the
    /// worn items and the rows of the open backpack alike.
    /// </summary>
    [Fact]
    public void Rows_OfTheHost_TellTheItemsDirectlyInside()
    {
        FoundationSession session = Fixture();
        ImmutableArray<JsonElement> rows = Rows(session: session);
        rows.All(predicate: row => row.TryGetProperty(propertyName: "ContentCount", value: out _)).ShouldBeTrue();
        Count(rows: rows, definition: "IT-23").ShouldBe(expected: 3);
        Count(rows: rows, definition: "IT-22").ShouldBe(expected: 1);
        Count(rows: rows, definition: "IT-11").ShouldBe(expected: 0);
        Count(rows: rows, definition: "IT-12").ShouldBe(expected: 0);
        Count(rows: rows, definition: "IT-02").ShouldBeNull();
        Count(rows: rows, definition: "IT-19").ShouldBeNull();
        foreach (JsonElement row in rows)
        {
            long id = row.GetProperty(propertyName: "Id").GetInt64();
            bool storage = row.GetProperty(propertyName: "StorageWidth").ValueKind is JsonValueKind.Number;
            int? told = row.GetProperty(propertyName: "ContentCount") is { ValueKind: JsonValueKind.Number } count
                    ? count.GetInt32() : null;
            told.ShouldBe(expected: storage ? session.Inventory.InContainer(containerId: id).Count() : null);
        }
    }

    /// <summary>
    /// When the berries leave the pouch, its row tells 0. Its stamp stays the same: nothing of the pouch itself
    /// changed. So the client cannot see from the stamps alone that the pouch became empty.
    /// </summary>
    [Fact]
    public void Rows_AfterAnItemLeft_TellTheNewCountUnderTheSameStamp()
    {
        FoundationSession session = Fixture();
        JsonElement before = Row(rows: Rows(session: session), definition: "IT-22");
        session.TryEditInventory(edit: (inventory, _, _) => inventory.WithItems(items: [.. inventory.Items.Where(
                predicate: item => item.DefinitionId is not "IT-08")])).ShouldBeTrue();
        JsonElement after = Row(rows: Rows(session: session), definition: "IT-22");
        before.GetProperty(propertyName: "ContentCount").GetInt32().ShouldBe(expected: 1);
        after.GetProperty(propertyName: "ContentCount").GetInt32().ShouldBe(expected: 0);
        after.GetProperty(propertyName: "Stamp").GetString().ShouldBe(expected: before.GetProperty(
                propertyName: "Stamp").GetString());
    }

    /// <summary>
    /// The client accepts the rows of the host as they are: the worn items and the items of the open backpack.
    /// </summary>
    [Theory]
    [InlineData("own")]
    [InlineData("own.1")]
    public void Frame_WithTheRowsOfTheHost_IsAccepted(string scope)
    {
        FoundationRunView view = Views(session: Fixture())[scope];
        view.Rows.ShouldNotBeEmpty();
        ProtocolScope.ValidScopeBody(frame: Frame(scope: scope, view: view, rows: view.Rows)).ShouldBeTrue();
    }

    /// <summary>
    /// A container tells a whole number from 0 to 4096, the cells of the largest storage, and an item without storage
    /// tells null. The client refuses every other row, among the worn items and in a bag window.
    /// </summary>
    [Theory]
    [InlineData("own", "IT-23", "0", true)]
    [InlineData("own", "IT-23", "4096", true)]
    [InlineData("own", "IT-23", "null", false)]
    [InlineData("own", "IT-23", "-1", false)]
    [InlineData("own", "IT-23", "4097", false)]
    [InlineData("own", "IT-23", "1.5", false)]
    [InlineData("own", "IT-23", "3000000000", false)]
    [InlineData("own", "IT-23", "\"3\"", false)]
    [InlineData("own", "IT-23", "true", false)]
    [InlineData("own", "IT-19", "null", true)]
    [InlineData("own", "IT-19", "0", false)]
    [InlineData("own", "IT-19", "1", false)]
    [InlineData("own.1", "IT-22", "7", true)]
    [InlineData("own.1", "IT-22", "null", false)]
    [InlineData("own.1", "IT-22", "-1", false)]
    [InlineData("own.1", "IT-02", "null", true)]
    [InlineData("own.1", "IT-02", "0", false)]
    public void Frame_WithAForgedCount_IsAcceptedOnlyWhenItCanBeTrue(string scope, string definition, string count,
            bool valid)
    {
        FoundationRunView view = Views(session: Fixture())[scope];
        ProtocolScope.ValidScopeBody(frame: Frame(scope: scope, view: view, rows: Forged(rows: view.Rows,
                definition: definition, count: count))).ShouldBe(expected: valid);
    }

    /// <summary>A row without the field, as an older host sends it, does not have the shape of an item row.</summary>
    [Theory]
    [InlineData("own", "IT-23")]
    [InlineData("own", "IT-19")]
    [InlineData("own.1", "IT-22")]
    public void Frame_WithoutTheCount_IsRefusedByItsShape(string scope, string definition)
    {
        FoundationRunView view = Views(session: Fixture())[scope];
        ImmutableArray<JsonElement> rows = Forged(rows: view.Rows, definition: definition, count: null);
        Should.Throw<InvalidDataException>(actual: () => ProtocolScope.ValidScopeBody(frame: Frame(scope: scope,
                view: view, rows: rows))).Message.ShouldBe(expected: "WIRE_SHAPE");
    }

    /// <summary>The client reads the count into the item, and no count for an item without storage.</summary>
    [Fact]
    public void ReadItem_Container_HasItsCount()
    {
        ImmutableArray<JsonElement> rows = Rows(session: Fixture());
        Read(rows: rows, definition: "IT-23").Contents.ShouldBe(expected: 3);
        Read(rows: rows, definition: "IT-22").Contents.ShouldBe(expected: 1);
        Read(rows: rows, definition: "IT-11").Contents.ShouldBe(expected: 0);
        Read(rows: rows, definition: "IT-02").Contents.ShouldBeNull();
        InventoryItemLabels.Mark(item: Read(rows: rows, definition: "IT-23")).ShouldBe(expected: "3");
        InventoryItemLabels.Mark(item: Read(rows: rows, definition: "IT-22")).ShouldBe(expected: "1");
        InventoryItemLabels.Mark(item: Read(rows: rows, definition: "IT-11")).ShouldBeNull();
        InventoryItemLabels.Mark(item: Read(rows: rows, definition: "IT-02")).ShouldBeNull();
    }

    /// <summary>
    /// The inventory draws again when only the count of a container changed, with every stamp as it was: the mark of
    /// the pouch must go when the pouch is empty. The same rows give the same version.
    /// </summary>
    [Fact]
    public void Version_ChangesWithTheCountAlone()
    {
        FoundationSession session = Fixture();
        ImmutableDictionary<string, FoundationRunView> views = Views(session: session);
        string drawn = Version(session: session, views: views, count: "1");
        Version(session: session, views: Views(session: session), count: "1").ShouldBe(expected: drawn);
        StringComparer.Ordinal.Equals(x: drawn, y: Version(session: session, views: views, count: "0"))
                .ShouldBeFalse();
    }

    private static FoundationSession Fixture()
    {
        return RunCombatFixture.Create(mode: "bow", sessionId: "combat", playerId: "host", actorId: "actor",
                definitions: RunDefinitions.Default);
    }

    /// <summary>
    /// Gets the view of the worn items, "own", and the window of the worn backpack, "own.1", as the host sends them
    /// to the player of the survivor.
    /// </summary>
    private static ImmutableDictionary<string, FoundationRunView> Views(FoundationSession session)
    {
        (string, string, string) player = (session.Snapshot.SessionId, "local", "host");
        ImmutableArray<JsonElement> worn = (session.ReadRunViews(identity: player)
                ?? throw new InvalidOperationException(message: "CURRENT_RUN_VIEW")).views.Single(
                        predicate: row => row.scope is "own").rows;
        long backpack = Row(rows: worn, definition: "IT-23").GetProperty(propertyName: "Id").GetInt64();
        (long revision, ImmutableArray<(string scope, long generation, long token, JsonElement header,
                ImmutableArray<JsonElement> rows)> views) = session.ReadRunViews(identity: player,
                        ownWindows: [backpack]) ?? throw new InvalidOperationException(message: "CURRENT_RUN_VIEW");
        return views.Where(predicate: row => row.scope is "own" or "own.1").ToImmutableDictionary(
                keySelector: row => row.scope, elementSelector: row => new FoundationRunView(revision: revision,
                        epoch: row.generation, token: row.token, header: row.header, rows: row.rows),
                keyComparer: StringComparer.Ordinal);
    }

    /// <summary>Gets the rows of the worn items and then the rows of the items in the worn backpack.</summary>
    private static ImmutableArray<JsonElement> Rows(FoundationSession session)
    {
        ImmutableDictionary<string, FoundationRunView> views = Views(session: session);
        return [.. views["own"].Rows, .. views["own.1"].Rows];
    }

    private static FoundationRunFrame Frame(string scope, FoundationRunView view, ImmutableArray<JsonElement> rows)
    {
        return new FoundationRunFrame
        {
            Scope = scope,
            Epoch = view.Epoch,
            Token = view.Token,
            View = 1,
            Parts = 1,
            Body = view.Header,
            Rows = rows,
        };
    }

    private static JsonElement Row(ImmutableArray<JsonElement> rows, string definition)
    {
        return rows.First(predicate: row => StringComparer.Ordinal.Equals(x: row.GetProperty(
                propertyName: "DefinitionId").GetString(), y: definition));
    }

    private static int? Count(ImmutableArray<JsonElement> rows, string definition)
    {
        return Row(rows: rows, definition: definition).GetProperty(propertyName: "ContentCount") is
        { ValueKind: JsonValueKind.Number } count ? count.GetInt32() : null;
    }

    private static InventoryModelItem Read(ImmutableArray<JsonElement> rows, string definition)
    {
        return InventoryReadback.ReadItem(row: Row(rows: rows, definition: definition));
    }

    /// <summary>
    /// Gets the rows with another count on the first row of a definition: the given JSON value, or no field at all.
    /// </summary>
    private static ImmutableArray<JsonElement> Forged(ImmutableArray<JsonElement> rows, string definition,
            string? count)
    {
        JsonElement target = Row(rows: rows, definition: definition);
        JsonObject forged = JsonNode.Parse(json: target.GetRawText()).ShouldNotBeNull().AsObject();
        _ = forged.Remove(propertyName: "ContentCount");
        if (count is not null)
        {
            forged.Add(propertyName: "ContentCount", value: JsonNode.Parse(json: count));
        }

        return rows.Replace(oldValue: target, newValue: JsonSerializer.SerializeToElement(value: forged),
                equalityComparer: new SameRow());
    }

    /// <summary>Gets the version text of the views with the given count on the row of the pouch.</summary>
    private static string Version(FoundationSession session, ImmutableDictionary<string, FoundationRunView> views,
            string count)
    {
        FoundationRunView bag = views["own.1"];
        var shown = new FoundationRunView(revision: bag.Revision, epoch: bag.Epoch, token: bag.Token,
                header: bag.Header, rows: Forged(rows: bag.Rows, definition: "IT-22", count: count));
        return InventoryReadback.Version(readback: new FoundationRunReadback(roster: session.Snapshot, world: null,
                views: views.SetItem(key: "own.1", value: shown), feedback: null));
    }

    /// <summary>Two rows are the same row when they have the same item id.</summary>
    private sealed class SameRow : IEqualityComparer<JsonElement>
    {
        public bool Equals(JsonElement x, JsonElement y)
        {
            return x.GetProperty(propertyName: "Id").GetInt64() == y.GetProperty(propertyName: "Id").GetInt64();
        }

        public int GetHashCode(JsonElement obj)
        {
            return obj.GetProperty(propertyName: "Id").GetInt64().GetHashCode();
        }
    }
}
