// CharacterChooserWindow.cs (subset 3.3 Interface)
//
// WHAT: a small window to choose one person (format 1.13): a father, a
// mother, an adoptive parent, a spouse. The searchable list of characters
// (CharacterBrowser.cs), "Choose" and "Cancel". People who cannot be
// chosen (the person being edited) are left out of the list.
//
// WHY A WINDOW AND NOT A DROP-DOWN LIST: a map may hold thousands of
// characters; a drop-down list cannot be searched comfortably.

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Chooses one person (see the file header).</summary>
public sealed class CharacterChooserWindow : Window
{
    private readonly CharacterBrowser browser;
    private string? chosenId;

    private CharacterChooserWindow(string title, List<CharacterRow> rows)
    {
        Title = title;
        Width = 460;
        Height = 520;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        browser = new CharacterBrowser(() => rows);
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
        content.Children.Add(browser);
        Content = content;
        Opened += (sender, e) => browser.FocusSearch();
        browser.Reload();
    }

    /// <summary>Opens the window and waits for a choice.</summary>
    /// <param name="owner">The window it belongs to.</param>
    /// <param name="title">What is chosen, for example "Choose the father".</param>
    /// <param name="rows">The people who may be chosen.</param>
    /// <returns>The chosen character's ID, or null when cancelled.</returns>
    public static async Task<string?> ChooseAsync(Window owner, string title, List<CharacterRow> rows)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(rows);
        CharacterChooserWindow window = new CharacterChooserWindow(title, rows);
        await window.ShowDialog(owner);
        return window.chosenId;
    }

    private void Choose(CharacterRow row)
    {
        chosenId = row.Id;
        Close();
    }
}
