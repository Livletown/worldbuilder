// SeatArc.cs (subset 3.3 Interface)
//
// WHAT: the seats won in an election, as a half circle of coloured dots: each
// party sits together, in the order of the page Parties. Pointing at a seat
// tells its party.
//
// WHY NOT ParliamentCanvas: that one shows the people who hold an office of the
// map. Here nobody sits yet, only parties. Both place the seats with the same
// code (ParliamentSeats, subset 1.11).

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.ElectionRuns;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.Parliaments;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The seats of an election (see the file header).</summary>
internal sealed class SeatArc : Control
{
    private readonly SeatPlan plan;
    private readonly List<Party> sitting = new List<Party>();  // the party of each seat, from left to right
    private readonly ElectionOutcome outcome;

    /// <summary>Creates the picture.</summary>
    /// <param name="society">The country.</param>
    /// <param name="outcome">The result.</param>
    public SeatArc(Society society, ElectionOutcome outcome)
    {
        this.outcome = outcome;
        foreach (PartyScore score in outcome.Scores)
        {
            for (int i = 0; i < score.Seats && society.FindParty(score.PartyId) is Party party; i++)
            {
                sitting.Add(party);
            }
        }

        plan = ParliamentSeats.Make(sitting.Count, ParliamentLook.Hemicycle, 0);
        ActualThemeVariantChanged += (sender, e) => InvalidateVisual();  // its colours are read while painting
        PointerMoved += (sender, e) => ToolTip.SetTip(this, NameAt(e.GetPosition(this)));
    }

    /// <inheritdoc/>
    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size));
        (double scale, double left, double top) = Fit();
        double radius = plan.SeatSize * scale / 2;
        Dictionary<string, IBrush> brushes = new Dictionary<string, IBrush>();
        for (int i = 0; i < plan.Seats.Count; i++)
        {
            Party party = sitting[i];
            if (!brushes.TryGetValue(party.Id, out IBrush? brush))
            {
                brush = ColourButton.BrushOf(party.Colour);
                brushes[party.Id] = brush;
            }

            context.DrawEllipse(brush, null, new Point(left + (plan.Seats[i].X * scale), top + (plan.Seats[i].Y * scale)), radius, radius);
        }

        FormattedText count = new FormattedText(outcome.Seats.ToString(System.Globalization.CultureInfo.InvariantCulture), System.Globalization.CultureInfo.InvariantCulture,
            FlowDirection.LeftToRight, new Typeface(Avalonia.Controls.Documents.TextElement.GetFontFamily(this), FontStyle.Normal, FontWeight.SemiBold), 18, UiColours.BrushOf(this, UiColours.CardTextBrush));
        context.DrawText(count, new Point((Bounds.Width - count.Width) / 2, Bounds.Height - count.Height));
    }

    private (double Scale, double Left, double Top) Fit()
    {
        double scale = Math.Min(Bounds.Width / plan.Width, Bounds.Height / plan.Height);
        return (scale, (Bounds.Width - (plan.Width * scale)) / 2, (Bounds.Height - (plan.Height * scale)) / 2);
    }

    private string? NameAt(Point at)
    {
        (double scale, double left, double top) = Fit();
        for (int i = 0; i < plan.Seats.Count; i++)
        {
            double dx = at.X - left - (plan.Seats[i].X * scale);
            double dy = at.Y - top - (plan.Seats[i].Y * scale);
            double reach = plan.SeatSize * scale / 2 / ParliamentSeats.SeatFill;  // the gaps between seats count too
            if ((dx * dx) + (dy * dy) <= reach * reach)
            {
                return sitting[i].Name + ": " + outcome.ScoreOf(sitting[i].Id)!.Seats + " of " + outcome.Seats + " seats";
            }
        }

        return null;
    }
}
