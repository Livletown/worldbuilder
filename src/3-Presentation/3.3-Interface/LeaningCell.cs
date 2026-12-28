// LeaningCell.cs (subset 3.3 Interface)
//
// WHAT: one box of the table "who likes which party": a bar that grows to the
// right when people like the party, to the left when they do not. The user
// clicks or drags in the box, or uses the arrow keys; from -3 to 3 by halves.
//
// WHY A BAR, not a number to type: a whole table of bars is read at a glance,
// and one click sets any strength. The boxes get narrower when there are many
// parties; the number is then written over a thin bar.
//
// A PALE BAR is a leaning that is not set in the year shown (YearsBar.cs): it is on its
// way between two years. A right click, or Space, sets it there as it is, or takes it back.

using System;
using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>A box of the table of leanings (see the file header).</summary>
internal sealed class LeaningCell : Control
{
    /// <summary>The strongest leaning.</summary>
    public const double Most = 3;

    /// <summary>The width of a box alone, and the most a column of the table needs.</summary>
    public const double UsualWidth = 76;

    /// <summary>The narrowest box that can still be read and aimed at.</summary>
    public const double LeastWidth = 34;

    private const double RoomForNumber = 64;  // from this width on, the number has its place beside the bar

    private const double Step = 0.5;
    private const double Edge = 5;  // the room at both ends, so that 3 and -3 are easy to reach
    private readonly string who;
    private readonly string what;
    private readonly Action<double> tried;
    private readonly Action<double> set;
    private double before;
    private double value;
    private bool pressed;
    private bool isPale;
    private bool isSetInYear;

    /// <summary>Creates the box.</summary>
    /// <param name="name">The control's own name.</param>
    /// <param name="value">The leaning now.</param>
    /// <param name="who">The people of the row. Example: "Workers".</param>
    /// <param name="what">The party of the column, or "" for the wish to vote.</param>
    /// <param name="tried">Called at each move of the mouse, to show the results.</param>
    /// <param name="set">Called when the button is let go.</param>
    public LeaningCell(string name, double value, string who, string what, Action<double> tried, Action<double> set)
    {
        Name = name;
        this.who = who;
        this.what = what;
        this.tried = tried;
        this.set = set;
        this.value = value;
        before = value;
        MinWidth = LeastWidth;
        MaxWidth = UsualWidth;
        Height = 22;
        Focusable = true;
        Cursor = new Cursor(StandardCursorType.Hand);
        ActualThemeVariantChanged += (sender, e) => InvalidateVisual();  // its colours are read while painting
        ShowWords();
    }

    /// <summary>Sets the leaning in the year shown as it is, or takes it back when it is set; null when settings do not change with time here.</summary>
    public Action? SetOrTakeBack { get; init; }

    /// <summary>True when the leaning is not set in the year shown (for tests).</summary>
    internal bool IsPale
    {
        get { return isPale; }
    }

    /// <summary>The leaning shown.</summary>
    public double Value
    {
        get { return value; }
    }

    /// <summary>Shows another leaning: the country has changed (Undo, for example).</summary>
    /// <param name="now">The leaning.</param>
    /// <param name="pale">True when it is not set in the year shown.</param>
    /// <param name="isInYear">True when the year shown is not the start.</param>
    public void Follow(double now, bool pale, bool isInYear)
    {
        if (!pressed && (now != value || now != before || pale != isPale || isSetInYear != (isInYear && !pale)))
        {
            isPale = pale;
            isSetInYear = isInYear && !pale;
            value = now;
            before = now;
            ShowWords();
            InvalidateVisual();
        }
    }

    /// <summary>Where to click for a leaning (for tests).</summary>
    /// <param name="wanted">From -3 to 3.</param>
    /// <returns>The place in the box.</returns>
    internal Point PlaceOf(double wanted)
    {
        double half = (Bounds.Width / 2) - Edge;
        return new Point((Bounds.Width / 2) + (half * wanted / Most), Bounds.Height / 2);
    }

    /// <inheritdoc/>
    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        IPen? line = IsFocused ? new Pen(UiColours.BrushOf(this, UiColours.FocusLineBrush), 2) : null;
        context.DrawRectangle(UiColours.BrushOf(this, UiColours.CardBrush), line, new Rect(Bounds.Size).Deflate(IsFocused ? 1 : 0), 3, 3);
        using (context.PushOpacity(0.5))
        {
            context.DrawRectangle(null, new Pen(UiColours.BrushOf(this, UiColours.LineBrush), 1), new Rect(Bounds.Size).Deflate(0.5), 3, 3);  // where the card is as white as the page
        }

