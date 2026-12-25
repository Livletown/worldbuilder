// DateList.cs (subset 3.3 Interface)
//
// WHAT: the list of the history's dates, described for the common list
// control (ObjectBrowser, subset 3.5; 0.59.0), shown in the Dates window
// (DatesWindow.cs). Its automatic groups:
//   - "Period": the periods of the timeline (format 1.26) the date lies in,
//     several when they overlap;
//   - "Hundred numbers": 1000 to 1099, 1100 to 1199... (centuries, when the
//     numbers are years);
//   - "Changes": whether values are set at the date.
// What a copied date keeps is decided in PasteDatesCommand (subset 1.5).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Chronicle;
using Worldbuilder.Model.ListFolders;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Time;
using Worldbuilder.Presentation.ObjectLists;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Makes the list of dates (see the file header).</summary>
public static class DateList
{
    // The range one "Hundred numbers" heading covers.
    private const double RangeSize = 100;

    /// <summary>The list of the Dates window.</summary>
    /// <param name="session">The open map's editing session.</param>
    /// <param name="report">Shows a message to the user.</param>
    /// <returns>The list.</returns>
    public static ObjectBrowser Make(EditingSession session, Action<string> report)
    {
        ArgumentNullException.ThrowIfNull(session);
        ObjectListKind kind = new ObjectListKind("date", () => Rows(session.Editor))
        {
            SearchHint = "Search a date's words or its number...",
            Several = true,
            HasTags = false,
            Orders = new[]
            {
                ListOrder.ByDate("Number"),
                new ListOrder("Number (latest first)", (a, b) => Nullable.Compare(b.Date, a.Date)),
                ListOrder.NameAToZ,
                ListOrder.NameZToA,
            },
            Groupings = () => Groupings(session.Editor),
            Folders = new MapFolders(session),
            FolderKey = FolderLists.Dates,
            Actions = new DateActions(session, report),
            Memory = session.ListMemoryOf(FolderLists.Dates),
            Report = report,
        };
        return new ObjectBrowser(kind, new NumberRangeFilter("Number from"));
    }

    private static List<ObjectRow> Rows(MapEditor editor)
    {
        List<ObjectRow> rows = new List<ObjectRow>();
        foreach (HistoryDate date in editor.Timed.Timeline.Dates)
        {
            int changes = editor.Timed.Log.CountAt(date.Id);
            List<string> notes = new List<string>();
            if (date.Id == editor.ShownDateId)
            {
                notes.Add("shown on the map");
            }

            if (changes > 0)
            {
                notes.Add(changes + (changes == 1 ? " value change" : " value changes"));
            }

            rows.Add(new ObjectRow(date.Id, date.Label, DateDraft.NumberText(date.Order), string.Join(", ", notes), "") { Date = date.Order });
        }

        return rows;
    }

    private static IReadOnlyList<ListGrouping> Groupings(MapEditor editor)
    {
        TimelineBook timeline = editor.TimelineBook;
        return new[]
        {
            new ListGrouping("Period", row => PeriodsOf(timeline, row.Date ?? 0)),
            new ListGrouping("Hundred numbers", row =>
            {
                double start = Math.Floor((row.Date ?? 0) / RangeSize) * RangeSize;
                string name = DateDraft.NumberText(start) + " to " + DateDraft.NumberText(start + RangeSize - 1);
                return new[] { new[] { new ListStep(name, name) { SortNumber = start } } };  // else "-100" would come before "-300"
            }),
            new ListGrouping("Changes", row => ListGroupings.OneStep(editor.Timed.Log.CountAt(row.Id) > 0 ? "With value changes" : "Without value changes")),
        };
    }

    // A period's heading for each one the number lies in, ends included.
    private static IReadOnlyList<IReadOnlyList<ListStep>> PeriodsOf(TimelineBook timeline, double number)
    {
        List<IReadOnlyList<ListStep>> paths = new List<IReadOnlyList<ListStep>>();
        foreach (TimelinePeriod period in timeline.Periods)
        {
            if (number >= period.Start.Position && number <= period.End.Position)
            {
                paths.Add(new[] { new ListStep(period.Id, period.Name.Length > 0 ? period.Name : "(no name)") });
            }
        }

        return paths;
    }

    private sealed record Copied(IReadOnlyList<HistoryDate> Dates);

    private sealed class DateActions : MapListActions
    {
        // The window follows every change of the map by itself, so nothing is asked after a change.
        public DateActions(EditingSession session, Action<string> report)
            : base(session, FolderLists.Dates, report, null, null)
        {
        }

        public override object Copy(IReadOnlyList<string> ids)
        {
            HashSet<string> wanted = new HashSet<string>(ids, StringComparer.Ordinal);
            return new Copied(new List<HistoryDate>(Session.Editor.Timed.Timeline.Dates).FindAll(date => wanted.Contains(date.Id)));
        }

        public override bool CanPaste(object copied)
        {
            return copied is Copied;
        }

        public override IReadOnlyCollection<string> Paste(object copied, string? folderId)
        {
            PasteDatesCommand command = new PasteDatesCommand(((Copied)copied).Dates);
            return PasteInFolders(() => Session.Editor.Execute(command), () => command.NewIds, folderId);
        }

        public override void Remove(IReadOnlyList<string> ids)
        {
            Run(new DeleteDatesCommand(ids));
        }
    }
}
