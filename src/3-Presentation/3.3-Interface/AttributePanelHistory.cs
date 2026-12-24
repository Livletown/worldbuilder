// AttributePanelHistory.cs (subset 3.3 Interface)
//
// WHAT: the third part of the attribute panel ("partial class"): with ONE
// province selected, its history (step 9), one line per dated change:
//   "Owner, from Year 1066  (1066): Realm of Ash"
//   "Owner, from Year 1204  (1204): (none)"
// The lines are made by HistoryLines (below), which needs no window, so
// tests can check them directly.
//
// WHY: values set while a date is shown hold "from that date on"; without
// this list, the only way to see what was recorded would be to step
// through every date. The list is read-only: to change history, show a
// date and set the value (or delete the date).

using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Media;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The "history of this province" part of the attribute panel (see the file header).</summary>
public sealed partial class AttributePanel
{
    private Control MakeHistoryArea(string provinceId)
    {
        StackPanel area = new StackPanel { Spacing = 2, Margin = new Avalonia.Thickness(0, 8, 0, 0) };
        area.Children.Add(new TextBlock { Text = "History", FontWeight = FontWeight.Bold });
        List<string> lines = HistoryLines.For(session!.Editor.Timed, provinceId);
        if (lines.Count == 0)
        {
            area.Children.Add(new TextBlock
            {
                Text = ShowsValuesToRead
                    ? "No dated change."  // view mode (AttributePanelReading.cs): nothing can be set
                    : "No dated change. Pick a date in the Date list and set a value: it then holds from that date on.",
                TextWrapping = TextWrapping.Wrap,
                Opacity = 0.7,
            });
        }

        foreach (string line in lines)
        {
            area.Children.Add(new TextBlock { Text = line, TextWrapping = TextWrapping.Wrap });
        }

        return area;
    }
}

/// <summary>Writes a province's dated changes as lines of text (see the file header).</summary>
public static class HistoryLines
{
    /// <summary>One line per dated change, attribute by attribute (in the user's order), each sorted by date.</summary>
    /// <param name="history">The attributes with their history.</param>
    /// <param name="provinceId">The province's ID.</param>
    /// <returns>The lines (empty when the province has no dated change).</returns>
    public static List<string> For(TimedAttributes history, string provinceId)
    {
        System.ArgumentNullException.ThrowIfNull(history);
        List<string> lines = new List<string>();
        foreach (AttributeDefinition attribute in history.Starting.Attributes)
        {
            if (attribute.Kind == AttributeKind.FromNewerApp)
            {
                continue;
            }

            foreach (KeyValuePair<HistoryDate, ValueChange> change in history.SortedChanges(attribute.Id, provinceId))
            {
                string value = change.Value.Value == null ? "(none)" : AttributeColours.Describe(attribute, change.Value.Value);
                lines.Add(attribute.Name + ", from " + DateDraft.Describe(change.Key) + ": " + value);
            }
        }

        return lines;
    }
}