        double middle = Bounds.Width / 2;
        bool isNarrow = Bounds.Width < RoomForNumber;
        double top = isNarrow && value != 0 ? Bounds.Height - 6 : 5;
        double bottom = isNarrow && value != 0 ? Bounds.Height - 2 : Bounds.Height - 5;
        context.DrawLine(new Pen(UiColours.BrushOf(this, UiColours.LineBrush), 1), new Point(middle, top), new Point(middle, bottom));
        if (value != 0)
        {
            double end = PlaceOf(value).X;
            IBrush bar = UiColours.BrushOf(this, value > 0 ? UiColours.LikeBrush : UiColours.DislikeBrush);
            using (context.PushOpacity(isPale && !pressed ? 0.45 : 1))
            {
                context.DrawRectangle(bar, null, new Rect(new Point(Math.Min(middle, end), top), new Point(Math.Max(middle, end), bottom)), 2, 2);
                DrawNumber(context, middle, isNarrow);
            }
        }
        else if (isSetInYear)
        {
            DrawNumber(context, middle, isNarrow);  // a 0 that is set must not look like one that is not
        }
    }

    /// <inheritdoc/>
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            pressed = true;
            Focus();
            e.Pointer.Capture(this);
            e.Handled = true;
            Move(e.GetPosition(this).X);
        }
        else if (e.GetCurrentPoint(this).Properties.IsRightButtonPressed && SetOrTakeBack != null)
        {
            e.Handled = true;
            SetOrTakeBack();
        }
    }

    /// <inheritdoc/>
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (pressed)
        {
            Move(e.GetPosition(this).X);
        }
    }

    /// <inheritdoc/>
    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (pressed)
        {
            pressed = false;
            e.Pointer.Capture(null);
            Save();
        }
    }

    /// <inheritdoc/>
    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        if (pressed)
        {
            pressed = false;  // something else took the mouse: the drag did not end here
            Show(before);
            tried(before);
        }
    }

    /// <inheritdoc/>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        if (e.Key == Key.Space && SetOrTakeBack != null)
        {
            e.Handled = true;
            SetOrTakeBack();
            return;
        }

        double? wanted = e.Key switch
        {
            Key.Right or Key.Add or Key.OemPlus => value + Step,
            Key.Left or Key.Subtract or Key.OemMinus => value - Step,
            Key.Delete or Key.Back or Key.D0 or Key.NumPad0 => 0,
            _ => null,
        };
        if (wanted == null || (e.KeyModifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0)
        {
            base.OnKeyDown(e);
            return;
        }

        e.Handled = true;
        Show(Math.Clamp(wanted.Value, -Most, Most));
        Save();
    }

    /// <inheritdoc/>
    protected override void OnGotFocus(FocusChangedEventArgs e)
    {
        base.OnGotFocus(e);
        InvalidateVisual();
    }

    /// <inheritdoc/>
    protected override void OnLostFocus(FocusChangedEventArgs e)
    {
        base.OnLostFocus(e);
        InvalidateVisual();
    }

    // The number is written in the free half, or over the thin bar: never on it.
    private void DrawNumber(DrawingContext context, double middle, bool isNarrow)
    {
        string text = (value > 0 ? "+" : value < 0 ? "−" : "") + Math.Abs(value).ToString("0.#", CultureInfo.InvariantCulture);
        FormattedText written = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(FontFamily.Default), 11, UiColours.BrushOf(this, UiColours.CardTextBrush));
        double left = isNarrow ? middle - (written.Width / 2) : value > 0 ? middle - written.Width - 4 : middle + 4;
        context.DrawText(written, new Point(left, isNarrow ? 1 : (Bounds.Height - written.Height) / 2));
    }

    private void Move(double x)
    {
        double half = (Bounds.Width / 2) - Edge;
        double exact = (x - (Bounds.Width / 2)) / half * Most;
        double wanted = Math.Clamp(Math.Round(exact / Step) * Step, -Most, Most);
        if (wanted != value)
        {
            Show(wanted);
            tried(wanted);
        }
    }

    private void Save()
    {
        if (value != before)
        {
            set(value);
        }
        else if (isPale)
        {
            SetOrTakeBack?.Invoke();  // the user chose the number it had: it is now set there
        }
    }

    private void Show(double wanted)
    {
        value = wanted;
        ShowWords();
        InvalidateVisual();
    }

    private void ShowWords()
    {
        string words = InWords() + (isPale ? " Not set in this year: it follows the years before and after." : "");
        ToolTip.SetTip(this, words);
        AutomationProperties.SetName(this, words);
    }

    private string InWords()
    {
        double strength = Math.Abs(value);
        if (what.Length == 0)
        {
            string often = strength == 0 ? "as often as usual" : (strength <= 1 ? "a little " : strength <= 2 ? "" : "much ") + (value > 0 ? "more often" : "less often");
            return who + ": vote " + often + ".";
        }

        string feeling = strength == 0 ? "neither like nor dislike" : (value > 0 ? "like" : "dislike");
        string much = strength == 0 ? "" : strength <= 1 ? " a little" : strength <= 2 ? "" : " a lot";
        return who + ": " + feeling + " " + what + much + ".";
    }
}
