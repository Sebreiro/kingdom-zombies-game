using System;
using System.Collections.Immutable;
using Godot;
using KingdomZombies.Foundation.Inventory;
using KingdomZombies.Foundation.Session;
using KingdomZombies.Foundation.Style;
using KingdomZombies.Proofs;
using Model = KingdomZombies.Foundation.Camp.FoundationCampInteraction;
using Quote = KingdomZombies.Foundation.Camp.FoundationCampQuote;
using Rect = KingdomZombies.Foundation.Inventory.InventoryModelRect;

namespace KingdomZombies.Foundation.Camp.Tabs;

/// <summary>
/// Presents the Food sales tab (D-10 to D-14) in the content frame: the fixed food list on the left and the live quote
/// on the right. The engine-free <see cref="FoundationCampQuote"/> decides every text and enabled flag; this tab
/// builds persistent controls once per content build and updates them in place, so focus and typing survive updates.
/// </summary>
internal sealed class CampFoodTab
{
    internal CampFoodTab(FoundationCampWindow owner, MainThreadGateway gateway, FoundationCampLayout layout,
            FoundationCampCopy copy, Model model)
    {
        _owner = owner;
        _gateway = gateway;
        _layout = layout;
        _copy = copy;
        _model = model;
    }

    /// <summary>Gets the sales quote, which the window observation reads and the window resets and settles.</summary>
    internal FoundationCampQuote FoodQuote => _quote;

    /// <summary>Gets the Food view of the last update, whose feedback ID the window observation records.</summary>
    internal CampQuoteView? FoodView => _foodView;

    /// <summary>
    /// Builds the Food sales controls at the UI-SPEC content-local frames (content origin at screen (24, 160)), in
    /// focus order: the food list, then the quote column with the quantity row and Sell. Then it fills them.
    /// </summary>
    internal void DrawFood(Control content)
    {
        _gateway.RequireThread();
        _food = new FoodControls
        {
            Heading = _layout.TextAt(content: content, name: "FoodHeading", at: new Rect(x: FoodLeft, y: 0,
                    width: ColumnWidth, height: 36), heading: true),
            StashMoney = _layout.TextAt(content: content, name: "StashMoney", at: new Rect(x: FoodLeft, y: 40,
                    width: ColumnWidth, height: 24), heading: false),
            Rows = DrawFoodRows(content: content),
            EmptyHeading = _layout.TextAt(content: content, name: "FoodEmptyHeading", at: new Rect(x: FoodLeft,
                    y: EmptyTop, width: ColumnWidth, height: 36), heading: true),
            EmptyBody = _layout.TextAt(content: content, name: "FoodEmptyBody", at: new Rect(x: FoodLeft,
                    y: EmptyTop + 40, width: ColumnWidth, height: 48), heading: false),
            SellHeading = _layout.TextAt(content: content, name: "SellHeading", at: QuoteAt(top: 0, height: 36),
                    heading: true),
            InStash = _layout.TextAt(content: content, name: "InStash", at: QuoteAt(top: 40, height: 24),
                    heading: false),
            Caption = QuantityCaption(content: content),
            Decrease = Stepper(content: content, name: "QuantityDecrease", action: DecreaseQuantity),
            Field = QuantityField(content: content),
            Increase = Stepper(content: content, name: "QuantityIncrease", action: IncreaseQuantity),
            Max = Stepper(content: content, name: "QuantityMax", action: MaxQuantity),
            UnitPrice = _layout.TextAt(content: content, name: "UnitPrice", at: QuoteAt(top: 136, height: 24),
                    heading: false),
            Proceeds = _layout.TextAt(content: content, name: "Proceeds", at: QuoteAt(top: 160, height: 24),
                    heading: false),
            After = _layout.TextAt(content: content, name: "StashAfter", at: QuoteAt(top: 184, height: 24),
                    heading: false),
            Sell = _layout.ButtonAt(parent: content, name: "SellButton", text: "", at: new Rect(x: QuoteLeft,
                    y: SellTop, width: 0, height: RowHeight), action: SellQuote),
            Note = _layout.TextAt(content: content, name: "ProceedsNote", at: QuoteAt(top: 280, height: 24),
                    heading: false),
            Feedback = _layout.TextAt(content: content, name: "SaleFeedback", at: QuoteAt(top: 312, height: 72),
                    heading: false),
        };
        foreach (Label quiet in new[] { _food.EmptyBody, _food.UnitPrice, _food.Note })
        {
            quiet.ThemeTypeVariation = "QuietLabel";
        }

        UpdateFood();
    }

