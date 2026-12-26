// GroupListWindowLinks.cs (subset 3.3 Interface)
//
// WHAT: another part of the GroupListWindow class ("partial class"): the
// editor lines added with format 1.11 (the project owner's requests after
// 0.18.0):
//   - Tags and Hidden: words to organise the groups (the search finds
//     them), and "Hidden" to leave a group out of the short lists and the
//     "Find..." window (it stays on the map);
//   - "Also in" (overlapping families only): the group's OTHER larger
//     groups, besides the main one set from the side panel. Its provinces
//     then belong to each; the larger level's map shows them striped.
// As for the rest of the window, it all changes the draft only, until OK.
//
// WHY THE MAIN LARGER GROUP IS NOT CHOSEN HERE: it is set on the map, with
// the provinces selected (side panel), as since step 7. The other larger
// groups are extra links, so a list of names is enough.

using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Tags, Hidden and "Also in" of the group list window (see the file header).</summary>
public sealed partial class GroupListWindow
{
    // "Brittany + Normandy": the main larger group (from the map), then the
    // others chosen here, for the list's "larger group" column and search.
    private string LargerNames(string main, GroupDraft group)
    {
        List<string> names = new List<string>();
        if (main.Length > 0)
        {
            names.Add(main);
        }

        foreach (string otherId in group.OtherParentIds)
        {
            GroupDraft? other = Find(otherId);
            if (other != null)
            {
                names.Add(other.Name);
            }
        }

        return string.Join(" + ", names);
    }

    private StackPanel MakeLabelsLine(GroupDraft group)
    {
        StackPanel line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        line.Children.Add(new TextBlock { Text = "Tags:", VerticalAlignment = VerticalAlignment.Center });
        TextBox tagsBox = new TextBox { Text = group.TagsText, Width = 220, PlaceholderText = "for example coast, draft" };
        tagsBox.TextChanged += (sender, e) => group.TagsText = tagsBox.Text ?? "";
        tagsBox.LostFocus += (sender, e) => ReloadLater();
        ToolTip.SetTip(tagsBox, "Words separated by commas; the search finds them. View > Hide or show by tag... hides a whole tag.");
        line.Children.Add(tagsBox);
        CheckBox hidden = new CheckBox { Content = "Hidden", IsChecked = group.Hidden };
        ToolTip.SetTip(hidden, "Left out of the short lists and Find... (View > Show hidden lists it again). It stays on the map.");
        hidden.Click += (sender, e) =>
        {
            group.Hidden = hidden.IsChecked == true;
            ReloadLater();
        };
        line.Children.Add(hidden);
        return line;
    }

    // "Also in": the other larger groups, each with a button to take it
    // away, and a list of the groups of the level above to add one.
    private WrapPanel MakeAlsoInLine(GroupDraft group)
    {
        WrapPanel line = new WrapPanel { Orientation = Orientation.Horizontal };
        line.Children.Add(new TextBlock { Text = "Also in:", VerticalAlignment = VerticalAlignment.Center, Margin = new Avalonia.Thickness(0, 0, 6, 0) });
        List<GroupDraft> above = GroupsOfLevelAbove();
        if (above.Count == 0)
        {
            line.Children.Add(new TextBlock { Text = "(this is the largest level)", Opacity = 0.7, VerticalAlignment = VerticalAlignment.Center });
            return line;
        }

        foreach (string otherId in new List<string>(group.OtherParentIds))
        {
            GroupDraft? other = Find(otherId);
            Button take = new Button { Content = UiIcon.WithWords("Close", other?.Name ?? "?"), Margin = new Avalonia.Thickness(0, 0, 6, 0) };
            ToolTip.SetTip(take, "Take this larger group away");
            take.Click += (sender, e) =>
            {
                group.OtherParentIds.Remove(otherId);
                ReloadLater();
                FillEditorLater();
            };
            line.Children.Add(take);
        }

        ComboBox add = new ComboBox { Width = 180, PlaceholderText = "Add a larger group..." };
        // The main larger group (set on the map) is not offered: a group lies
        // in it already, and the file refuses it twice.
        string? mainId = previous?.FindGroup(group.Id)?.ParentId;
        List<GroupDraft> offered = above.FindAll(candidate => !group.OtherParentIds.Contains(candidate.Id) && candidate.Id != mainId);
        List<string> names = new List<string>();
        foreach (GroupDraft candidate in offered)
        {
            names.Add(candidate.Name.Length > 0 ? candidate.Name : "(no name)");
        }

        add.ItemsSource = names;
        add.SelectionChanged += (sender, e) =>
        {
            if (add.SelectedIndex >= 0 && add.SelectedIndex < offered.Count)
            {
                group.OtherParentIds.Add(offered[add.SelectedIndex].Id);
                ReloadLater();
                FillEditorLater();
            }
        };
        line.Children.Add(add);
        if (mainId == null)
        {
            // Said in full: what is added now would be lost.
            line.Children.Add(new TextBlock
            {
                Text = "Not kept: set its main larger group on the map first.",
                TextWrapping = TextWrapping.Wrap,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Avalonia.Thickness(6, 0, 0, 0),
            });
        }

        line.Children.Add(new InfoButton("Kept only beside a main larger group, set on the map.") { Margin = new Avalonia.Thickness(6, 0, 0, 0) });
        return line;
    }

    // The groups of the level just above this one, in the draft's order (empty for the largest level).
    private List<GroupDraft> GroupsOfLevelAbove()
    {
        int index = draft.Levels.IndexOf(level);
        if (index < 0 || index + 1 >= draft.Levels.Count)
        {
            return new List<GroupDraft>();
        }

        string aboveId = draft.Levels[index + 1].Id;
        return draft.Groups.FindAll(candidate => candidate.LevelId == aboveId);
    }

    // Rebuilds the editor once the current click is over (the button clicked must not be removed while it handles it).
    private void FillEditorLater()
    {
        Avalonia.Threading.Dispatcher.UIThread.Post(FillEditor);
    }
}
