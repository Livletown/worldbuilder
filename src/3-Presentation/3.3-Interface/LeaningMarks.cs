// LeaningMarks.cs (subset 3.3 Interface)
//
// WHAT: a folded trait in the table "who likes which party": one small upright mark
// for each of its values, at the place its bar would end in a box (LeaningCell.cs).
// Marks far apart mean that this trait divides people about this party; no mark,
// that it does not matter.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Worldbuilder.Model.Elections;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The leanings of all the values of a trait towards one party (see the file header).</summary>
internal sealed class LeaningMarks : Control
{
    private readonly List<double> leanings = new List<double>();

    private readonly IReadOnlyList<TraitValue> values;

    /// <summary>Creates the marks, none until <see cref="Show"/>.</summary>
    /// <param name="values">The values of the trait.</param>
    public LeaningMarks(IReadOnlyList<TraitValue> values)
    {
        this.values = values;
        MaxWidth = LeaningCell.UsualWidth;
        MinHeight = 22;
        Cursor = new Cursor(StandardCursorType.Hand);
        ActualThemeVariantChanged += (sender, e) => InvalidateVisual();  // its colours are read while painting
    }

    /// <summary>Shows the leanings.</summary>
    /// <param name="leaningOf">Gives the leaning of one value.</param>
    public void Show(Func<TraitValue, double> leaningOf)
    {
        leanings.Clear();
        List<string> words = new List<string>();
        foreach (TraitValue value in values)
        {
            double leaning = leaningOf(value);
            if (leaning != 0)
            {
                leanings.Add(leaning);
                words.Add(value.Name + " " + (leaning > 0 ? "+" : "−") + NumberField.Write(Math.Abs(leaning)));
            }
        }

        ToolTip.SetTip(this, words.Count == 0 ? "No difference between them. Click to unfold." : string.Join(", ", words));
        InvalidateVisual();
    }

    /// <inheritdoc/>
    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size));  // so that the whole place feels the mouse
        double middle = Bounds.Width / 2;
        double height = Bounds.Height / 2;
        context.DrawLine(new Pen(UiColours.BrushOf(this, UiColours.LineBrush), 1), new Point(3, height), new Point(Bounds.Width - 3, height));
        foreach (double leaning in leanings)
        {
            double x = middle + ((middle - 4) * leaning / LeaningCell.Most);
            context.DrawRectangle(UiColours.BrushOf(this, leaning > 0 ? UiColours.LikeBrush : UiColours.DislikeBrush), null, new Rect(x - 1.5, height - 6, 3, 12), 1, 1);
        }
    }
}
