// NameListsWindowRename.cs (subset 3.3 Interface)
//
// WHAT: another part of the NameListsWindow class ("partial class"): the
// box with the shown list's name, and renaming the list.
//
// WHY THE RENAME IS ALSO DONE WHEN THE BOXES ARE READ BACK: a user may type
// a new name and click another list at once; the click can come before
// the box notices it lost the focus, so the typed name is applied by
// ReadBoxes too (RenameShown), and never lost.

using Avalonia.Controls;
using Avalonia.Media;
using Worldbuilder.Model.Generators;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Renaming a list in the Name lists window (see the file header).</summary>
public sealed partial class NameListsWindow
{
    // The list's name, renamed with Enter or when leaving the box (and
    // whenever the boxes are read back, see RenameShown).
    private Control MakeNameRow(NameList list)
    {
        TextBox nameBox = new TextBox { Text = list.Name, PlaceholderText = "List name", FontWeight = FontWeight.Bold };
        shownNameBox = nameBox;
        void Rename()
        {
            string? before = shownList;
            ReadBoxes();
            if (shownList != before)
            {
                FillLists(shownList);
            }
        }

        nameBox.KeyDown += (sender, e) =>
        {
            if (e.Key == Avalonia.Input.Key.Enter)
            {
                e.Handled = true;
                Rename();
            }
        };
        nameBox.LostFocus += (sender, e) =>
        {
            if (nameBox == shownNameBox)
            {
                Rename();
            }
        };
        return nameBox;
    }

    // Renames the shown list to the name typed in its box, when it differs.
    // A taken or empty name is refused: the box shows the old name again.
    private void RenameShown()
    {
        NameList? list = working.Find(shownList);
        string wanted = (shownNameBox?.Text ?? "").Trim();
        if (list == null || shownNameBox == null || wanted == list.Name)
        {
            return;
        }

        NameLibrary? renamed = working.WithListRenamed(list.Name, wanted);
        if (renamed == null)
        {
            statusText.Text = wanted.Length == 0 ? "A list needs a name." : "Another list is already called '" + wanted + "'.";
            shownNameBox.Text = list.Name;
            return;
        }

        working = renamed;
        doneSteps.Clear();  // they point to lists by name (NameListsWindowList.cs)
        keeper.FollowRename(list.Name, wanted);  // "Names from" stays on this list
        shownList = wanted;
        statusText.Text = "Renamed to '" + wanted + "'. Maps naming '" + list.Name + "' must be given the new name in their windows.";
    }
}
