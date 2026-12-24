using System;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace KingdomZombies.Foundation.Camp;

/// <summary>
/// Owns the Food sales view state and rules (B-12): the fixed food table, the default selection, the quantity steps,
/// typed digits, the live clamp and the camp-sell terms. The camp-scope reader is <see cref="CampQuoteReader"/> and
/// the visible quote is built by <see cref="CampQuoteViews"/>, which this class reaches through <see cref="Views"/>.
/// None of it enters the host root, the protocol or the snapshot; the Godot presenter only places what
/// <see cref="CampQuoteViews.Build"/> says.
/// </summary>
internal sealed class FoundationCampQuote
{
    internal const int MaximumDigits = 9;
    internal const string SellKind = "camp-sell";
    internal const string SellCopy = "camp.food.sell";

    internal FoundationCampQuote()
    {
        Views = new CampQuoteViews(owner: this);
    }

    /// <summary>
    /// Gets the sale foods in their fixed order (Berries, Fruit, Meat, Potatoes) with their canonical icons.
    /// </summary>
    internal static ImmutableArray<(string Food, string Icon)> Foods { get; } =
    [
        ("IT-08", "IT_08_master"), ("IT-09", "IT_09_master"), ("IT-10", "IT_10_master"), ("IT-28", "IT_28_master"),
    ];

    /// <summary>Gets every TXT-01 row the quote formats (D-23).</summary>
    internal static ImmutableArray<string> CopyIds { get; } =
    [
        "camp.food.heading", "camp.food.stash-money", "camp.food.row", "camp.food.sell-heading", "camp.food.in-stash",
        "camp.food.quantity", "camp.food.decrease", "camp.food.decrease-symbol", "camp.food.increase",
        "camp.food.increase-symbol", "camp.food.max", "camp.food.max-tooltip", "camp.food.unit-price",
        "camp.food.proceeds", "camp.food.after", SellCopy, "camp.pending.selling", "camp.food.note",
        "camp.food.empty.heading", "camp.food.empty.body", "camp.food.sold", "camp.food.stale", "camp.food.clamped",
        "camp.food.invalid", "camp.food.empty.selected", "camp.error.unavailable", "item.IT-08.name",
        "item.IT-09.name", "item.IT-10.name", "item.IT-28.name",
    ];

    /// <summary>Gets the selected food ID, or null before the first observation.</summary>
    internal string? Food { get; private set; }
    internal int Quantity { get; private set; }

    /// <summary>Gets the quantity field text: only ASCII digits, at most <see cref="MaximumDigits"/>.</summary>
    internal string Text { get; private set; } = "";
    internal int LastValid { get; private set; }
    internal bool Invalid { get; private set; }
    internal bool Clamped { get; private set; }

    /// <summary>Gets the builder of the visible quote: the selected line, the view and its feedback slot.</summary>
    internal CampQuoteViews Views { get; }

    /// <summary>
    /// Applies a new committed stock. With no selection it selects the first food with stock, else Berries (UA-9).
    /// At zero stock the quantity is 0; when the stock falls below the selected quantity, the quantity drops to it and
    /// the clamp line shows (D-13); a quantity of 0 rises to 1 once stock returns.
    /// </summary>
    internal void Observe(CampQuoteStock stock)
    {
        _last = stock;
        if (Food is null)
        {
            string first = stock.Lines.FirstOrDefault(predicate: line => line.Stock > 0)?.Food ?? Foods[0].Food;
            Select(food: first);
            return;
        }

        int count = Views.Selected(stock: stock).Stock;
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
            throw CampQuoteReader.Fail(code: "CAMP_QUOTE_ROW", detail: food);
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
    internal CampWindowTerms? Terms(CampQuoteStock stock)
    {
        if (Food is not { } food || !Views.Sellable(line: Views.Selected(stock: stock)))
        {
            return null;
        }

        int price = Views.Selected(stock: stock).Price;
        JsonElement request = JsonSerializer.SerializeToElement(value: new
        {
            Food = food,
            Quantity,
            UnitPrice = price,
        });
        return new CampWindowTerms(kind: SellKind, request: request, subject: food, quantity: Quantity, price: price);
    }

    private CampQuoteStock? _last;

    private int Count()
    {
        return _last is null || Food is null ? 0 : Views.Selected(stock: _last).Stock;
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
}
