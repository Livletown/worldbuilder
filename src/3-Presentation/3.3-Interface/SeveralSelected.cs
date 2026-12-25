// SeveralSelected.cs (subset 3.3 Interface)
//
// WHAT: the right side of the windows with a list (Lineages, States, Functions...) while SEVERAL
// objects are selected in the list: how many, the first names, what
// removing them would also change, and one button that removes them all.
// (The Characters window has its own, with one more choice:
// CharactersWindowSelection.cs.)
//
// WHY NO "ARE YOU SURE?" WINDOW: one Ctrl+Z brings everything back; the
// effects are written above the button instead.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Shows several selected objects (see the file header).</summary>
public static class SeveralSelected
{
    // How many names are written before "and 230 more".
    private const int NamesListed = 15;

    /// <summary>Fills the right side of a window.</summary>
    /// <param name="details">The panel to fill (already empty).</param>
    /// <param name="plural">What the objects are, for example "lineages".</param>
    /// <param name="names">Their names, in the list's order.</param>
    /// <param name="effects">What removing them also changes, one sentence each; empty for nothing.</param>
    /// <param name="remove">Removes them.</param>
    public static void Show(Panel details, string plural, IReadOnlyList<string> names, IReadOnlyList<string> effects, Action remove)
    {
        ArgumentNullException.ThrowIfNull(details);
        ArgumentNullException.ThrowIfNull(names);
        ArgumentNullException.ThrowIfNull(effects);
        details.Children.Add(new TextBlock { Text = names.Count + " " + plural + " selected", FontWeight = FontWeight.SemiBold, FontSize = 16 });
        details.Children.Add(Wrapped("Ctrl+click in the list adds or takes out one. \"Actions\" under the list (or a right-click) copies them, puts them in a folder...", 0.75));
        List<string> lines = new List<string>();
        for (int i = 0; i < names.Count && i < NamesListed; i++)
        {
            lines.Add(names[i]);
        }

        if (names.Count > NamesListed)
        {
            lines.Add("and " + (names.Count - NamesListed) + " more");
        }

        details.Children.Add(Wrapped(string.Join("\n", lines), 1));
        if (effects.Count > 0)
        {
            details.Children.Add(Wrapped("Removing them also changes:\n– " + string.Join("\n– ", effects), 1));
        }

        Button button = new Button { Content = "Remove these " + names.Count + " " + plural, Margin = new Thickness(0, 8, 0, 0) };
        ToolTip.SetTip(button, "One step: Ctrl+Z brings them all back.");
        button.Click += (sender, e) => remove();
        details.Children.Add(button);
    }

    private static TextBlock Wrapped(string text, double opacity)
    {
        return new TextBlock { Text = text, Opacity = opacity, TextWrapping = TextWrapping.Wrap };
    }
}
