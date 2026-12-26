// MoveGroupDialogParts.cs (subset 3.3 Interface)
//
// WHAT: the second half of the "Move group" window (MoveGroupDialog.cs
// explains it): the list of the group's dated moves, the buttons, and
// small layout helpers.
//
// WHY A SEPARATE FILE: MoveGroupDialog.cs stays under about 300 lines.

using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The "Move group" window (this half: dated moves, buttons, helpers).</summary>
public sealed partial class MoveGroupDialog
{
    // The group's dated moves (stored family), each with "×" to take it away.
    private Control MovesList()
    {
        StackPanel list = new StackPanel { Spacing = 4 };
        if (group.ParentChanges.Count == 0)
        {
            return list;
        }

        list.Children.Add(new TextBlock { Text = "Its dated moves:" });
        foreach (ParentChange change in group.ParentChanges)
        {
            string dateLabel = history.Timeline.Find(change.DateId)?.Label ?? change.DateId;
            string where = change.ParentId == null ? "in no larger group" : "in " + NameOrNone(family.FindGroup(change.ParentId)?.Name ?? "?");
            StackPanel line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
            line.Children.Add(new TextBlock { Text = "From " + dateLabel + ": " + where, VerticalAlignment = VerticalAlignment.Center });
            Button take = UiIcon.ButtonWith("Close", "Take this move away");
            string dateId = change.DateId;
            take.Click += (sender, e) =>
            {
                chosen = new CancelGroupMoveCommand(family.Id, group.Id, dateId);
                Close();
            };
            line.Children.Add(take);
            list.Children.Add(line);
        }

        return list;
    }

    private Control Buttons()
    {
        Button ok = new Button { Content = "Move", IsDefault = true };
        ok.Click += (sender, e) =>
        {
            chosen = ChoiceNow();
            if (chosen != null)
            {
                Close();
            }
        };
        Button cancel = new Button { Content = "Cancel", IsCancel = true };
        cancel.Click += (sender, e) => Close();
        StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right };
        buttons.Children.Add(ok);
        buttons.Children.Add(cancel);
        return buttons;
    }

    // A name, or "(no name)" when it is empty.
    private static string NameOrNone(string name)
    {
        return name.Trim().Length > 0 ? name : "(no name)";
    }

    private static Control Labelled(string label, Control box)
    {
        StackPanel line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        line.Children.Add(new TextBlock { Text = label, Width = 60, VerticalAlignment = VerticalAlignment.Center });
        line.Children.Add(box);
        return line;
    }

    private static Control Indented(Control inner)
    {
        inner.Margin = new Thickness(24, 0, 0, 0);
        return inner;
    }

    // The "remove the old groups" tick shows only where it matters:
    // into another family, from the start.
    private void ShowRemoveOld()
    {
        removeOldCheck.IsVisible = familyRadio.IsChecked == true && dateBox.SelectedIndex == 0;
    }
}
