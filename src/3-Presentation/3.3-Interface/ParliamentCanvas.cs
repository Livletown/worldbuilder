// ParliamentCanvas.cs (subset 3.3 Interface)
//
// WHAT: draws the seats of a parliament view (format 1.24) on a
// card: one dot per seat, at the place ParliamentSeats gives (subset 1.11),
// in the colour ParliamentPicture gives (the member's group, or light grey
// for an empty seat). The drawing is made as large as the control allows,
// keeping its shape. Under the mouse, a seat gets a dark ring and the
// window is told who sits there (SeatPointed); a click on a seat with
// someone in it raises MemberClicked.
//
// WHY ONE CONTROL THAT PAINTS (Render) AND NOT ONE SHAPE PER SEAT: a
// parliament may have hundreds of seats (650 for some real ones); painting
// them in one pass is quick, and finding the seat under the mouse is a
// simple distance test over the list.
//
// WHY A CARD (the theme's card colour, as for the legend beside it): the
// seat colours come from the map's values and are seen best on a plain ground.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Parliaments;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Paints the seats of a parliament view (see the file header).</summary>
public sealed class ParliamentCanvas : Control
{
    private const double Padding = 18;

    private SeatPlan plan = ParliamentSeats.Make(0, ParliamentLook.Hemicycle, 0);
    private IReadOnlyList<FilledSeat> seats = new List<FilledSeat>();
    private bool square;
    private int pointed = -1;

    /// <summary>Creates an empty canvas.</summary>
    public ParliamentCanvas()
    {
        ClipToBounds = true;
        ActualThemeVariantChanged += (sender, e) => InvalidateVisual();  // its colours are read while painting
        MinHeight = 160;
        PointerMoved += (sender, e) => SetPointedSeat(SeatAt(e.GetPosition(this)));
        PointerExited += (sender, e) => SetPointedSeat(-1);
        PointerPressed += (sender, e) =>
        {
            int index = SeatAt(e.GetPosition(this));
            if (index >= 0 && seats[index].Member is Character member)
            {
                MemberClicked?.Invoke(this, member);
            }
        };
    }

    /// <summary>Raised with the seat under the mouse, or null when the mouse leaves the seats.</summary>
    public event EventHandler<FilledSeat?>? SeatPointed;

    /// <summary>Raised with the member of a clicked seat.</summary>
    public event EventHandler<Character>? MemberClicked;

    /// <summary>The seats shown, in the order they were filled.</summary>
    public IReadOnlyList<FilledSeat> Seats
    {
        get { return seats; }
    }

    /// <summary>Where the seats are drawn.</summary>
    public SeatPlan Plan
    {
        get { return plan; }
    }

    /// <summary>Shows a picture with a seat plan.</summary>
    /// <param name="picture">Who sits where (subset 1.11).</param>
    /// <param name="look">The function's look: layout, rows, seat shape.</param>
    public void Show(ParliamentPicture picture, ParliamentLook look)
    {
        ArgumentNullException.ThrowIfNull(picture);
        ArgumentNullException.ThrowIfNull(look);
        seats = picture.Seats;
        plan = ParliamentSeats.Make(seats.Count, look.Layout, look.Rows);
        square = look.SeatShape == ParliamentLook.SquareSeats;
        pointed = -1;
        InvalidateVisual();
    }

    /// <summary>
    /// The seat at a point of the control, or -1. Example: the centre of a
    /// seat gives that seat's index in <see cref="Seats"/>.
    /// </summary>
    /// <param name="point">A point in the control's pixels.</param>
    /// <returns>The seat's index, or -1 when no seat is there.</returns>
    public int SeatAt(Point point)
    {
        (double scale, double left, double top) = Fit();
        double radius = plan.SeatSize * scale / 2;
        for (int i = 0; i < plan.Seats.Count; i++)
        {
            double dx = point.X - (left + (plan.Seats[i].X * scale));
            double dy = point.Y - (top + (plan.Seats[i].Y * scale));
            bool inside = square
                ? Math.Abs(dx) <= radius && Math.Abs(dy) <= radius  // a square seat: its corners count too
                : (dx * dx) + (dy * dy) <= radius * radius;
            if (inside)
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>The centre of a seat in the control's pixels (tests use it to "click" a seat).</summary>
    /// <param name="index">The seat's index in <see cref="Seats"/>.</param>
    /// <returns>The point.</returns>
    public Point CentreOf(int index)
    {
        (double scale, double left, double top) = Fit();
        return new Point(left + (plan.Seats[index].X * scale), top + (plan.Seats[index].Y * scale));
    }

    /// <summary>The name of the theme's colour for a seat that has none of its own.</summary>
    /// <param name="empty">True for an empty seat.</param>
    /// <param name="noValue">True for a holder without a value in the colours shown.</param>
    /// <returns>A name of <see cref="UiColours"/>, or null: the seat has its group's colour.</returns>
    internal static string? ThemeColourOf(bool empty, bool noValue)
    {
        if (empty)
        {
            return UiColours.EmptySeatBrush;
        }

        return noValue ? UiColours.NoAnswerSeatBrush : null;
    }

    private IBrush SeatBrush(FilledSeat seat)
    {
        string? name = ThemeColourOf(seat.Member == null, seat.HasNoValue);
        return name != null
            ? UiColours.BrushOf(this, name)
            : new SolidColorBrush(Color.FromRgb(seat.Colour.Red, seat.Colour.Green, seat.Colour.Blue));
    }

    /// <inheritdoc />
    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        IPen cardPen = new Pen(UiColours.BrushOf(this, UiColours.CardLineBrush), 1);
        IPen seatPen = new Pen(UiColours.BrushOf(this, UiColours.SwatchLineBrush), 0.8);
        IPen pointedPen = new Pen(UiColours.BrushOf(this, UiColours.CardTextBrush), 2.2);
        context.DrawRectangle(UiColours.BrushOf(this, UiColours.CardBrush), cardPen, new Rect(Bounds.Size).Deflate(0.5), 8, 8);
        (double scale, double left, double top) = Fit();
        double size = plan.SeatSize * scale;
        for (int i = 0; i < plan.Seats.Count && i < seats.Count; i++)
        {
            Point centre = new Point(left + (plan.Seats[i].X * scale), top + (plan.Seats[i].Y * scale));
            IBrush fill = SeatBrush(seats[i]);
            IPen pen = i == pointed ? pointedPen : seatPen;
            if (square)
            {
                context.DrawRectangle(fill, pen, new Rect(centre.X - (size / 2), centre.Y - (size / 2), size, size), size * 0.12, size * 0.12);
            }
            else
            {
                context.DrawEllipse(fill, pen, centre, size / 2, size / 2);
            }
        }
    }

    // The scale and the top-left corner that fit the plan in the control, centred.
    private (double Scale, double Left, double Top) Fit()
    {
        double width = Math.Max(1, Bounds.Width - (2 * Padding));
        double height = Math.Max(1, Bounds.Height - (2 * Padding));
        double scale = Math.Min(width / plan.Width, height / plan.Height);
        double left = Padding + ((width - (plan.Width * scale)) / 2);
        double top = Padding + ((height - (plan.Height * scale)) / 2);
        return (scale, left, top);
    }

    // Rings the seat under the mouse and tells the window.
    private void SetPointedSeat(int index)
    {
        if (index == pointed)
        {
            return;
        }

        pointed = index;
        InvalidateVisual();
        SeatPointed?.Invoke(this, index >= 0 && index < seats.Count ? seats[index] : null);
    }
}