    /// <summary>
    /// Reads the current committed stock, lets the quote apply it (default selection, clamp) and writes the view into
    /// the persistent controls. Without a stash view (the opening line shows) nothing changes.
    /// </summary>
    internal void UpdateFood()
    {
        if (_food is not { } food || CampQuoteReader.Read(readback: Readback, epoch: Epoch) is not { } stock)
        {
            return;
        }

        _stock = stock;
        _quote.Observe(stock: stock);
        CampQuoteView view = _quote.Views.Build(copy: _copy, stock: stock,
                result: _model.Requests.Result(tab: CampWindowTab.Food, now: Now), inFlight: _model.InFlight, now: Now);
        _foodView = view;
        ApplyFoodList(food: food, view: view);
        ApplyQuote(food: food, view: view);
    }

    /// <summary>
    /// Steps Escape out of the quantity field (E168): while the field holds the focus, the quote restores its last
    /// valid value into it and the tab updates; the window then releases the focus.
    /// </summary>
    internal void LeaveQuantity(Control? focused)
    {
        _gateway.RequireThread();
        if (_food is { } food && ReferenceEquals(objA: focused, objB: food.Field))
        {
            _quote.Restore();
            food.Field.Text = _quote.Text;
            UpdateFood();
        }
    }

    /// <summary>Forgets the controls of the last content build when the content is rebuilt or removed.</summary>
    internal void ForgetControls()
    {
        _food = null;
    }

    private const int FoodLeft = 16;
    private const int QuoteLeft = 512;
    private const int ColumnWidth = 480;

    /// <summary>Where the name of a food starts in its row, right of the picture.</summary>
    private const int TextLeft = 48;
    private const int QuoteWidth = 704;
    private const int FoodRowTop = 80;
    private const int FoodRowPitch = 56;
    private const int RowHeight = 48;
    private const int QuantityTop = 72;
    private const int SellTop = 224;
    private readonly FoundationCampWindow _owner;
    private readonly MainThreadGateway _gateway;
    private readonly FoundationCampLayout _layout;
    private readonly FoundationCampCopy _copy;
    private readonly Model _model;
    private readonly FoundationCampQuote _quote = new();
    private FoodControls? _food;
    private CampQuoteStock? _stock;
    private CampQuoteView? _foodView;

    private FoundationRunReadback? Readback => _owner.Readback;
    private long Epoch => _owner.Epoch;
    private long Now => _owner.Now;
    private FoundationInventoryArt? Art => _owner.Art;

    /// <summary>Gets the top of the empty heading, 8 px below the last food row.</summary>
    private static int EmptyTop => FoodRowTop + (Quote.Foods.Length * FoodRowPitch) + 8;

    /// <summary>
    /// Builds the 48 px food rows in the fixed order, 8 px apart: toggle buttons in one ButtonGroup with the
    /// SelectedButton variation, each holding a 32 px icon, the name at 20 px and the stock-and-price line.
    /// </summary>
    private ImmutableDictionary<string, FoodRow> DrawFoodRows(Control content)
    {
        _gateway.RequireThread();
        var group = new ButtonGroup();
        ImmutableDictionary<string, FoodRow>.Builder rows = ImmutableDictionary.CreateBuilder<string, FoodRow>(
                keyComparer: StringComparer.Ordinal);
        for (int index = 0; index < Quote.Foods.Length; index++)
        {
            (string id, _) = Quote.Foods[index];
            var row = new Button
            {
                Name = "Food_" + id,
                ToggleMode = true,
                ButtonGroup = group,
                ThemeTypeVariation = "SelectedButton",
                ClipContents = true,
            };
            _layout.Put(control: row, frame: new Rect(x: FoodLeft, y: FoodRowTop + index * FoodRowPitch,
                    width: ColumnWidth, height: RowHeight));
            content.AddChild(node: row);
            row.Pressed += () => SelectFood(food: id);
            _layout.Hovered(button: row);
            var image = new TextureRect
            {
                Name = "Icon",
                MouseFilter = Control.MouseFilterEnum.Ignore,
                TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                Size = new Vector2(x: 32, y: 32),
                Texture = Art?.Icon(definition: id),
            };
            row.AddChild(node: image);
            Label name = _layout.Caption(parent: row, text: "", height: RowHeight);
            name.Name = "Name";
            name.AddThemeFontSizeOverride(name: "font_size", fontSize: 20);
            Label detail = _layout.Caption(parent: row, text: "", height: RowHeight);
            detail.Name = "Detail";
            detail.ThemeTypeVariation = "QuietLabel";
            rows.Add(key: id, value: new FoodRow(button: row, icon: image, name: name, detail: detail));
        }

        return rows.ToImmutable();
    }

