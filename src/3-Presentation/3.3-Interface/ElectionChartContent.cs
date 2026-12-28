// ElectionChartContent.cs (subset 3.3 Interface)
//
// WHAT: what the chart of the Elections window draws, taken from a history: how
// people would vote, the seats won, who takes part, how many people there are, or
// how a trait changes.

using System;
using System.Collections.Generic;
using Avalonia.Media;
using Worldbuilder.Model.ElectionRuns;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Presentation.Interface;

/// <summary>One line: its name, its colour, and its values at some cycles (NaN: a hole).</summary>
/// <param name="Name">What is written at its end.</param>
/// <param name="Colour">Its colour.</param>
/// <param name="Points">Its values, in the order of the cycles.</param>
internal sealed record ChartLine(string Name, Color Colour, IReadOnlyList<(int Cycle, double Value)> Points)
{
    /// <summary>The value at a cycle.</summary>
    /// <param name="cycle">The cycle.</param>
    /// <param name="orBefore">True when a value holds until the next one (seats).</param>
    /// <returns>The value; NaN when there is none.</returns>
    public double ValueAt(int cycle, bool orBefore)
    {
        double value = double.NaN;
        foreach ((int at, double one) in Points)
        {
            if (at == cycle || (orBefore && at < cycle))
            {
                value = one;
            }
        }

        return value;
    }
}

/// <summary>A dot of a published poll.</summary>
/// <param name="Line">The place of its party among the lines.</param>
/// <param name="Cycle">When.</param>
/// <param name="Value">How much.</param>
internal sealed record ChartDot(int Line, int Cycle, double Value);

/// <summary>What the chart draws (see the file header).</summary>
internal sealed record ElectionChartContent
{
    /// <summary>An empty chart.</summary>
    public static readonly ElectionChartContent Nothing = new ElectionChartContent();

    /// <summary>What the chart can show about an election, before the traits.</summary>
    public static readonly IReadOnlyList<string> UsualViews = new List<string> { "How people would vote", "Seats won", "Who takes part", "Number of people" };

    // Two neutral colours for lines that belong to no party.
    private static readonly Color First = ColourOf(ElectionColours.At(0));
    private static readonly Color Second = ColourOf(ElectionColours.At(3));

    /// <summary>The lines.</summary>
    public IReadOnlyList<ChartLine> Lines { get; init; } = new List<ChartLine>();

    /// <summary>The published polls.</summary>
    public IReadOnlyList<ChartDot> Dots { get; init; } = new List<ChartDot>();

    /// <summary>When elections were held.</summary>
    public IReadOnlyList<int> ElectionCycles { get; init; } = new List<int>();

    /// <summary>When the events of the user happened.</summary>
    public IReadOnlyList<int> EventCycles { get; init; } = new List<int>();

    /// <summary>The highest number of the scale.</summary>
    public double Top { get; init; } = 1;

    /// <summary>True when a value holds until the next one: the line goes by steps.</summary>
    public bool IsSteps { get; init; }

    /// <summary>The last cycle.</summary>
    public int LastCycle { get; init; }

    /// <summary>Gives the year of a cycle.</summary>
    public Func<int, double> YearOf { get; init; } = cycle => cycle;

    /// <summary>Writes a value of the scale.</summary>
    public Func<double, string> Write { get; init; } = NumberField.Write;

    /// <summary>The first line of the card that follows the mouse.</summary>
    /// <param name="cycle">The cycle under the mouse.</param>
    /// <returns>The year, and "election" when there is one.</returns>
    public string TitleOf(int cycle)
    {
        return NumberField.Write(YearOf(cycle)) + (new List<int>(ElectionCycles).Contains(cycle) ? ", election" : "");
    }

    /// <summary>Takes what to draw from a history.</summary>
    /// <param name="history">The history.</param>
    /// <param name="track">The election looked at.</param>
    /// <param name="view">One of <see cref="UsualViews"/>, or the ID of a trait.</param>
    /// <param name="withPolls">True to draw the published polls.</param>
    /// <returns>The content.</returns>
    public static ElectionChartContent Of(ElectionHistory history, ElectionTrack track, string view, bool withPolls)
    {
        List<int> planned = new List<HistoryEvent>(history.Events).FindAll(one => one.IsPlanned).ConvertAll(one => one.Cycle);
        ElectionChartContent start = new ElectionChartContent
        {
            LastCycle = history.LastCycle, YearOf = history.YearOf, EventCycles = planned,
            ElectionCycles = new List<ElectionOutcome>(track.Outcomes).ConvertAll(one => one.Cycle),
        };
        if (view == UsualViews[1])
        {
            return Seats(start, history, track);
        }

        if (view == UsualViews[2])
        {
            List<ChartLine> lines = new List<ChartLine>
            {
                new ChartLine("can vote", First, Numbers(track.CanVote)), new ChartLine("of them do", Second, Numbers(track.Turnout)),
            };
            return start with { Lines = lines, Top = 1, Write = Percent };
        }

        if (view == UsualViews[3])
        {
            return start with { Lines = new List<ChartLine> { new ChartLine("people", First, Numbers(history.People)) }, Top = RoundTop(history.People), Write = Large };
        }

        TraitTrack? trait = new List<TraitTrack>(history.Traits).Find(one => one.TraitId == view);
        return trait == null ? Opinion(start, history, track, withPolls) : TraitLines(start, history, trait);
    }

