using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using KingdomZombies.Foundation.Session;
using Argument = KingdomZombies.Foundation.Camp.FoundationCampCopy.Argument;
using Interaction = KingdomZombies.Foundation.Camp.FoundationCampInteraction;

namespace KingdomZombies.Foundation.Camp;

/// <summary>
/// Owns the Food sales view state and rules (B-12): the camp-scope reader, the fixed food table, the default
/// selection, the quantity steps, typed digits, the live clamp, the visible quote and the camp-sell terms. None of it
/// enters the host root, the protocol or the snapshot; the Godot presenter only places what <see cref="Build"/> says.
/// </summary>
internal sealed class FoundationCampQuote
{
    internal const int MaximumDigits = 9;
    internal const string SellKind = "camp-sell";
    internal const string SellCopy = "camp.food.sell";

    /// <summary>Gets the sale foods in their fixed order (Berries, Fruit, Meat) with their canonical icons.</summary>
    internal static ImmutableArray<(string Food, string Icon)> Foods { get; } =
            [("IT-08", "IT_08_master"), ("IT-09", "IT_09_master"), ("IT-10", "IT_10_master")];

    /// <summary>Gets every TXT-01 row the quote formats (D-23).</summary>
    internal static ImmutableArray<string> CopyIds { get; } =
    [
        "camp.food.heading", "camp.food.stash-money", "camp.food.row", "camp.food.sell-heading", "camp.food.in-stash",
        "camp.food.quantity", "camp.food.decrease", "camp.food.decrease-symbol", "camp.food.increase",
        "camp.food.increase-symbol", "camp.food.max", "camp.food.max-tooltip", "camp.food.unit-price",
        "camp.food.proceeds", "camp.food.after", SellCopy, "camp.pending.selling", "camp.food.note",
        "camp.food.empty.heading", "camp.food.empty.body", "camp.food.sold", "camp.food.stale", "camp.food.clamped",
        "camp.food.invalid", "camp.food.empty.selected", "camp.error.unavailable", "item.IT-08.name",
        "item.IT-09.name", "item.IT-10.name",
    ];

    /// <summary>Gets the selected food ID, or null before the first observation.</summary>
    internal string? Food { get; private set; }
    internal int Quantity { get; private set; }

    /// <summary>Gets the quantity field text: only ASCII digits, at most <see cref="MaximumDigits"/>.</summary>
    internal string Text { get; private set; } = "";
    internal int LastValid { get; private set; }
    internal bool Invalid { get; private set; }
    internal bool Clamped { get; private set; }

    /// <summary>
    /// Reads the stash money, the three sale foods and their camp-sell rows from the camp view of the living epoch.
    /// A missing view, another epoch or a requester away from the main building gives null; a malformed scope throws
    /// (CAMP_QUOTE_SCOPE, CAMP_QUOTE_ROW), which the window turns into camp.error.unavailable (UIC-09).
    /// </summary>
    internal static Stock? Read(FoundationRunReadback? readback, long epoch)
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
        ImmutableArray<Line>.Builder lines = ImmutableArray.CreateBuilder<Line>(initialCapacity: Foods.Length);
        foreach ((string food, string _) in Foods)
        {
            if (!stock.TryGetValue(key: food, value: out int count)
                    || !rows.TryGetValue(key: food, value: out (int price, string status) row))
            {
                throw Fail(code: "CAMP_QUOTE_ROW", detail: food);
            }

            lines.Add(item: new Line(food: food, stock: count, price: row.price, status: row.status));
        }