    private Label QuantityCaption(Control content)
    {
        _gateway.RequireThread();
        Label caption = _layout.Caption(parent: content, text: "", height: RowHeight);
        caption.Name = "QuantityCaption";
        caption.AddThemeFontSizeOverride(name: "font_size", fontSize: 20);
        return caption;
    }

    /// <summary>The digits-only quantity field: 96 x 48, select all on focus, at most nine characters.</summary>
    private LineEdit QuantityField(Control content)
    {
        _gateway.RequireThread();
        var field = new LineEdit
        {
            Name = "QuantityField",
            SelectAllOnFocus = true,
            MaxLength = Quote.MaximumDigits,
            Size = new Vector2(x: 96, y: RowHeight),
        };
        field.AddThemeConstantOverride(name: "minimum_character_width", constant: 2);
        content.AddChild(node: field);
        field.TextChanged += TypeQuantity;
        field.TextSubmitted += ApplyQuantity;
        return field;
    }

    private Button Stepper(Control content, string name, Action action)
    {
        _gateway.RequireThread();
        return _layout.ButtonAt(parent: content, name: name, text: "", at: new Rect(x: QuoteLeft, y: QuantityTop,
                width: RowHeight, height: RowHeight), action: action);
    }

    private void ApplyFoodList(FoodControls food, CampQuoteView view)
    {
        _gateway.RequireThread();
        food.Heading.Text = view.Heading;
        food.StashMoney.Text = view.StashMoney;
        foreach (CampQuoteFoodRow line in view.Rows)
        {
            FoodRow row = food.Rows[line.Food];
            row.Button.SetPressedNoSignal(pressed: StringComparer.Ordinal.Equals(x: line.Food, y: _quote.Food));
            row.Button.AccessibilityName = line.Name;
            RowLimit.Write(control: row.Name, text: line.Name, height: RowHeight, gateway: _gateway);
            RowLimit.Write(control: row.Detail, text: line.Detail, height: RowHeight, gateway: _gateway);
            RowLimit.Share(controls: [row.Name, row.Detail], room: ColumnWidth - TextLeft - 8, gateway: _gateway);
            _layout.Flow(left: TextLeft, top: 0, height: RowHeight, controls: [row.Name, row.Detail]);
            row.Icon.Position = new Vector2(x: 8, y: 8);
        }

        food.EmptyHeading.Text = view.EmptyHeading ?? "";
        food.EmptyHeading.Visible = view.EmptyHeading is not null;
        food.EmptyBody.Text = view.EmptyBody ?? "";
        food.EmptyBody.Visible = view.EmptyBody is not null;
    }

    /// <summary>
    /// Writes the quote column. The field text is written only when it differs from the view, so an edit in progress
    /// is never overwritten; the quantity row and Sell are re-flowed from their real minimum sizes.
    /// </summary>
    private void ApplyQuote(FoodControls food, CampQuoteView view)
    {
        _gateway.RequireThread();
        food.SellHeading.Text = view.SellHeading;
        food.InStash.Text = view.InStash;
        food.Caption.Text = view.QuantityCaption;
        ApplyStepper(button: food.Decrease, stepper: view.Decrease, width: RowHeight);
        ApplyStepper(button: food.Increase, stepper: view.Increase, width: RowHeight);
        ApplyStepper(button: food.Max, stepper: view.Max, width: 0);
        if (!StringComparer.Ordinal.Equals(x: food.Field.Text, y: view.QuantityText))
        {
            food.Field.Text = view.QuantityText;
        }

        food.Field.Editable = view.FieldEnabled;
        food.Caption.Size = new Vector2(x: 0, y: RowHeight);
        Control[] quantity = [food.Caption, food.Decrease, food.Field, food.Increase, food.Max];
        RowLimit.Share(controls: quantity, room: QuoteWidth, gateway: _gateway);
        _layout.Flow(left: QuoteLeft, top: QuantityTop, height: RowHeight, controls: quantity);
        food.UnitPrice.Text = view.UnitPrice;
        food.Proceeds.Text = view.Proceeds;
        food.After.Text = view.After;
        food.Sell.Disabled = !view.SellEnabled;
        RowLimit.Write(control: food.Sell, text: view.Sell, height: RowHeight, gateway: _gateway);
        RowLimit.Apply(control: food.Sell, width: QuoteWidth, gateway: _gateway);
        _layout.Flow(left: QuoteLeft, top: SellTop, height: RowHeight, controls: [food.Sell]);
        food.Note.Text = view.Note;
        food.Feedback.Text = view.Feedback ?? "";
    }

