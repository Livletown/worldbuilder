// StatesWindowLinks.cs (subset 3.3 Interface)
//
// WHAT: the part of the States window ("partial class") about the
// selected state's LINKS (format 1.12, the project owner's choice B2):
//   - its links through history, one line each ("At the start: vassal of
//     France", "From Year 1477: substate of France"), each dated line with
//     "Cancel" to take that change away (CancelStateLinkCommand);
//   - a row "Under [state] as [kind] from [date] [Set]": from the date
//     chosen (or from the start), the state lies under the chosen state, as
//     the chosen kind of link; "(none)" makes it independent from that
//     date (SetStateLinkCommand).
// The date list starts on the date shown on the map, since that is the
// moment the user is looking at.
//
// WHY THE KINDS COME FROM THE ATTRIBUTE WINDOW: kinds are created there
// (no kind is built in, the owner's rule); with none yet, this row says so.

using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The links part of the States window (see the file header).</summary>
public sealed partial class StatesWindow
{
    private Control MakeLinksArea(AttributeDefinition attribute, PoliticalState state)
    {
        StackPanel area = new StackPanel { Spacing = 4 };
        area.Children.Add(new TextBlock { Text = "Links through history:", FontWeight = FontWeight.SemiBold });
        AttributeDefinition? stored = session.Editor.Timed.Starting.Find(attributeId);
        Timeline timeline = session.Editor.Timed.Timeline;
        if (stored != null)
        {
            foreach (StateLinkLine line in StateListing.LinkHistory(stored, timeline, state.Id))
            {
                area.Children.Add(MakeHistoryLine(state.Id, line));
            }
        }

        area.Children.Add(MakeLinkRow(attribute, state, timeline));
        return area;
    }

    private Control MakeHistoryLine(string stateId, StateLinkLine line)
    {
        DockPanel row = new DockPanel();
        if (line.DateId != null)
        {
            string dateId = line.DateId;
            Button cancel = new Button { Content = "Cancel", Padding = new Avalonia.Thickness(6, 0) };
            ToolTip.SetTip(cancel, "Takes this change away: the link of just before holds on.");
            cancel.Click += (sender, e) => Run(new CancelStateLinkCommand(attributeId, stateId, dateId));
            DockPanel.SetDock(cancel, Dock.Right);
            row.Children.Add(cancel);
        }

        row.Children.Add(new TextBlock { Text = line.Text, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center });
        return row;
    }

    // "Under [state] as [kind] from [date] [Set]".
    private Control MakeLinkRow(AttributeDefinition attribute, PoliticalState state, Timeline timeline)
    {
        StackPanel area = new StackPanel { Spacing = 4 };
        area.Children.Add(new TextBlock { Text = "Change its link:", Opacity = 0.8 });
        if (attribute.LinkKinds.Count == 0)
        {
            area.Children.Add(new TextBlock
            {
                Text = "No kind of link yet: create some (for example Substate, Vassal) with Edit... in the attribute list.",
                TextWrapping = TextWrapping.Wrap,
            });
        }

        (ComboBox upperBox, List<string?> upperIds) = MakeUpperBox(attribute, state);
        ComboBox kindBox = MakeKindBox(attribute, state);
        (ComboBox dateBox, List<string?> dateIds) = MakeDateBox(timeline);
        Button set = new Button { Content = "Set" };
        set.Click += (sender, e) =>
        {
            string? upperId = upperBox.SelectedIndex < 0 ? null : upperIds[upperBox.SelectedIndex];
            if (upperId != null && kindBox.SelectedIndex < 0)
            {
                ShowProblem("Pick a kind of link (create kinds with Edit... in the attribute list).");
                return;
            }

            string? kindId = upperId == null ? null : attribute.LinkKinds[kindBox.SelectedIndex].Id;
            string? dateId = dateBox.SelectedIndex < 0 ? null : dateIds[dateBox.SelectedIndex];
            Run(new SetStateLinkCommand(attributeId, state.Id, upperId, kindId, dateId));
        };

        area.Children.Add(Pair("Under", upperBox));
        area.Children.Add(Pair("as", kindBox));
        area.Children.Add(Pair("from", dateBox));
        area.Children.Add(set);
        return area;
    }

    // Upper states: "(none)" first, then every other state by name.
    private static (ComboBox Box, List<string?> Ids) MakeUpperBox(AttributeDefinition attribute, PoliticalState state)
    {
        List<string> upperNames = new List<string> { "(none: independent)" };
        List<string?> upperIds = new List<string?> { null };
        foreach (GroupRow row in StateListing.Arrange(StateListing.RowsOf(attribute), "", GroupOrder.NameAToZ))
        {
            if (row.Id != state.Id)
            {
                upperNames.Add(GroupListing.ShortLabel(row));
                upperIds.Add(row.Id);
            }
        }

        ComboBox box = new ComboBox { ItemsSource = upperNames, SelectedIndex = System.Math.Max(0, upperIds.IndexOf(state.UpperId)), MinWidth = 200 };
        return (box, upperIds);
    }

    // The kinds of link, in the attribute's order; the state's own kind picked.
    private static ComboBox MakeKindBox(AttributeDefinition attribute, PoliticalState state)
    {
        List<string> kindNames = new List<string>();
        foreach (LinkKind kind in attribute.LinkKinds)
        {
            kindNames.Add(kind.Name.Length > 0 ? kind.Name : "(no name)");
        }

        int kindIndex = state.KindId == null ? 0 : FindKindIndex(attribute, state.KindId);
        return new ComboBox { ItemsSource = kindNames, SelectedIndex = kindNames.Count == 0 ? -1 : kindIndex, MinWidth = 140 };
    }

    // "the start", then every date; the date shown is picked.
    private (ComboBox Box, List<string?> Ids) MakeDateBox(Timeline timeline)
    {
        List<string> dateNames = new List<string> { "the start" };
        List<string?> dateIds = new List<string?> { null };
        foreach (HistoryDate date in timeline.Dates)
        {
            dateNames.Add(date.Label);
            dateIds.Add(date.Id);
        }

        ComboBox box = new ComboBox { ItemsSource = dateNames, SelectedIndex = System.Math.Max(0, dateIds.IndexOf(session.Editor.ShownDateId)), MinWidth = 140 };
        return (box, dateIds);
    }

    private static int FindKindIndex(AttributeDefinition attribute, string kindId)
    {
        for (int i = 0; i < attribute.LinkKinds.Count; i++)
        {
            if (attribute.LinkKinds[i].Id == kindId)
            {
                return i;
            }
        }

        return 0;
    }

    private static Control Pair(string label, Control editor)
    {
        DockPanel row = new DockPanel();
        TextBlock text = new TextBlock { Text = label, Width = 50, VerticalAlignment = VerticalAlignment.Center };
        DockPanel.SetDock(text, Dock.Left);
        row.Children.Add(text);
        row.Children.Add(editor);
        return row;
    }
}
