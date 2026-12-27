// ShareBar.cs (subset 3.3 Interface)
//
// WHAT: one thin bar cut into coloured parts, as long as their shares: how the
// people divide into the values of a trait. Pointing at a part tells its name.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Worldbuilder.Model.ElectionRuns;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Presentation.Interface;

/// <summary>A bar of shares (see the file header).</summary>
internal sealed class ShareBar : Control
{
    private const double Gap = 2;  // between two parts: neighbours of similar colours stay apart
    private readonly IReadOnlyList<TraitValue> values;
    private readonly double[] shares;

    /// <summary>Creates the bar.</summary>
    /// <param name="values">The values, with their names and colours.</param>
    /// <param name="shares">The share of each, in any unit.</param>
    public ShareBar(IReadOnlyList<TraitValue> values, double[] shares)
    {
        this.values = values;
        this.shares = shares;
        Height = 10;
        MinWidth = 40;
        VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center;
        PointerMoved += (sender, e) => ToolTip.SetTip(this, NameAt(e.GetPosition(this).X));
    }

    /// <inheritdoc/>
    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size));  // without it, the gaps would not feel the mouse
        double left = 0;
        for (int i = 0; i < shares.Length; i++)
        {
            double width = WidthOf(i);
            if (width > Gap)
            {
                context.DrawRectangle(ColourButton.BrushOf(values[i].Colour), null, new Rect(left, 0, width - Gap, Bounds.Height), 2, 2);
            }

            left += width;
        }
    }

    private double Sum()
    {
        double sum = 0;
        foreach (double share in shares)
        {
            sum += share;
        }

        return sum;
    }

    private double WidthOf(int index)
    {
        double sum = Sum();
        return sum <= 0 ? 0 : Bounds.Width * shares[index] / sum;
    }

    private string? NameAt(double x)
    {
        double left = 0;
        for (int i = 0; i < shares.Length; i++)
        {
            left += WidthOf(i);
            if (x < left)
            {
                return values[i].Name + ": " + OutcomeWords.Percent(shares[i] / Sum());
            }
        }

        return null;
    }
}