    private void ApplyStepper(Button button, CampQuoteStepper stepper, int width)
    {
        _gateway.RequireThread();
        button.Text = stepper.Text;
        button.TooltipText = stepper.Tooltip;
        button.AccessibilityName = stepper.Tooltip;
        button.Disabled = !stepper.Enabled;
        button.Size = new Vector2(x: width, y: RowHeight);
    }

    private void SelectFood(string food)
    {
        _owner.Sounds.Add(key: "ui-confirm");
        _model.Requests.Dismiss(tab: CampWindowTab.Food);
        _quote.Select(food: food);
        UpdateFood();
    }

    private void DecreaseQuantity()
    {
        _model.Requests.Dismiss(tab: CampWindowTab.Food);
        _quote.Decrease();
        UpdateFood();
    }

    private void IncreaseQuantity()
    {
        _model.Requests.Dismiss(tab: CampWindowTab.Food);
        _quote.Increase();
        UpdateFood();
    }

    private void MaxQuantity()
    {
        _model.Requests.Dismiss(tab: CampWindowTab.Food);
        _quote.Max();
        UpdateFood();
    }

    /// <summary>Keeps only the digits the quote accepts and writes the cleaned text back with its caret.</summary>
    private void TypeQuantity(string text)
    {
        _gateway.RequireThread();
        _model.Requests.Dismiss(tab: CampWindowTab.Food);
        string cleaned = _quote.Type(text: text);
        if (_food?.Field is { } field && !StringComparer.Ordinal.Equals(x: field.Text, y: cleaned))
        {
            int caret = field.CaretColumn;
            field.Text = cleaned;
            field.CaretColumn = Math.Min(val1: caret, val2: cleaned.Length);
        }

        UpdateFood();
    }

    /// <summary>Enter in the quantity field applies a valid value; it never sells.</summary>
    private void ApplyQuantity(string text)
    {
        _model.Requests.Dismiss(tab: CampWindowTab.Food);
        _ = _quote.Type(text: text);
        _quote.Apply();
        UpdateFood();
    }

    /// <summary>Submits exactly the visible quote through the window's single Submit path (D-11, D-12).</summary>
    private void SellQuote()
    {
        _model.Requests.Dismiss(tab: CampWindowTab.Food);
        if (_stock is { } stock)
        {
            _owner.Submit(tab: CampWindowTab.Food, terms: _quote.Terms(stock: stock));
        }
    }

    private static Rect QuoteAt(int top, int height)
    {
        return new Rect(x: QuoteLeft, y: top, width: QuoteWidth, height: height);
    }

    /// <summary>Holds one food row's persistent controls.</summary>
    private sealed class FoodRow
    {
        internal FoodRow(Button button, TextureRect icon, Label name, Label detail)
        {
            Button = button;
            Icon = icon;
            Name = name;
            Detail = detail;
        }

        internal Button Button { get; }
        internal TextureRect Icon { get; }
        internal Label Name { get; }
        internal Label Detail { get; }
    }

    /// <summary>Holds the Food sales tab's persistent controls for one content build.</summary>
    private sealed class FoodControls
    {
        internal required Label Heading { get; init; }
        internal required Label StashMoney { get; init; }
        internal required ImmutableDictionary<string, FoodRow> Rows { get; init; }
        internal required Label EmptyHeading { get; init; }
        internal required Label EmptyBody { get; init; }
        internal required Label SellHeading { get; init; }
        internal required Label InStash { get; init; }
        internal required Label Caption { get; init; }
        internal required Button Decrease { get; init; }
        internal required LineEdit Field { get; init; }
        internal required Button Increase { get; init; }
        internal required Button Max { get; init; }
        internal required Label UnitPrice { get; init; }
        internal required Label Proceeds { get; init; }
        internal required Label After { get; init; }
        internal required Button Sell { get; init; }
        internal required Label Note { get; init; }
        internal required Label Feedback { get; init; }
    }
}
