// ReignBar.cs (subset 3.3 Interface)
//
// WHAT: the throne at a glance, above the family tree in "Generate people":
//      ◆ 1066          ◆ 1120                    the events (red: it did not work)
//   [Edwin  ][Osric    ][Godric ]     [Edmund ]  who RULED, in the dynasty's colour
//   House Alding      House Carrow               the dynasties that ruled
//   (a pale band "Occupation" or "Republic" stands where there is no throne)
//                       [Harold][Wulf  ]         who CLAIMED the throne under them:
//                               [Odo   ][Hugh ]  one lane for each line that claims it
//   ──┬───────┬──────────┬──────────┬────  years
// A click on a reign selects the person in the tree under it; a click on an
// event goes to its row.
//
// WHY LANES: the project owner wants to see all the lines at an event, those that claim the
// throne beside the one that rules. A line keeps its lane from its first claimant to its last.

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Media;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.ThroneHistories;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The reigns, claims and events along the years (see the file header).</summary>
internal sealed class ReignBar : UserControl
{
    private const double EventsHeight = 20;
    private const double ReignHeight = 30;
    private const double DynastyHeight = 20;
    private const double ClaimHeight = 20;
    private const double Gap = 3;

    private readonly Canvas canvas = new Canvas();
    private readonly Action<string> personPressed;
    private readonly Action<ThroneEvent> eventPressed;
    private ThroneHistory? history;
    private double from;
    private double until;

    /// <summary>Creates the bar, empty.</summary>
    /// <param name="personPressed">Called with a person's ID when their band is clicked.</param>
    /// <param name="eventPressed">Called with an event when its mark is clicked.</param>
    public ReignBar(Action<string> personPressed, Action<ThroneEvent> eventPressed)
    {
        this.personPressed = personPressed;
        this.eventPressed = eventPressed;
        Content = canvas;
        Height = EventsHeight + ReignHeight + DynastyHeight + YearBands.AxisHeight + Gap;
        SizeChanged += (sender, e) =>
        {
            if (e.WidthChanged)
            {
                Draw();
            }
        };
    }

    /// <summary>Shows a history.</summary>
    /// <param name="shown">The history.</param>
    /// <param name="first">The first year.</param>
    /// <param name="last">The last year.</param>
    public void Show(ThroneHistory shown, double first, double last)
    {
        history = shown;
        from = first;
        until = last;
        Draw();
    }

    private void Draw()
    {
        canvas.Children.Clear();
        double width = Bounds.Width;
        if (history == null || width < 50)
        {
            return;
        }

        TimelineView view = YearBands.Fitting(from, until, width);
        Dictionary<string, int> lanes = LanesOf(history.Spans);
        double claimsTop = EventsHeight + ReignHeight + DynastyHeight + Gap;
        List<(Control Band, double X, double Y)> bands = new List<(Control Band, double X, double Y)>();
        foreach (ThroneSpan span in history.Spans)
        {
            double x = view.X(span.From);
            Border band = MakeBand(span, view.X(span.Until) - x);
            bands.Add((band, x, span.Rules ? EventsHeight : claimsTop + (lanes[span.LineId] * (ClaimHeight + Gap))));
        }

        double axisTop = claimsTop + ((lanes.Count == 0 ? 0 : lanes.Values.Max() + 1) * (ClaimHeight + Gap));
        YearBands.DrawAxis(canvas, view, axisTop, width, EventsHeight);
        foreach ((Control band, double x, double y) in bands)
        {
            YearBands.Put(canvas, band, x, y);
        }

        DrawNoThrone(view);
        DrawDynasties(view);
        foreach (EventOutcome outcome in history.Outcomes)
        {
            DrawEvent(outcome, view.X(outcome.Event.Year));
        }

        Height = axisTop + YearBands.AxisHeight;
    }

    // Where there is no throne, a pale band says why in the place of the reigns.
    private void DrawNoThrone(TimelineView view)
    {
        foreach (ThroneEvent one in history!.Outcomes.Select(outcome => outcome.Event).Where(one => one.Kind == ThroneEventKind.NoThrone))
        {
            double end = Math.Min(one.TakenFrom, until);
            string years = one.EmptyUntil == null ? "from " + YearBands.Words(one.Year) + " on" : "from " + YearBands.Words(one.Year) + " to " + YearBands.Words(end);
            double x = view.X(one.Year);
            Border band = YearBands.Make(view.X(end) - x, ReignHeight, EventWords.InsteadOfThrone(one), null, EventWords.InsteadOfThrone(one) + " " + years + ": there is no ruler.", () => eventPressed(one));
            band.Opacity = 0.7;
            YearBands.Put(canvas, band, x, EventsHeight);
        }
    }