        return new Stock(stashMoney: money, lines: lines.MoveToImmutable());
    }

    /// <summary>
    /// Applies a new committed stock. With no selection it selects the first food with stock, else Berries (UA-9).
    /// At zero stock the quantity is 0; when the stock falls below the selected quantity, the quantity drops to it and
    /// the clamp line shows (D-13); a quantity of 0 rises to 1 once stock returns.
    /// </summary>
    internal void Observe(Stock stock)
    {
        _last = stock;
        if (Food is null)
        {
            string first = stock.Lines.FirstOrDefault(predicate: line => line.Stock > 0)?.Food ?? Foods[0].Food;
            Select(food: first);
            return;
        }

        int count = Selected(stock: stock).Stock;
        if (count == 0)
        {
            Clamped = false;
            Invalid = false;
            Set(quantity: 0);
        }
        else if (Quantity > count)
        {
            Clamped = true;
            Invalid = false;
            Set(quantity: count);
        }
        else if (Quantity == 0)
        {
            Set(quantity: 1);
        }
        else if (Invalid)
        {
            _ = Type(text: Text);
        }
    }

    /// <summary>Selects a food by ID, zero-stock rows included, at its initial quantity (1, or 0 at zero).</summary>
    internal void Select(string food)
    {
        if (!Foods.Any(predicate: entry => StringComparer.Ordinal.Equals(x: entry.Food, y: food)))
        {
            throw Fail(code: "CAMP_QUOTE_ROW", detail: food);
        }

        Food = food;
        Clamped = false;
        Invalid = false;
        Set(quantity: Initial());
    }

    internal void Decrease()
    {
        Step(quantity: Quantity - 1);
    }

    internal void Increase()
    {
        Step(quantity: Quantity + 1);
    }

    /// <summary>Selects all of the current committed stock.</summary>
    internal void Max()
    {
        Step(quantity: Count());
    }

    /// <summary>
    /// Keeps only ASCII digits 0-9 (fullwidth and other scripts never count), at most <see cref="MaximumDigits"/>,
    /// and returns the cleaned text. A value from 1 to the stock becomes the quantity; any other text is invalid and
    /// leaves the quote at its last valid quantity (UIC-08).
    /// </summary>
    internal string Type(string text)
    {
        var digits = new StringBuilder(capacity: MaximumDigits);
        foreach (char character in text)
        {
            if (character is >= '0' and <= '9' && digits.Length < MaximumDigits)
            {
                _ = digits.Append(value: character);
            }
        }

        Text = digits.ToString();
        Clamped = false;
        if (int.TryParse(s: Text, style: NumberStyles.None, provider: CultureInfo.InvariantCulture,
                result: out int value) && value >= 1 && value <= Count())
        {
            Quantity = value;
            LastValid = value;
            Invalid = false;
        }
        else
        {
            Invalid = true;
        }

        return Text;
    }

    /// <summary>Applies a valid typed value (Enter); it never sells.</summary>
    internal void Apply()
    {
        if (!Invalid)
        {
            Set(quantity: Quantity);
        }
    }

    /// <summary>Restores the last valid value (Escape while editing, the 07-13 LeaveField step).</summary>
    internal void Restore()
    {
        Invalid = false;
        Set(quantity: LastValid);
    }

    /// <summary>Resets to the initial quantity after an accepted sale, so the stock drop is not a clamp.</summary>
    internal void Sold()
    {
        Clamped = false;
        Invalid = false;
        Set(quantity: Initial());
    }

    internal void Reset()
    {
        Food = null;
        Quantity = 0;
        Text = "";
        LastValid = 0;
        Invalid = false;
        Clamped = false;
        _last = null;
    }

    /// <summary>
    /// Builds the camp-sell terms from exactly the visible food, quantity and unit price, or null while Sell is
    /// disabled. The terms are never revised after the quote was shown (D-11, D-14).
    /// </summary>
    internal Interaction.Terms? Terms(Stock stock)
    {
        if (Food is not { } food || !Sellable(line: Selected(stock: stock)))
        {
            return null;
        }

        int price = Selected(stock: stock).Price;
        JsonElement request = JsonSerializer.SerializeToElement(value: new
        {
            Food = food,
            Quantity,
            UnitPrice = price,
        });
        return new Interaction.Terms(kind: SellKind, request: request, subject: food, quantity: Quantity, price: price);
    }

    /// <summary>Builds every text, tooltip and enabled flag the Food sales presenter places (D-10 to D-14).</summary>
    internal View Build(FoundationCampCopy copy, Stock stock, Interaction.Outcome? result,
            Interaction.Submission? inFlight, long now)
    {
        Line line = Selected(stock: stock);
        string name = Name(copy: copy, food: line.Food);
        bool any = line.Stock > 0;
        long proceeds = Range(compute: () => checked((long)Quantity * line.Price));
        long after = Range(compute: () => checked(stock.StashMoney + proceeds));
        bool selling = inFlight is { Terms.Kind: SellKind };
        (string? feedback, string? id) = Feedback(copy: copy, stock: stock, line: line, result: result);
        bool empty = stock.Lines.All(predicate: row => row.Stock == 0);
        return new View
        {
            Heading = copy.Text(id: "camp.food.heading"),
            StashMoney = copy.Format(id: "camp.food.stash-money",
                    arguments: [Argument.Integer(name: "money", value: stock.StashMoney)]),
            Rows = [.. stock.Lines.Select(selector: row => Row(copy: copy, line: row))],
            SellHeading = copy.Format(id: "camp.food.sell-heading", arguments: [Argument.Label(name: "food",
                    value: name)]),
            InStash = copy.Format(id: "camp.food.in-stash", arguments: [Argument.Integer(name: "count",
                    value: line.Stock)]),
            QuantityCaption = copy.Text(id: "camp.food.quantity"),
            QuantityText = Text,
            FieldEnabled = any,
            Decrease = new Stepper(text: copy.Text(id: "camp.food.decrease-symbol"),
                    tooltip: copy.Text(id: "camp.food.decrease"), enabled: any && Quantity > 1),
            Increase = new Stepper(text: copy.Text(id: "camp.food.increase-symbol"),
                    tooltip: copy.Text(id: "camp.food.increase"), enabled: any && Quantity < line.Stock),
            Max = new Stepper(text: copy.Text(id: "camp.food.max"), tooltip: copy.Format(id: "camp.food.max-tooltip",
                    arguments: [Argument.Integer(name: "count", value: line.Stock)]),
                    enabled: any && Quantity < line.Stock),
            UnitPrice = copy.Format(id: "camp.food.unit-price", arguments: [Argument.Integer(name: "price",
                    value: line.Price)]),
            Proceeds = copy.Format(id: "camp.food.proceeds", arguments: [Argument.Integer(name: "proceeds",
                    value: proceeds)]),
            After = copy.Format(id: "camp.food.after", arguments: [Argument.Integer(name: "result", value: after)]),
            Sell = selling ? copy.Text(id: "camp.pending.selling") : copy.Format(id: SellCopy,
                    arguments: [Argument.Integer(name: "count", value: Quantity), Argument.Label(name: "food",
                            value: name), Argument.Integer(name: "proceeds", value: proceeds)]),
            SellEnabled = Sellable(line: line) && inFlight is null,
            Note = copy.Text(id: "camp.food.note"),
            EmptyHeading = empty ? copy.Text(id: "camp.food.empty.heading") : null,
            EmptyBody = empty ? copy.Text(id: "camp.food.empty.body") : null,
            Feedback = feedback,
            FeedbackId = id,
        };
    }

    private Stock? _last;

    private static InvalidDataException Fail(string code, string detail)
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

            if (!Foods.Any(predicate: entry => StringComparer.Ordinal.Equals(x: entry.Food, y: id))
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
                    code: "CAMP_QUOTE_ROW"), y: SellKind))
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

    private static long Range(Func<long> compute)
    {
        try
        {
            return compute();
        }
        catch (OverflowException error)
        {
            throw new InvalidDataException(message: "CAMP_QUOTE_RANGE", innerException: error);
        }
    }

    private static string Name(FoundationCampCopy copy, string food)
    {
        return copy.Text(id: "item." + food + ".name");
    }

    private static FoodRow Row(FoundationCampCopy copy, Line line)
    {
        return new FoodRow(food: line.Food, icon: Foods.First(predicate: entry => StringComparer.Ordinal.Equals(
                x: entry.Food, y: line.Food)).Icon, name: Name(copy: copy, food: line.Food), detail: copy.Format(
                        id: "camp.food.row", arguments: [Argument.Integer(name: "count", value: line.Stock),
                            Argument.Integer(name: "price", value: line.Price)]));
    }

    private Line Selected(Stock stock)
    {
        return Find(stock: stock, food: Food ?? Foods[0].Food);
    }

    private int Count()
    {
        return _last is null || Food is null ? 0 : Selected(stock: _last).Stock;
    }

    private int Initial()
    {
        return Count() > 0 ? 1 : 0;
    }

    private void Set(int quantity)
    {
        Quantity = quantity;
        LastValid = quantity;
        Text = quantity.ToString(provider: CultureInfo.InvariantCulture);
    }

    private void Step(int quantity)
    {
        int count = Count();
        Clamped = false;
        Invalid = false;
        Set(quantity: count == 0 ? 0 : Math.Clamp(value: quantity, min: 1, max: count));
    }

    /// <summary>Sell is enabled exactly for a quantity from 1 to the stock, a valid field and Accepted.</summary>
    private bool Sellable(Line line)
    {
        return Quantity >= 1 && Quantity <= line.Stock && !Invalid
                && StringComparer.Ordinal.Equals(x: line.Status, y: "Accepted");
    }

    /// <summary>
    /// Gives the feedback slot: a sale result first (camp.food.sold, or camp.food.stale with the current stock for
    /// every rejection, UA-12), then one state line: the clamp (not repeated under a stale line, which already names
    /// the stock), the invalid quantity, the selected food at zero, or an unavailable row.
    /// </summary>
    private (string? text, string? id) Feedback(FoundationCampCopy copy, Stock stock, Line line,
            Interaction.Outcome? result)
    {
        var lines = new List<(string text, string id)>();
        bool stale = false;
        if (result is { Submission.Terms: { Kind: SellKind } terms } outcome)
        {
            Line sold = Find(stock: stock, food: terms.Subject);
            string food = Name(copy: copy, food: sold.Food);
            stale = !outcome.Accepted;
            long proceeds = Range(compute: () => checked(terms.Quantity * terms.Price));
            lines.Add(item: outcome.Accepted
                    ? (copy.Format(id: "camp.food.sold", arguments: [Argument.Integer(name: "count",
                            value: terms.Quantity), Argument.Label(name: "food", value: food), Argument.Integer(
                                    name: "proceeds", value: proceeds)]), "camp.food.sold")
                    : (copy.Format(id: "camp.food.stale", arguments: [Argument.Integer(name: "count",
                            value: sold.Stock), Argument.Label(name: "food", value: food)]), "camp.food.stale"));
        }

        if (State(copy: copy, line: line, stale: stale) is { } state)
        {
            lines.Add(item: state);
        }

        return lines.Count == 0 ? (null, null)
                : (string.Join(separator: "\n", values: lines.Select(selector: entry => entry.text)), lines[0].id);
    }

    private (string text, string id)? State(FoundationCampCopy copy, Line line, bool stale)
    {
        string food = Name(copy: copy, food: line.Food);
        if (line.Stock == 0)
        {
            return (copy.Format(id: "camp.food.empty.selected", arguments: [Argument.Label(name: "food",
                    value: food)]), "camp.food.empty.selected");
        }

        if (Invalid)
        {
            return (copy.Format(id: "camp.food.invalid", arguments: [Argument.Integer(name: "count",
                    value: line.Stock)]), "camp.food.invalid");
        }

        if (Clamped && !stale)
        {
            return (copy.Format(id: "camp.food.clamped", arguments: [Argument.Integer(name: "count",
                    value: line.Stock)]), "camp.food.clamped");
        }

        return StringComparer.Ordinal.Equals(x: line.Status, y: "Accepted") ? null
                : (copy.Text(id: "camp.error.unavailable"), "camp.error.unavailable");
    }

    private static Line Find(Stock stock, string food)
    {
        return stock.Lines.FirstOrDefault(predicate: line => StringComparer.Ordinal.Equals(x: line.Food, y: food))
                ?? throw Fail(code: "CAMP_QUOTE_ROW", detail: food);
    }

    /// <summary>Holds the committed stash money and the three sale foods of one camp view.</summary>
    internal sealed record Stock
    {
        internal Stock(long stashMoney, ImmutableArray<Line> lines)
        {
            StashMoney = stashMoney;
            Lines = lines;
        }

        internal long StashMoney { get; init; }
        internal ImmutableArray<Line> Lines { get; init; }
    }

    /// <summary>Holds one sale food: its direct stash stock and its camp-sell row (unit price and status).</summary>
    internal sealed record Line
    {
        internal Line(string food, int stock, int price, string status)
        {
            Food = food;
            Stock = stock;
            Price = price;
            Status = status;
        }

        internal string Food { get; init; }
        internal int Stock { get; init; }
        internal int Price { get; init; }
        internal string Status { get; init; }
    }

    /// <summary>Holds one food row of the list: its ID, icon key, name and stock-and-price line.</summary>
    internal sealed record FoodRow
    {
        internal FoodRow(string food, string icon, string name, string detail)
        {
            Food = food;
            Icon = icon;
            Name = name;
            Detail = detail;
        }

        internal string Food { get; init; }
        internal string Icon { get; init; }
        internal string Name { get; init; }
        internal string Detail { get; init; }
    }

    /// <summary>Holds one quantity button: its label, its tooltip and accessible name, and its enabled flag.</summary>
    internal sealed record Stepper
    {
        internal Stepper(string text, string tooltip, bool enabled)
        {
            Text = text;
            Tooltip = tooltip;
            Enabled = enabled;
        }

        internal string Text { get; init; }
        internal string Tooltip { get; init; }
        internal bool Enabled { get; init; }
    }

    /// <summary>Holds every text and enabled flag of the Food sales tab for one committed camp view.</summary>
    internal sealed record View
    {
        internal required string Heading { get; init; }
        internal required string StashMoney { get; init; }
        internal required ImmutableArray<FoodRow> Rows { get; init; }
        internal required string SellHeading { get; init; }
        internal required string InStash { get; init; }
        internal required string QuantityCaption { get; init; }
        internal required string QuantityText { get; init; }
        internal required bool FieldEnabled { get; init; }
        internal required Stepper Decrease { get; init; }
        internal required Stepper Increase { get; init; }
        internal required Stepper Max { get; init; }
        internal required string UnitPrice { get; init; }
        internal required string Proceeds { get; init; }
        internal required string After { get; init; }
        internal required string Sell { get; init; }
        internal required bool SellEnabled { get; init; }
        internal required string Note { get; init; }
        internal required string? EmptyHeading { get; init; }
        internal required string? EmptyBody { get; init; }
        internal required string? Feedback { get; init; }
        internal required string? FeedbackId { get; init; }
    }
}
