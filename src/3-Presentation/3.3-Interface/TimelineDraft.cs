// TimelineDraft.cs (subset 3.3 Interface)
//
// WHAT: what is typed in the form of a period or an event (0.47.0,
// TimelineItemDialog.cs), checked before it becomes a period or an event:
// a name, dates typed d/m/y (or m/y, or a year alone), an end not before
// the start, a "#rrggbb" colour. Each problem is told in plain words.
//
// WHY APART FROM THE WINDOW: the checks can be tested without a screen,
// like DateDraft.cs for history dates.
//
// The three kinds of forms (the project owner's answer: "event at d/m/y"
// and "event from X to Y" are two different things): a period (name,
// from, to, row), an event at a date (one date), an event over a span
// (from, to).

using System;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Chronicle;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The kinds of timeline forms.</summary>
public enum TimelineFormKind
{
    /// <summary>A period (a coloured band).</summary>
    Period,

    /// <summary>An event at one date.</summary>
    EventAt,

    /// <summary>An event from a date to a date.</summary>
    EventSpan,
}

/// <summary>The typed fields of a period or an event (see the file header).</summary>
public sealed class TimelineDraft
{
    /// <summary>Creates an empty draft of a kind.</summary>
    /// <param name="kind">Period, event at a date, or event over a span.</param>
    public TimelineDraft(TimelineFormKind kind)
    {
        Kind = kind;
        ColourText = (kind == TimelineFormKind.Period ? TimelinePeriod.DefaultColour : TimelineEvent.DefaultColour).ToHex();
    }

    /// <summary>What is being made or changed.</summary>
    public TimelineFormKind Kind { get; }

    /// <summary>The name of a period, or the title of an event.</summary>
    public string Name { get; set; } = "";

    /// <summary>The start of a period or span, or the date of an event (d/m/y, m/y or y).</summary>
    public string StartText { get; set; } = "";

    /// <summary>The end of a period or span (unused for an event at a date).</summary>
    public string EndText { get; set; } = "";

    /// <summary>The colour, "#rrggbb".</summary>
    public string ColourText { get; set; }

    /// <summary>The row of a period: 0 for the main band, 1 to 4 under it.</summary>
    public int Row { get; set; }

    /// <summary>The words written in the band, or shown with the event.</summary>
    public string Text { get; set; } = "";

    /// <summary>True when the form needs an end date.</summary>
    public bool HasEnd => Kind != TimelineFormKind.EventAt;

    /// <summary>The draft of an existing period, for its form.</summary>
    /// <param name="period">The period.</param>
    /// <returns>The draft.</returns>
    public static TimelineDraft From(TimelinePeriod period)
    {
        ArgumentNullException.ThrowIfNull(period);
        return new TimelineDraft(TimelineFormKind.Period)
        {
            Name = period.Name, StartText = period.Start.ToString(), EndText = period.End.ToString(),
            ColourText = period.Colour.ToHex(), Row = period.Row, Text = period.Text,
        };
    }

    /// <summary>The draft of an existing event, for its form (at a date, or over a span).</summary>
    /// <param name="item">The event.</param>
    /// <returns>The draft.</returns>
    public static TimelineDraft From(TimelineEvent item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return new TimelineDraft(item.IsSpan ? TimelineFormKind.EventSpan : TimelineFormKind.EventAt)
        {
            Name = item.Title, StartText = item.At.ToString(), EndText = item.Until?.ToString() ?? "",
            ColourText = item.Colour.ToHex(), Text = item.Text,
        };
    }

    /// <summary>Checks the draft as a period.</summary>
    /// <param name="id">The period's ID (an existing one, or a new one).</param>
    /// <param name="extras">Fields of a newer app to keep (from the existing period).</param>
    /// <param name="period">The period, when there is no problem.</param>
    /// <returns>Null when all is right, else the first problem in words.</returns>
    public string? CheckPeriod(string id, ExtraFields extras, out TimelinePeriod? period)
    {
        period = null;
        string? problem = CheckCommon(out TimelineDate? start, out TimelineDate? end, out MapColour colour);
        if (problem != null)
        {
            return problem;
        }

        period = new TimelinePeriod(id, Name.Trim(), start!, end!) { Colour = colour, Row = Math.Clamp(Row, 0, TimelinePeriod.MaxRow), Text = CleanText(), Extras = extras };
        return null;
    }

    /// <summary>Checks the draft as an event (at a date, or over a span).</summary>
    /// <param name="id">The event's ID (an existing one, or a new one).</param>
    /// <param name="extras">Fields of a newer app to keep (from the existing event).</param>
    /// <param name="item">The event, when there is no problem.</param>
    /// <returns>Null when all is right, else the first problem in words.</returns>
    public string? CheckEvent(string id, ExtraFields extras, out TimelineEvent? item)
    {
        item = null;
        string? problem = CheckCommon(out TimelineDate? start, out TimelineDate? end, out MapColour colour);
        if (problem != null)
        {
            return problem;
        }

        item = new TimelineEvent(id, Name.Trim(), start!, end) { Colour = colour, Text = CleanText(), Extras = extras };
        return null;
    }

    // The text without spaces around it, lines ending with "\n" only (a text box on Windows
    // writes "\r\n"; the same map saved on Windows and macOS must give the same file).
    private string CleanText()
    {
        return Text.Replace("\r\n", "\n").Replace("\r", "\n").Trim();
    }

    // The checks every form shares: a name, the dates, the colour.
    private string? CheckCommon(out TimelineDate? start, out TimelineDate? end, out MapColour colour)
    {
        end = null;
        colour = default;
        string what = Kind == TimelineFormKind.Period ? "name" : "title";
        bool startRead = TimelineDate.TryParse(StartText, out start);
        if (Name.Trim().Length == 0)
        {
            return "Please write a " + what + ".";
        }

        string startWord = Kind == TimelineFormKind.EventAt ? "The date" : "The start";
        if (!startRead)
        {
            return startWord + " must be a day/month/year, a month/year or a year, for example 18/5/1804, 5/1804 or 1804.";
        }

        if (HasEnd)
        {
            if (!TimelineDate.TryParse(EndText, out end))
            {
                return "The end must be a day/month/year, a month/year or a year, for example 18/5/1804, 5/1804 or 1804.";
            }

            if (end!.Position < start!.Position)
            {
                return "The end must not be before the start.";
            }
        }

        if (!MapColour.TryParse(ColourText.Trim(), out colour))
        {
            return "The colour must be written #rrggbb, for example #3a7bd5.";
        }

        return null;
    }
}
