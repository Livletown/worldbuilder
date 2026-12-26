// DateBoxes.cs (subset 3.3 Interface)
//
// WHAT: the two boxes for one character date (format 1.13): the number on
// the history's scale ("1032") and an optional text shown instead
// ("c. 1032"), side by side; TryRead turns them back into a CharacterDate.
//
// WHY ITS OWN SMALL CLASS: births, deaths, marriages and divorces all use
// the same two boxes and the same reading rules.

using System;
using Avalonia.Controls;
using Avalonia.Layout;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The number and text boxes of one character date (see the file header).</summary>
public sealed class DateBoxes
{
    private readonly TextBox number;
    private readonly TextBox text;

    /// <summary>Creates the boxes, filled with a date.</summary>
    /// <param name="date">The date shown at first.</param>
    public DateBoxes(CharacterDate date)
    {
        ArgumentNullException.ThrowIfNull(date);
        number = new TextBox
        {
            Text = date.Number == null ? "" : CharacterDate.NumberText(date.Number.Value),
            PlaceholderText = "number",
            Width = 90,
        };
        ToolTip.SetTip(number, "A number on the same scale as the history's dates (for example 1032). It tells who is alive at the date shown.");
        text = new TextBox { Text = date.Text, PlaceholderText = "shown as", Width = 140 };
        ToolTip.SetTip(text, "Shown instead of the number, for example \"c. 1032\" or \"spring 1032\".");
        Row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        Row.Children.Add(number);
        Row.Children.Add(text);
        Row.Children.Add(new InfoButton("First box: a number on the scale of the history's dates, such as 1032. It tells who is alive at the date shown.\n\nSecond box: words shown instead of the number, such as \"c. 1032\". It can stay empty."));
    }

    /// <summary>The two boxes side by side, to put in a window.</summary>
    public StackPanel Row { get; }

    /// <summary>Reads the boxes.</summary>
    /// <param name="date">The date typed (unknown when both boxes are empty).</param>
    /// <returns>False when the number box holds something that is not a number.</returns>
    public bool TryRead(out CharacterDate date)
    {
        date = CharacterDate.Unknown;
        if (!CharacterDate.TryReadNumber(number.Text ?? "", out double? read))
        {
            return false;
        }

        date = new CharacterDate(read, text.Text ?? "");
        return true;
    }
}
