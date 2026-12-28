// FieldBoxes.cs (subset 3.3 Interface)
//
// WHAT: two small boxes for one setting: NumberField for a number and TextField
// for a name. What is typed counts when Enter is pressed or the box is left;
// something that is not a number, or an empty name, is put back as it was.
//
// WHY NOT AT EACH LETTER: typing 1950 would otherwise first set the years 1, 19
// and 195, each one an undo step and a new simulation.

using System;
using System.Globalization;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;

namespace Worldbuilder.Presentation.Interface;

/// <summary>A box for a name (see the file header).</summary>
internal class TextField : TextBox
{
    private readonly Action<string> set;
    private string before;

    /// <summary>Creates the box.</summary>
    /// <param name="name">The control's own name, so that the keyboard finds it again (ElectionsPage.cs).</param>
    /// <param name="text">What it holds.</param>
    /// <param name="set">Called with the new text.</param>
    public TextField(string name, string text, Action<string> set)
    {
        Name = name;
        Text = text;
        before = text;
        this.set = set;
        MinHeight = 28;
        Padding = new Avalonia.Thickness(6, 3);
        VerticalContentAlignment = VerticalAlignment.Center;
    }

    /// <summary>True when an empty box means "none"; otherwise what was there before comes back.</summary>
    public bool MayBeEmpty { get; init; }

    /// <summary>It looks like any other text box.</summary>
    protected override Type StyleKeyOverride => typeof(TextBox);

    /// <summary>What is written in place of what was typed; null when it cannot be used.</summary>
    /// <param name="typed">What was typed, without spaces around it.</param>
    /// <returns>The text to keep.</returns>
    protected virtual string? Checked(string typed)
    {
        return typed.Length == 0 && !MayBeEmpty ? null : typed;
    }

    /// <inheritdoc/>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        if (e.Key == Key.Enter)
        {
            Save();
            SelectAll();
            e.Handled = true;
            return;
        }

        if (e.Key == Key.Escape && Text != before)
        {
            Text = before;  // Escape first forgets the typing; pressed again, it may close the window
            e.Handled = true;
            return;
        }

        base.OnKeyDown(e);
    }

    /// <inheritdoc/>
    protected override void OnLostFocus(FocusChangedEventArgs e)
    {
        base.OnLostFocus(e);
        Save();
    }

    private void Save()
    {
        string? kept = Checked((Text ?? "").Trim());
        if (kept == null || kept == before)
        {
            Text = before;
            return;
        }

        before = kept;
        Text = kept;
        set(kept);
    }
}

/// <summary>A box for a number (see the file header).</summary>
internal sealed class NumberField : TextField
{
    private readonly double low;
    private readonly double high;
    private readonly bool whole;

    /// <summary>Creates the box.</summary>
    /// <param name="name">The control's own name.</param>
    /// <param name="value">The number it holds.</param>
    /// <param name="low">The lowest number allowed; a lower one becomes this one.</param>
    /// <param name="high">The highest number allowed.</param>
    /// <param name="set">Called with the new number.</param>
    /// <param name="whole">True for numbers without decimals.</param>
    /// <param name="width">The width of the box.</param>
    public NumberField(string name, double value, double low, double high, Action<double> set, bool whole = false, double width = 64)
        : base(name, Write(value), text => set(Read(text, whole) ?? 0))
    {
        this.low = low;
        this.high = high;
        this.whole = whole;
        Width = width;
        MinWidth = 0;
        HorizontalContentAlignment = HorizontalAlignment.Right;
    }

    /// <summary>A number as it is written: 20 000 000, or 0.35. The space between thousands reads the same in every language.</summary>
    /// <param name="value">The number.</param>
    /// <returns>The text.</returns>
    public static string Write(double value)
    {
        string text = value.ToString("#,0.####", CultureInfo.InvariantCulture);
        return Math.Abs(value) < 10_000 ? text.Replace(",", "", StringComparison.Ordinal) : text.Replace(',', ' ');
    }

    /// <summary>Reads what was typed. "1,5" and "1.5" are the same; "20,000,000" and "20 000 000" too.</summary>
    /// <param name="text">The text.</param>
    /// <param name="whole">True when no decimals are wanted: a comma then always separates thousands.</param>
    /// <returns>The number, or null when it is not one.</returns>
    public static double? Read(string text, bool whole)
    {
        ArgumentNullException.ThrowIfNull(text);
        string plain = text.Replace(" ", "", StringComparison.Ordinal).Replace("\u00A0", "", StringComparison.Ordinal).Replace("\u202F", "", StringComparison.Ordinal);
        plain = plain.TrimEnd('%');
        bool isDecimalComma = !whole && plain.Split(',').Length == 2 && !plain.Contains('.', StringComparison.Ordinal);
        plain = plain.Replace(",", isDecimalComma ? "." : "", StringComparison.Ordinal);
        if (!double.TryParse(plain, NumberStyles.Float, CultureInfo.InvariantCulture, out double value) || !double.IsFinite(value))
        {
            return null;
        }

        return whole ? Math.Round(value) : value;
    }

    /// <inheritdoc/>
    protected override string? Checked(string typed)
    {
        double? value = Read(typed, whole);
        return value == null ? null : Write(Math.Clamp(value.Value, low, high));
    }
}
