// CharactersWindowGenerate.cs (subset 3.3 Interface)
//
// WHAT: another part of the CharactersWindow class ("partial class"): the
// buttons that open the Generate people window (GeneratePeopleWindow.cs):
//   - "Generate people..." under the list: it opens on the start used last;
//   - "Generate descendants..." and "Generate relatives..." in the details
//     start from the people selected in the list: one, or several (Ctrl+click);
//   - "Link with..." and "Link these two..." look for ways to link two people.
//
// WHY SEVERAL BUTTONS FOR ONE WINDOW: they only fill it differently at first.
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
        Button button = new Button { Content = "Generate people...", Margin = new Thickness(0, 6, 0, 0), HorizontalAlignment = HorizontalAlignment.Left };
        ToolTip.SetTip(button, "Rulers of a throne, houses or relatives, with a preview before anything is added.");
        button.Click += (sender, e) => OpenGenerator(session.Generator.Start, new List<string>());
        return button;
    }

    // For the details of one person or of several.
    private Button MakeDescendantsButton(IReadOnlyList<string> peopleIds)
    {
        Button button = new Button { Content = "Generate descendants..." };
        ToolTip.SetTip(button, peopleIds.Count == 1
            ? "Make descendants of this person over several generations, with a preview before anything is added."
            : "Each of these people begins a family, and their descendants marry each other. With a preview before anything is added.");
        button.Click += (sender, e) =>
        {
            session.Generator.Descendants = true;
            OpenGenerator(GeneratorStart.People, peopleIds);
        };
        return button;
    }

    private Button MakeRelativesButton(IReadOnlyList<string> peopleIds)
    {
        Button button = new Button { Content = "Generate relatives..." };
        ToolTip.SetTip(button, "Make a husband or wife, children, brothers and sisters, uncles, aunts or cousins, with a preview before anything is added.");
        button.Click += (sender, e) =>
        {
            session.Generator.Descendants = false;
            OpenGenerator(GeneratorStart.People, peopleIds);
        };
        return button;
    }

    private Button MakeLinkButton(IReadOnlyList<string> peopleIds)
    {
        Button button = new Button { Content = peopleIds.Count == 1 ? "Link with..." : "Link these two..." };
        ToolTip.SetTip(button, "Every way to link two people: a wedding, a common ancestor, a child, an adoption. With a preview before anything is added.");
        button.Click += (sender, e) => OpenGenerator(GeneratorStart.TwoPeople, peopleIds);
        return button;
    }

    private async void OpenGenerator(GeneratorStart start, IReadOnlyList<string> peopleIds)
    {
        SaveTypedFields();
        string? firstId = await GeneratePeopleWindow.ShowAsync(this, session, start, peopleIds, status);
        if (firstId != null && IsVisible)  // this window may have been closed meanwhile
        {
            Refresh(firstId);
        }
    }
}
