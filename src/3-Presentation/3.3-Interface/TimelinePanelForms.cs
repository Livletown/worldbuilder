// TimelinePanelForms.cs (subset 3.3 Interface)
//
// WHAT: another part of the TimelinePanel class ("partial class"): the
// forms of the timeline (TimelineItemDialog.cs). "+ Period", "+ Event at
// a date" and "+ Event from… to…" open an empty form; a double-click on
// a period or an event opens its form, with a Delete button; a
// double-click on empty space opens "New event at a date" at that date.
// OK sends one command (one Ctrl+Z on the map).
//
// WHICH DATE A NEW FORM SUGGESTS: the year of the date the map shows (its
// number), so writing what happens "now" needs no typing of the date;
// without map dates, the year in the middle of the panel.

using System;
using System.Threading.Tasks;
using Avalonia.Controls;
using Worldbuilder.Model.Chronicle;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The forms of the timeline panel (see the file header).</summary>
public sealed partial class TimelinePanel
{
    /// <summary>Opens the form of a new period or event and adds it after OK.</summary>
    /// <param name="kind">Period, event at a date, or event over a span.</param>
    /// <param name="at">The date to suggest, or null for the map's date.</param>
    /// <returns>When the form is closed.</returns>
    public async Task AddAsync(TimelineFormKind kind, TimelineDate? at)
    {
        if (editor == null || TopLevel.GetTopLevel(this) is not Window owner)
        {
            return;
        }

        TimelineDate start = at ?? SuggestedDate();
        TimelineDraft draft = new TimelineDraft(kind) { StartText = start.ToString() };
        if (draft.HasEnd)
        {
            draft.EndText = new TimelineDate(start.Year + 10).ToString();  // a length to start from, changed by typing or dragging
        }

        string id = kind == TimelineFormKind.Period ? TimelineBook.NewPeriodId() : TimelineBook.NewEventId();
        TimelineFormAnswer answer = await TimelineItemDialog.AskAsync(owner, draft, false, typed => Check(typed, id, ExtraFields.None));
        if (answer == TimelineFormAnswer.Save)
        {
            Save(draft, id, ExtraFields.None, kind == TimelineFormKind.Period ? "New period" : "New event");
            canvas.Select(id);
        }

        canvas.Focus();  // so Delete now removes the selected item, never the map's provinces
    }

    /// <summary>Opens the form of an existing period or event; saves or deletes it after OK or Delete.</summary>
    /// <param name="id">Its ID.</param>
    /// <returns>When the form is closed.</returns>
    public async Task OpenAsync(string id)
    {
        if (editor == null || TopLevel.GetTopLevel(this) is not Window owner)
        {
            return;
        }

        TimelinePeriod? period = editor.TimelineBook.FindPeriod(id);
        TimelineEvent? item = editor.TimelineBook.FindEvent(id);
        if (period == null && item == null)
        {
            return;
        }

        TimelineDraft draft = period != null ? TimelineDraft.From(period) : TimelineDraft.From(item!);
        ExtraFields extras = period?.Extras ?? item!.Extras;
        TimelineFormAnswer answer = await TimelineItemDialog.AskAsync(owner, draft, true, typed => Check(typed, id, extras));
        if (answer == TimelineFormAnswer.Delete)
        {
            editor.Execute(new RemoveFromTimelineCommand(id));
        }
        else if (answer == TimelineFormAnswer.Save)
        {
            Save(draft, id, extras, period != null ? "Change period" : "Change event");
        }

        canvas.Focus();
    }

    private static string? Check(TimelineDraft draft, string id, ExtraFields extras)
    {
        return draft.Kind == TimelineFormKind.Period ? draft.CheckPeriod(id, extras, out _) : draft.CheckEvent(id, extras, out _);
    }

    // The checked draft as one command (a form with no change is refused by the editor as "Nothing changed").
    private void Save(TimelineDraft draft, string id, ExtraFields extras, string commandName)
    {
        if (draft.Kind == TimelineFormKind.Period)
        {
            if (draft.CheckPeriod(id, extras, out TimelinePeriod? period) == null)
            {
                editor!.Execute(new PutPeriodCommand(period!, commandName));
            }
        }
        else if (draft.CheckEvent(id, extras, out TimelineEvent? item) == null)
        {
            editor!.Execute(new PutEventCommand(item!, commandName));
        }
    }

    // The year of the date the map shows, else the year in the middle of the panel (see the file header).
    private TimelineDate SuggestedDate()
    {
        HistoryDate? shown = editor?.Timed.Timeline.Find(editor.ShownDateId);
        double position = shown != null ? shown.Order : canvas.View.PositionAt(canvas.Bounds.Width / 2);
        return new TimelineDate((int)Math.Clamp(Math.Round(position), int.MinValue / 2, int.MaxValue / 2));
    }
}
