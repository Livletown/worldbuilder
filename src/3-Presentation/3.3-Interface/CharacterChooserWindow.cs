// CharacterChooserWindow.cs (subset 3.3 Interface)
//
// WHAT: a small window to choose one person (format 1.13): a father, a
// mother, an adoptive parent, a spouse. The searchable list of characters
// (CharacterBrowser.cs), "Choose" and "Cancel". People who cannot be
// chosen (the person being edited) are left out of the list. The same
// window chooses a lineage (format 1.14): its rows are lineages then.
//
// WHO HOLDS A FUNCTION (ChooseHolderAsync, 0.56.0, the project owner's
// request): the window then also has the Characters window's filter
// (CharacterFilterPanel.cs), and starts with only the people alive when
// the new holder would start, since the dead cannot rule. The user can
// change or clear the filter.
//
// WHY A WINDOW AND NOT A DROP-DOWN LIST: a map may hold thousands of
// characters; a drop-down list cannot be searched comfortably.

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Chooses one person (see the file header).</summary>
public sealed class CharacterChooserWindow : Window
{
    private readonly CharacterBrowser browser;
    private string? chosenId;

    private CharacterChooserWindow(string title, CharacterBrowser browser, string note = "")
    {
        this.browser = browser;
        Title = title;
        Width = 560;
        Height = 600;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        browser.Picked += (sender, row) => Choose(row);

        Button choose = new Button { Content = "Choose", IsDefault = true };
        choose.Click += (sender, e) =>
        {
            if (browser.SelectedRow != null)
            {
                Choose(browser.SelectedRow);
            }
        };
        Button cancel = new Button { Content = "Cancel", IsCancel = true };
        cancel.Click += (sender, e) => Close();
        StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 8, 0, 0) };
        buttons.Children.Add(choose);
        buttons.Children.Add(cancel);

        DockPanel content = new DockPanel { Margin = new Thickness(12) };
        DockPanel.SetDock(buttons, Dock.Bottom);
        content.Children.Add(buttons);
        if (note.Length > 0)
        {
            TextBlock noteText = new TextBlock { Text = note, Opacity = 0.75, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) };
            DockPanel.SetDock(noteText, Dock.Bottom);
            content.Children.Add(noteText);
        }

        content.Children.Add(browser);
        Content = content;
        Opened += (sender, e) => browser.FocusSearch();
        browser.Reload();
    }

    /// <summary>Opens the window and waits for a choice.</summary>
    /// <param name="owner">The window it belongs to.</param>
    /// <param name="title">What is chosen, for example "Choose the father".</param>
    /// <param name="rows">The people (or lineages) who may be chosen.</param>
    /// <param name="noun">What a row is, for the count: "character" unless given (for example "lineage").</param>
    /// <returns>The chosen row's ID, or null when cancelled.</returns>
    public static async Task<string?> ChooseAsync(Window owner, string title, List<CharacterRow> rows, string noun = "character")
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(rows);
        CharacterChooserWindow window = new CharacterChooserWindow(title, new CharacterBrowser(() => rows, noun));
        await ToolWindows.AskAsync(window, owner);
        return window.chosenId;
    }

    /// <summary>Opens the window, with a filter, to choose who holds a function (see the file header).</summary>
    /// <param name="owner">The window it belongs to.</param>
    /// <param name="session">The open map's editing session.</param>
    /// <param name="functionName">The function's name, for example "King of Runios".</param>
    /// <param name="start">The number at which the new holder starts, or null when not known: everyone is then listed.</param>
    /// <returns>The chosen person's ID, or null when cancelled.</returns>
    public static async Task<string?> ChooseHolderAsync(Window owner, EditingSession session, string functionName, double? start)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(session);
        CharacterFilterPanel filter = new CharacterFilterPanel(session);
        string title = "Who holds " + functionName + "?";
        string note = "";
        if (start != null)
        {
            filter.StartWithAliveAt(start.Value);
            title = "Who holds " + functionName + " from " + CharacterDate.NumberText(start.Value) + "?";
            note = "The new holder starts in " + CharacterDate.NumberText(start.Value) + ", whatever year is typed above. You can change it afterwards in the table.";
        }

        CharacterBrowser browser = new CharacterBrowser(
            // Without a date in the filter, "alive, 34" is told when the new holder starts, else at the date shown.
            () => CharacterListing.RowsOf(session.Editor.Characters, filter.AliveAt ?? start ?? CharactersWindow.ShownNumber(session.Editor)),
            "character",
            filter);
        CharacterChooserWindow window = new CharacterChooserWindow(title, browser, note);
        await ToolWindows.AskAsync(window, owner);
        return window.chosenId;
    }

    private void Choose(CharacterRow row)
    {
        chosenId = row.Id;
        Close();
    }
}
