// NameListsWindowPaste.cs (subset 3.3 Interface)
//
// WHAT: another part of the NameListsWindow class ("partial class"): the
// button "Paste a list..." under the shown list. It opens PasteNamesWindow,
// where the user pastes a CSV text and says whether the names are first
// names, family names (lineage names), state or province names; the names
// are then added at the end of the matching boxes of the shown list.
//
// WHY ADDED, NOT REPLACED: pasting twice (two lists of first names from two
// sources) must not lose the first paste; a name already in the box (case
// ignored) is not added again, so pasting the same list twice changes
// nothing. To replace a box, the user empties it first (Ctrl+A, Delete).
//
// Like everything in this window, the names are saved when it closes or is left.

using System.Collections.Generic;
using Avalonia.Controls;
using Worldbuilder.Model.Generators;

namespace Worldbuilder.Presentation.Interface;

/// <summary>"Paste a list..." in the Name lists window (see the file header).</summary>
public sealed partial class NameListsWindow
{
    private Control MakePasteButton()
    {
        Button paste = new Button { Content = "Paste a list..." };
        ToolTip.SetTip(paste, "Add names copied from a CSV file, a spreadsheet or a web page, as first names, family names, state or province names.");
        paste.Click += async (sender, e) =>
        {
            // A name typed in the list's name box is applied first, so the
            // window's title and the list of lists show the right name.
            string? before = shownList;
            ReadBoxes();
            if (shownList != before)
            {
                FillLists(shownList);
            }

            string? listName = shownList;
            if (listName == null)
            {
                return;
            }

            (IReadOnlyList<NameKind> Kinds, List<string> Names)? answer = await PasteNamesWindow.AskAsync(this, listName);
            if (answer != null)
            {
                AddNames(answer.Value.Kinds, answer.Value.Names);
            }
        };
        return paste;
    }

    /// <summary>Adds names at the end of parts of the shown list (Paste a list... without its window; used by tests).</summary>
    /// <param name="kinds">The parts, for example male and female first names.</param>
    /// <param name="names">The names; one already in a part (case ignored) is not added to it again.</param>
    /// <returns>The message shown in the window, for example "12 names added to Male first names."</returns>
    public string AddNames(IReadOnlyList<NameKind> kinds, IReadOnlyList<string> names)
    {
        string? before = shownList;
        ReadBoxes();  // what was typed in the boxes is kept
        if (shownList != before)
        {
            FillLists(shownList);  // renamed: the list of lists shows the new name
        }

        NameList? list = working.Find(shownList);
        if (list == null)
        {
            return "";
        }

        List<string> done = new List<string>();
        foreach (NameKind kind in kinds)
        {
            list = list.WithAdded(kind, names, out int added);
            done.Add(added + " to " + PartWords(kind));
        }

        working = working.WithList(list);
        FillLists(null);  // its count, and its boxes
        statusText.Text = "Names added: " + string.Join(", ", done) + " (names already there are not added twice).";
        return statusText.Text;
    }

    // The words shown above a part's box, for example "Male first names".
    private static string PartWords(NameKind kind)
    {
        foreach ((NameKind partKind, string words) in Parts)
        {
            if (partKind == kind)
            {
                return words;
            }
        }

        return kind.ToString();
    }
}
