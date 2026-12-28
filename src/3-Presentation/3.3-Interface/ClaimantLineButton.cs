// ClaimantLineButton.cs (subset 3.3 Interface)
//
// WHAT: in an event of a throne, the button that says which line takes the throne, among
// those that lost it before and claim it: [House Alding, coup of 1120 v].
//
// WHY A MENU FILLED WHEN IT OPENS, not a list: which lines claim the throne depends on all
// the other events and their years, and their names on the history made last.

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>A line that claims a throne, as the user reads it.</summary>
/// <param name="Id">Its Id (ClaimantLine.cs, subset 1.22).</param>
/// <param name="Words">For example "House Alding, coup of 1120"; without the name as long as nobody has it.</param>
internal sealed record LineChoice(string Id, string Words);

/// <summary>Chooses a line that claims the throne (see the file header).</summary>
internal sealed class ClaimantLineButton : UserControl
{
    private readonly Func<IReadOnlyList<LineChoice>> offered;
    private readonly Button button = new Button { MaxWidth = 280 };
    private string shown = "";

    /// <summary>Creates the button, with nothing chosen.</summary>
    /// <param name="offered">Gives the lines that can take the throne now.</param>
    public ClaimantLineButton(Func<IReadOnlyList<LineChoice>> offered)
    {
        this.offered = offered;
        button.Flyout = LateMenu.Make(Fill);
        Content = button;
        Show("Which line?");
    }

    /// <summary>Raised when a line was chosen in the menu.</summary>
    public event EventHandler? Changed;

    /// <summary>The line chosen, or null. After setting it, call <see cref="Follow"/> to show its name.</summary>
    public string? PickedId { get; set; }

    /// <summary>The words on the button (for tests).</summary>
    internal string Words
    {
        get { return shown; }
    }

    /// <summary>Chooses the first line offered, unless one of them is chosen already: there is often only one.</summary>
    public void PickFirst()
    {
        IReadOnlyList<LineChoice> lines = offered();
        if (!lines.Any(line => line.Id == PickedId))
        {
            PickedId = lines.FirstOrDefault()?.Id;
        }
    }

    /// <summary>Shows the name of the line again.</summary>
    /// <param name="nameOf">Gives the words for a line, or null when its event is gone.</param>
    public void Follow(Func<string, string?> nameOf)
    {
        Show((PickedId == null ? null : nameOf(PickedId)) ?? "Which line?");
    }

    private void Show(string words)
    {
        if (words != shown)
        {
            shown = words;
            button.Content = UiIcon.WordsWithArrow(words);
            ToolTip.SetTip(button, words);
        }
    }

    private void Fill(MenuFlyout menu)
    {
        IReadOnlyList<LineChoice> lines = offered();
        foreach (LineChoice line in lines)
        {
            MenuItem item = new MenuItem { Header = line.Words };
            item.Click += (sender, e) =>
            {
                PickedId = line.Id;
                Show(line.Words);
                Changed?.Invoke(this, EventArgs.Empty);
            };
            menu.Items.Add(item);
        }

        if (lines.Count == 0)
        {
            menu.Items.Add(new MenuItem { Header = "No line claims the throne in that year", IsEnabled = false });
        }
    }
}
