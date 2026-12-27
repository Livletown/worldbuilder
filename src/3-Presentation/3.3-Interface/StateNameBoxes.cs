// StateNameBoxes.cs (subset 3.3 Interface)
//
// WHAT: the three boxes of a state's names in the States window (0.79.0,
// format 1.34): title, short name (with its Generate button), long name, in
// the order they are read: "Kingdom of", "France", "Kingdom of France".
//
// WHY THE LONG NAME SHOWS IN GREY: most long names are the title and the
// short name. The empty box shows that name in grey while the user types,
// so there is nothing to fill in, and typing in it replaces the made name
// ("Union of Soviet Socialist Republics").
//
// WHY A LINE ABOUT THE SHORT NAME: a title found at the start of the short
// name is taken off it when saving. With an unfinished title ("Kingdom" for
// "Kingdom of France") that would leave "of France", so the line shows the
// short name to come before anything is saved.

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Attributes;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The boxes of a state's short name, title and long name (see the file header).</summary>
public sealed class StateNameBoxes : StackPanel
{
    private readonly TextBox shortName;
    private readonly TextBox title;
    private readonly TextBox longName;
    private readonly TextBlock shortNameToCome = new TextBlock { Opacity = 0.75, TextWrapping = TextWrapping.Wrap };

    /// <summary>Makes the boxes, filled with a state's names.</summary>
    /// <param name="state">The state.</param>
    /// <param name="withGenerate">Puts the Generate button beside the box of the short name.</param>
    public StateNameBoxes(PoliticalState state, Func<TextBox, Control> withGenerate)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(withGenerate);
        Spacing = 4;
        shortName = new TextBox { Name = "ShortNameBox", Text = state.Name, PlaceholderText = "France, or USSR" };
        title = new TextBox { Name = "TitleBox", Text = state.Title, PlaceholderText = "Kingdom of" };
        longName = new TextBox { Name = "LongNameBox", Text = state.WrittenLongName };
        shortName.TextChanged += (sender, e) => ShowNamesToCome();
        title.TextChanged += (sender, e) => ShowNamesToCome();
        ShowNamesToCome();

        Children.Add(Row("Title", title, "What comes before the short name in the long one. A short name that already begins with it loses it when you save."));
        Children.Add(Row("Short name", withGenerate(shortName), "The country's name alone, or an abbreviation."));
        Children.Add(shortNameToCome);
        Children.Add(Row("Long name", longName, "Leave it empty: the title and the short name make it (in grey). Or write one without a title, "
            + "such as Union of Soviet Socialist Republics. View > State names chooses which name the map writes."));
    }

    /// <summary>The state with the names typed. A title typed at the start of the short name too is taken off it.</summary>
    /// <param name="state">The state.</param>
    /// <returns>The renamed copy.</returns>
    public PoliticalState Rename(PoliticalState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return state.WithNames(TypedShortName(), Typed(title), Typed(longName));
    }

    // The long name made from the title and the short name, in grey in the
    // empty box; and the short name, when the title will be taken off it.
    private void ShowNamesToCome()
    {
        longName.PlaceholderText = StateNames.LongNameOf(TypedShortName(), Typed(title), "");
        shortNameToCome.Text = "The short name becomes: " + TypedShortName();
        shortNameToCome.IsVisible = TypedShortName() != Typed(shortName);
    }

    private string TypedShortName()
    {
        return StateNames.WithoutTitle(Typed(shortName), Typed(title));
    }

    private static string Typed(TextBox box)
    {
        return (box.Text ?? "").Trim();
    }

    // A label, a box, and its explanation behind an "i". The label is at the
    // top, not in the middle: the Generate row has a second line under its box.
    private static Control Row(string label, Control box, string explanation)
    {
        DockPanel row = new DockPanel();
        TextBlock name = new TextBlock { Text = label, Width = 84, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 7, 0, 0) };
        InfoButton info = new InfoButton(explanation) { VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(4, 7, 0, 0) };
        DockPanel.SetDock(name, Dock.Left);
        DockPanel.SetDock(info, Dock.Right);
        row.Children.Add(name);
        row.Children.Add(info);
        row.Children.Add(box);
        return row;
    }
}
