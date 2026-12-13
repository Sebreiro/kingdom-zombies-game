using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text.Json;
using KingdomZombies.Foundation.Session;
using Interaction = KingdomZombies.Foundation.Camp.FoundationCampInteraction;
using Quote = KingdomZombies.Foundation.Camp.FoundationCampQuote;

namespace KingdomZombies.Foundation.Camp;

/// <summary>
/// Reads the Food sales stock (B-12) from the camp view of the living epoch: the stash money, the three sale foods and
/// their camp-sell rows. It keeps no state; <see cref="FoundationCampQuote"/> applies what it returns, and a malformed
/// scope or row fails here with the CAMP_QUOTE_SCOPE or CAMP_QUOTE_ROW code.
/// </summary>
internal static class CampQuoteReader
{
    /// <summary>
    /// Reads the stash money, the three sale foods and their camp-sell rows from the camp view of the living epoch.
    /// A missing view, another epoch or a requester away from the main building gives null; a malformed scope throws
    /// (CAMP_QUOTE_SCOPE, CAMP_QUOTE_ROW), which the window turns into camp.error.unavailable (UIC-09).
    /// </summary>
    internal static CampQuoteStock? Read(FoundationRunReadback? readback, long epoch)
    {
        if (epoch <= 0 || readback is null || !readback.Views.TryGetValue(key: Interaction.CampScope,
                value: out FoundationRunView? view) || view.Epoch != epoch)
        {
            return null;
        }

        JsonElement header = view.Header;
        if (header.ValueKind is not JsonValueKind.Object
                || !header.TryGetProperty(propertyName: "AtMainBuilding", value: out JsonElement at)
                || at.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
        {
            throw Fail(code: "CAMP_QUOTE_SCOPE", detail: "AtMainBuilding");
        }

        if (at.ValueKind is JsonValueKind.False)
        {
            return null;
        }

        long money = Whole(value: Member(value: header, name: "StashMoney", code: "CAMP_QUOTE_SCOPE"),
                code: "CAMP_QUOTE_SCOPE");
        Dictionary<string, int> stock = Stocks(foods: Member(value: header, name: "Foods", code: "CAMP_QUOTE_SCOPE"));
        Dictionary<string, (int price, string status)> rows = SellRows(rows: view.Rows);
        ImmutableArray<CampQuoteLine>.Builder lines = ImmutableArray.CreateBuilder<CampQuoteLine>(
                initialCapacity: Quote.Foods.Length);
        foreach ((string food, string _) in Quote.Foods)
        {
            if (!stock.TryGetValue(key: food, value: out int count)
                    || !rows.TryGetValue(key: food, value: out (int price, string status) row))
            {
                throw Fail(code: "CAMP_QUOTE_ROW", detail: food);
            }

            lines.Add(item: new CampQuoteLine(food: food, stock: count, price: row.price, status: row.status));
        }

        return new CampQuoteStock(stashMoney: money, lines: lines.MoveToImmutable());
    }

    /// <summary>Builds the error of a malformed camp scope or sale row from its code and detail.</summary>
    internal static InvalidDataException Fail(string code, string detail)
    {
        return new InvalidDataException(message: code + " " + detail);
    }

    private static JsonElement Member(JsonElement value, string name, string code)
    {
        return value.ValueKind is JsonValueKind.Object && value.TryGetProperty(propertyName: name,
                value: out JsonElement member) ? member : throw Fail(code: code, detail: name);
    }

    private static long Whole(JsonElement value, string code)
    {
        return value.ValueKind is JsonValueKind.Number && value.TryGetInt64(value: out long number) && number >= 0
                ? number : throw Fail(code: code, detail: value.GetRawText());
    }

    private static Dictionary<string, int> Stocks(JsonElement foods)
    {
        if (foods.ValueKind is not JsonValueKind.Array)
        {
            throw Fail(code: "CAMP_QUOTE_SCOPE", detail: "Foods");
        }

        var stock = new Dictionary<string, int>(comparer: StringComparer.Ordinal);
        foreach (JsonElement food in foods.EnumerateArray())
        {
            string id = Id(value: Member(value: food, name: "DefinitionId", code: "CAMP_QUOTE_SCOPE"),
                    code: "CAMP_QUOTE_SCOPE");
            JsonElement count = Member(value: food, name: "Stock", code: "CAMP_QUOTE_SCOPE");
            if (count.ValueKind is not JsonValueKind.Number || !count.TryGetInt32(value: out int value) || value < 0)
            {
                throw Fail(code: "CAMP_QUOTE_SCOPE", detail: id);
            }

            if (!Quote.Foods.Any(predicate: entry => StringComparer.Ordinal.Equals(x: entry.Food, y: id))
                    || !stock.TryAdd(key: id, value: value))
            {
                throw Fail(code: "CAMP_QUOTE_ROW", detail: id);
            }
        }

        return stock;
    }

    private static Dictionary<string, (int price, string status)> SellRows(ImmutableArray<JsonElement> rows)
    {
        var sell = new Dictionary<string, (int price, string status)>(comparer: StringComparer.Ordinal);
        foreach (JsonElement row in rows)
        {
            if (!StringComparer.Ordinal.Equals(x: Id(value: Member(value: row, name: "Kind", code: "CAMP_QUOTE_ROW"),
                    code: "CAMP_QUOTE_ROW"), y: Quote.SellKind))
            {
                continue;
            }

            string food = Id(value: Member(value: row, name: "TargetId", code: "CAMP_QUOTE_ROW"),
                    code: "CAMP_QUOTE_ROW");
            JsonElement price = Member(value: row, name: "Price", code: "CAMP_QUOTE_ROW");
            string status = Id(value: Member(value: row, name: "Status", code: "CAMP_QUOTE_ROW"),
                    code: "CAMP_QUOTE_ROW");
            if (price.ValueKind is not JsonValueKind.Number || !price.TryGetInt32(value: out int unit) || unit < 0
                    || !sell.TryAdd(key: food, value: (unit, status)))
            {
                throw Fail(code: "CAMP_QUOTE_ROW", detail: food);
            }
        }

        return sell;
    }

    private static string Id(JsonElement value, string code)
    {
        return value.ValueKind is JsonValueKind.String && value.GetString() is { Length: > 0 } text ? text
                : throw Fail(code: code, detail: value.GetRawText());
    }
}