    // Under the reigns, the name of each dynasty where it begins, as far as it goes on.
    private void DrawDynasties(TimelineView view)
    {
        List<ThroneSpan> reigns = history!.Spans.Where(span => span.Rules).ToList();
        int first = 0;
        for (int i = 1; i <= reigns.Count; i++)
        {
            string? dynasty = DynastyOf(reigns[first]);
            if (i < reigns.Count && DynastyOf(reigns[i]) == dynasty)
            {
                continue;
            }

            double x = view.X(reigns[first].From);
            TextBlock name = new TextBlock
            {
                Text = history.Preview.FindLineage(dynasty)?.FullName ?? "No dynasty", MaxWidth = Math.Max(0, view.X(reigns[i - 1].Until) - x - 4),
                TextTrimming = TextTrimming.CharacterEllipsis, [!TextBlock.FontSizeProperty] = UiColours.Live(UiLetters.TinySize),
            };
            ToolTip.SetTip(name, name.Text);
            YearBands.Put(canvas, name, x + 2, EventsHeight + ReignHeight + 1);
            first = i;
        }
    }

    private string? DynastyOf(ThroneSpan span)
    {
        return history!.Preview.Find(span.PersonId)?.LineageId;
    }

    // The lane of each line that claims the throne, from the top: the first one whose last line is over when this one begins.
    private static Dictionary<string, int> LanesOf(IReadOnlyList<ThroneSpan> spans)
    {
        Dictionary<string, int> lanes = new Dictionary<string, int>();
        List<double> laneEnds = new List<double>();  // for each lane, where its last line ends
        foreach (IGrouping<string, ThroneSpan> line in spans.Where(span => !span.Rules).GroupBy(span => span.LineId))
        {
            double begins = line.Min(span => span.From);
            int lane = laneEnds.FindIndex(end => end <= begins);
            if (lane < 0)
            {
                lane = laneEnds.Count;
                laneEnds.Add(0);
            }

            laneEnds[lane] = line.Max(span => span.Until);
            lanes[line.Key] = lane;
        }

        return lanes;
    }

    private Border MakeBand(ThroneSpan span, double width)
    {
        CharacterBook book = history!.Preview;
        Character person = book.Find(span.PersonId)!;
        string years = YearBands.Words(span.From) + " to " + YearBands.Words(span.Until);
        string what = span.Rules ? "Ruled " + years : "Claimed the throne " + years + (span.IsLawful ? ", with the law on their side" : "");
        string tip = book.WholeNameOf(person) + "\n" + what;
        Border band = YearBands.Make(width, span.Rules ? ReignHeight : ClaimHeight, book.ShortNameOf(person), book.FindLineage(person.LineageId)?.Colour, tip,
            () => personPressed(person.Id));
        band.Opacity = span.Rules ? 1 : 0.8;
        return band;
    }

    private void DrawEvent(EventOutcome outcome, double x)
    {
        Rectangle mark = new Rectangle
        {
            Width = 10, Height = 10, RenderTransform = new RotateTransform(45), Cursor = new Cursor(StandardCursorType.Hand), Tag = outcome.Event,
        };
        UiColours.Paint(mark, Shape.FillProperty, outcome.Worked ? UiColours.FocusLineBrush : UiColours.ProblemTextBrush);
        ToolTip.SetTip(mark, YearBands.Words(outcome.Event.Year) + ": " + outcome.Words);
        mark.PointerPressed += (sender, e) => eventPressed(outcome.Event);
        YearBands.Put(canvas, mark, x - 5, 4);
        Line line = new Line { StartPoint = new Point(x, 15), EndPoint = new Point(x, EventsHeight + ReignHeight), StrokeThickness = 1, IsHitTestVisible = false };
        UiColours.Paint(line, Shape.StrokeProperty, outcome.Worked ? UiColours.FocusLineBrush : UiColours.ProblemTextBrush);
        canvas.Children.Add(line);
    }
}
