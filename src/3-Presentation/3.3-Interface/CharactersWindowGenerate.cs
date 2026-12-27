// CharactersWindowGenerate.cs (subset 3.3 Interface)
//
// WHAT: another part of the CharactersWindow class ("partial class"): the
// two buttons that open the Generate families window
// (GenerateFamiliesWindow.cs):
//   - "Generate families..." under the list begins with new families;
//   - "Generate descendants..." in the details begins with the people
//     selected in the list as ancestors: one, or several (Ctrl+click) whose
//     descendants then marry each other.
//
// WHY TWO BUTTONS FOR ONE WINDOW: they only fill it differently at first.
// Everything can still be changed there.

using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The buttons that generate people, in the Characters window (see the file header).</summary>
public sealed partial class CharactersWindow
{
    private Button MakeFamiliesButton()
    {
        Button button = new Button { Content = "Generate families...", Margin = new Thickness(0, 6, 0, 0), HorizontalAlignment = HorizontalAlignment.Left };
        ToolTip.SetTip(button, "Make several new families at once, which marry into each other, with a preview before anything is added.");
        button.Click += (sender, e) => OpenGenerator(new List<string>());
        return button;
    }

    // For the details of one person or of several.
    private Button MakeDescendantsButton(IReadOnlyList<string> ancestorIds)
    {
        Button button = new Button { Content = "Generate descendants..." };
        ToolTip.SetTip(button, ancestorIds.Count == 1
            ? "Make descendants of this person over several generations, with a preview before anything is added."
            : "Each of these people begins a family, and their descendants marry each other. With a preview before anything is added.");
        button.Click += (sender, e) => OpenGenerator(ancestorIds);
        return button;
    }

    private async void OpenGenerator(IReadOnlyList<string> ancestorIds)
    {
        SaveTypedFields();
        string? founderId = await GenerateFamiliesWindow.ShowAsync(this, session, ancestorIds, status);
        if (founderId != null)
        {
            Refresh(founderId);
        }
    }
}
