// AttributeDialogFamily.cs (subset 3.3 Interface)
//
// WHAT: the part of the attribute window ("partial class") for a group
// family (step 7 part B): its levels, largest at the top, and under each
// level its groups (name, colour, Remove). The user names everything:
// nothing is built in (Alban's rule, 5 December 2026).
//
// LEVELS are added at either end, or inserted between two levels ("Insert
// a level below", 0.17.1), never moved: see FamilyDraft.cs (moving a level
// would break which group lies in which; an inserted level gets one new
// group per larger group, so nothing breaks). Which group lies in which is
// set from the side panel, with the provinces selected.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Group family part of the attribute window (see the file header).</summary>
public sealed partial class AttributeDialog
{
    private void FillFamilyArea()
    {
        kindArea.Children.Add(new TextBlock
        {
            Text = "Name the levels yourself, largest at the top (for example Empire, Region, Area). Each level is a map mode. "
                + "Put provinces in groups from the side panel. Removing a group moves its provinces to the larger group it was in (Ctrl+Z brings it back).",
            TextWrapping = TextWrapping.Wrap,
        });

        Button larger = new Button { Content = "Add a larger level (on top)" };
        larger.Click += (sender, e) =>
        {
            draft.AddLevel(true);
            FillKindArea();
        };
        kindArea.Children.Add(larger);

        // Largest level first, as a map legend reads.
        for (int i = draft.Levels.Count - 1; i >= 0; i--)
        {
            kindArea.Children.Add(MakeLevelBlock(draft.Levels[i], i));
        }

        Button smaller = new Button { Content = "Add a smaller level (at the bottom)" };
        smaller.Click += (sender, e) =>
        {
            draft.AddLevel(false);
            FillKindArea();
        };
        kindArea.Children.Add(smaller);
    }

    // One level: its name, Remove, then its groups and "Add a group".
    private Control MakeLevelBlock(LevelDraft level, int index)
    {
        StackPanel block = new StackPanel { Spacing = 4 };
        Border frame = new Border
        {
            BorderBrush = Brushes.LightGray,
            BorderThickness = new Thickness(1),
            Padding = new Thickness(6),
            Child = block,
        };

        StackPanel header = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        header.Children.Add(new TextBlock { Text = "Level " + (index + 1) + ":", VerticalAlignment = VerticalAlignment.Center });
        TextBox nameBox = new TextBox { Text = level.Name, Width = 180, PlaceholderText = "Name, e.g. Region" };
        nameBox.TextChanged += (sender, e) => level.Name = nameBox.Text ?? "";
        header.Children.Add(nameBox);
        Button remove = new Button { Content = "Remove level" };
        remove.Click += (sender, e) =>
        {
            draft.RemoveLevel(level);
            FillKindArea();
        };
        header.Children.Add(remove);
        block.Children.Add(header);

        foreach (GroupDraft group in draft.Groups)
        {
            if (group.LevelId == level.Id)
            {
                block.Children.Add(MakeGroupRow(group));
            }
        }

        Button add = new Button { Content = "Add a group", Margin = new Thickness(16, 0, 0, 0) };
        add.Click += (sender, e) =>
        {
            draft.AddGroup(level.Id);
            FillKindArea();
        };
        block.Children.Add(add);

        // Between this level and the next smaller one (not below the smallest:
        // "Add a smaller level" does that).
        if (index > 0)
        {
            Button insert = new Button { Content = "Insert a level below this one" };
            ToolTip.SetTip(insert, "On OK, each group of this level with smaller groups inside gets one group on the new level, "
                + "with its name and colour, so no province leaves a group. Rename, merge or split them afterwards.");
            insert.Click += (sender, e) =>
            {
                draft.InsertLevelBelow(level);
                FillKindArea();
            };
            block.Children.Add(insert);
        }

        return frame;
    }

    private Control MakeGroupRow(GroupDraft group)
    {
        StackPanel row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Margin = new Thickness(16, 0, 0, 0) };
        TextBox nameBox = new TextBox { Text = group.Name, Width = 160, PlaceholderText = "Name, e.g. Brittany" };
        nameBox.TextChanged += (sender, e) => group.Name = nameBox.Text ?? "";
        row.Children.Add(nameBox);
        row.Children.Add(MakeColourEditor(group.ColourText, text => group.ColourText = text));
        Button remove = new Button { Content = "Remove" };
        remove.Click += (sender, e) =>
        {
            draft.Groups.Remove(group);
            FillKindArea();
        };
        row.Children.Add(remove);
        return row;
    }
}
