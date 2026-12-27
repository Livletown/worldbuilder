// CharacterChooserWindow.cs (subset 3.3 Interface)
//
// WHAT: a small window to choose one person (format 1.13): a father, a
// mother, an adoptive parent, a spouse. The list of characters (ObjectBrowser,
// subset 3.5, with its search, filter and folders), "Choose" and "Cancel". People who cannot be
// chosen (the person being edited) are left out of the list. The same
// window chooses a lineage (format 1.14): its rows are lineages then.
//
// SEVERAL AT ONCE (ChooseSeveralAsync, 0.92.0, the project owner's request): wherever
// people are ADDED to something (ancestors, members of a dynasty), the list takes
// Ctrl+click, Shift+click and Ctrl+A like every other list, and the button counts them.
//
// WHO HOLDS A FUNCTION (ChooseHoldersAsync, 0.56.0, the project owner's
// request): the window starts with only the people alive when
// the new holder would start, since the dead cannot rule. The user can
// change or clear the filter.
//
// WHY A WINDOW AND NOT A DROP-DOWN LIST: a map may hold thousands of
// characters; a drop-down list cannot be searched comfortably.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Worldbuilder.Model.Characters;
using Worldbuilder.Presentation.ObjectLists;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Chooses one person (see the file header).</summary>
public sealed class CharacterChooserWindow : Window
{
    private readonly ObjectBrowser browser;
    private IReadOnlyList<string> chosenIds = new List<string>();

    private CharacterChooserWindow(string title, ObjectBrowser browser, string note = "")
    {
        this.browser = browser;
        Title = title;
        Width = 620;
        Height = 680;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        browser.Picked += (sender, row) => Choose(new[] { row.Id });

        Button choose = new Button { Content = "Choose", IsDefault = true };
        choose.Click += (sender, e) =>
        {
            if (browser.SelectedIds.Count > 0)
            {
                Choose(browser.SelectedIds);
            }
        };
        browser.SelectionChanged += (sender, e) =>
            choose.Content = browser.SelectedIds.Count > 1 ? "Choose these " + browser.SelectedIds.Count.ToString(CultureInfo.InvariantCulture) : "Choose";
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
            Control noteText = InfoButton.Line(note, "Whatever year is typed in the filter above. You can change it afterwards in the table.", 0.75);
            noteText.Margin = new Thickness(0, 6, 0, 0);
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
    /// <param name="list">The list to choose from (CharacterList.MakeChooser, LineageList.MakeChooser).</param>
    /// <returns>The chosen row's ID, or null when cancelled.</returns>
    public static async Task<string?> ChooseAsync(Window owner, string title, ObjectBrowser list)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(list);
        IReadOnlyList<string> chosen = await ChooseSeveralAsync(owner, title, list);
        return chosen.Count == 0 ? null : chosen[0];
    }

    /// <summary>The same for one or several rows; the list must have been made for several (CharacterList.MakeChooser, "several").</summary>
    /// <param name="owner">The window it belongs to.</param>
    /// <param name="title">What is chosen, for example "Choose ancestors".</param>
    /// <param name="list">The list to choose from.</param>
    /// <returns>The chosen rows' IDs, in the order of the list; empty when cancelled.</returns>
    public static async Task<IReadOnlyList<string>> ChooseSeveralAsync(Window owner, string title, ObjectBrowser list)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(list);
        CharacterChooserWindow window = new CharacterChooserWindow(title, list);
        await ToolWindows.AskAsync(window, owner);
        return window.chosenIds;
    }

    /// <summary>Opens the window, with a filter, to choose who holds a function (see the file header).</summary>
    /// <param name="owner">The window it belongs to.</param>
    /// <param name="session">The open map's editing session.</param>
    /// <param name="functionName">The function's name, for example "King of Runios".</param>
    /// <param name="start">The number at which the new holder starts, or null when not known: everyone is then listed.</param>
    /// <returns>The IDs of the people chosen, one or several; empty when cancelled.</returns>
    public static async Task<IReadOnlyList<string>> ChooseHoldersAsync(Window owner, EditingSession session, string functionName, double? start)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(session);
        ObjectFilterPanel filter = new ObjectFilterPanel(session, new CharacterFilterSubject(session)) { UsualAgesAt = start };
        string title = "Who holds " + functionName + "?";
        string note = "";
        if (start != null)
        {
            filter.StartWithDate(start.Value);
            title = "Who holds " + functionName + " from " + CharacterDate.NumberText(start.Value) + "?";
            note = "The new holder starts in " + CharacterDate.NumberText(start.Value) + ".";
        }

        // Without a date in the filter, "alive, 34" is told when the new holder starts, else at the date shown.
        ObjectBrowser browser = CharacterList.MakeChooser(session, null, filter, several: true);
        CharacterChooserWindow window = new CharacterChooserWindow(title, browser, note);
        await ToolWindows.AskAsync(window, owner);
        return window.chosenIds;
    }

    private void Choose(IReadOnlyList<string> ids)
    {
        chosenIds = ids;
        Close();
    }
}