    private static ElectionChartContent Opinion(ElectionChartContent start, ElectionHistory history, ElectionTrack track, bool withPolls)
    {
        List<ChartLine> lines = new List<ChartLine>();
        double highest = 0;
        for (int p = 0; p < history.Society.Parties.Count; p++)
        {
            Party party = history.Society.Parties[p];
            List<(int, double)> points = new List<(int, double)>();
            for (int cycle = 0; cycle <= history.LastCycle; cycle++)
            {
                double share = track.Opinion[cycle][p];
                highest = Math.Max(highest, share);
                points.Add((cycle, party.ExistsAt(history.YearOf(cycle)) ? share : double.NaN));
            }

            lines.Add(new ChartLine(party.NameInShort, ColourOf(party.Colour), points));
        }

        List<ChartDot> dots = new List<ChartDot>();
        foreach (Poll poll in withPolls ? track.Polls : new List<Poll>())
        {
            for (int p = 0; p < poll.Shares.Count; p++)
            {
                if (poll.Shares[p] > 0)
                {
                    dots.Add(new ChartDot(p, poll.Cycle, poll.Shares[p]));
                }
            }
        }

        return start with { Lines = lines, Dots = dots, Top = Math.Min(1, Math.Ceiling((highest + 0.02) * 5) / 5), Write = Percent };
    }

    private static ElectionChartContent Seats(ElectionChartContent start, ElectionHistory history, ElectionTrack track)
    {
        List<ChartLine> lines = new List<ChartLine>();
        double most = 1;
        foreach (Party party in history.Society.Parties)
        {
            List<(int, double)> points = new List<(int, double)>();
            foreach (ElectionOutcome outcome in track.Outcomes)
            {
                points.Add((outcome.Cycle, outcome.ScoreOf(party.Id)?.Seats ?? double.NaN));
                most = Math.Max(most, outcome.Seats);
            }

            if (points.Count > 0)
            {
                points.Add((history.LastCycle, points[^1].Item2));  // the last assembly sits to the end
            }

            lines.Add(new ChartLine(party.NameInShort, ColourOf(party.Colour), points));
        }

        return start with { Lines = lines, Top = most, IsSteps = true };
    }

    private static ElectionChartContent TraitLines(ElectionChartContent start, ElectionHistory history, TraitTrack track)
    {
        Trait trait = history.Society.FindTrait(track.TraitId)!;
        List<ChartLine> lines = new List<ChartLine>();
        for (int v = 0; v < trait.Values.Count; v++)
        {
            int value = v;
            lines.Add(new ChartLine(trait.Values[v].Name, ColourOf(trait.Values[v].Colour), Numbers(new List<IReadOnlyList<double>>(track.Shares).ConvertAll(shares => shares[value]))));
        }

        return start with { Lines = lines, Top = 1, Write = Percent };
    }

    private static List<(int Cycle, double Value)> Numbers(IReadOnlyList<double> values)
    {
        List<(int, double)> points = new List<(int, double)>();
        for (int cycle = 0; cycle < values.Count; cycle++)
        {
            points.Add((cycle, values[cycle]));
        }

        return points;
    }

    private static double RoundTop(IReadOnlyList<double> values)
    {
        double highest = 1;
        foreach (double value in values)
        {
            highest = Math.Max(highest, value);
        }

        return ElectionChart.RoundStep(highest / 4) * 4;
    }

    private static Color ColourOf(Model.Attributes.MapColour colour)
    {
        return Color.FromRgb(colour.Red, colour.Green, colour.Blue);
    }

    private static string Percent(double share)
    {
        return Math.Round(share * 100, 1).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + " %";
    }

    // 20 000 000 is written 20 M: the scale has little room.
    private static string Large(double value)
    {
        return value >= 1e9 ? NumberField.Write(Math.Round(value / 1e9, 2)) + " G" : value >= 1e6 ? NumberField.Write(Math.Round(value / 1e6, 2)) + " M" : value >= 1e4 ? NumberField.Write(Math.Round(value / 1e3, 1)) + " k" : NumberField.Write(Math.Round(value));
    }
}
