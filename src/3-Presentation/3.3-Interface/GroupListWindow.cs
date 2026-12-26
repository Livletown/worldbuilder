// GroupListWindow.cs (subset 3.3 Interface)
//
// WHAT: the window with the groups of one level of a family, opened from
// the attribute window by its "Groups..." button (0.18.0). It shows the
// searchable, sortable list (ObjectBrowser, subset 3.5) and, under it, the selected
// group: its name, colour and star, and "Remove". "Add a group" adds one.
// Everything changes the attribute window's draft only: nothing reaches
// the map until OK there (Cancel there drops it all), as before.
//
// FORMAT 1.11: under the name, the group's tags and "Hidden", and, in an
// overlapping family, "Also in": its other larger groups (GroupListWindowLinks.cs).
//
// WHY A SEPARATE WINDOW: the project owner's request. With thousands of
// groups, the attribute window listed every one of them, one row of boxes
// each; he asked for the list to open in its own window, on a button.

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Threading;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Presentation.Look;
using Worldbuilder.Presentation.ObjectLists;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The groups of one level, editable (see the file header). Example: <c>await GroupListWindow.ShowAsync(owner, draft, level, previous);</c>.</summary>
public sealed partial class GroupListWindow : Window
{
    private readonly AttributeDraft draft;
    private readonly LevelDraft level;
    private readonly AttributeDefinition? previous;
    private readonly ObjectBrowser browser;
    private readonly TextBlock statusText = new TextBlock { Opacity = 0.75, TextWrapping = Avalonia.Media.TextWrapping.Wrap, Margin = new Thickness(8, 0) };
    private readonly StackPanel editor = new StackPanel { Spacing = 6, Margin = new Thickness(0, 8, 0, 0) };

    internal GroupListWindow(AttributeDraft draft, LevelDraft level, AttributeDefinition? previous)
    {
        this.draft = draft;
        this.level = level;
        this.previous = previous;
        Title = "Groups of the level " + (level.Name.Trim().Length > 0 ? level.Name.Trim() : "(no name)");
        Width = 680;
        Height = 640;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        browser = GroupList.Make(draft, level, Rows, message => statusText.Text = message, () => Dispatcher.UIThread.Post(() =>
        {
            // After an action of the list: the boxes too (a tag given there must show in the Tags box).
            browser!.Reload();
            FillEditor();
        }));
        // The browser reports only a change of group: a reload that selects
        // the same group again leaves the editor as it is.
        browser.SelectionChanged += (sender, e) => FillEditor();
        browser.StarClicked += (sender, row) =>
        {
            GroupDraft? group = Find(row.Id);
            if (group != null)
            {
                group.Favourite = !group.Favourite;
                ReloadLater();
            }
        };

        Button add = new Button { Content = "Add a group" };
        add.Click += (sender, e) =>
        {
            GroupDraft group = draft.AddGroup(level.Id);
            group.Name = "New group";
            browser.SearchText = "";
            browser.Reload(group.Id);
        };
        Button close = new Button { Content = "Close", HorizontalAlignment = HorizontalAlignment.Right };
        close.Click += (sender, e) => Close();
        DockPanel buttons = new DockPanel { Margin = new Thickness(0, 8, 0, 0) };
        DockPanel.SetDock(close, Dock.Right);
        buttons.Children.Add(close);
        buttons.Children.Add(add);
        buttons.Children.Add(statusText);

        DockPanel content = new DockPanel { Margin = new Thickness(12) };
        DockPanel.SetDock(buttons, Dock.Bottom);
        DockPanel.SetDock(editor, Dock.Bottom);
        content.Children.Add(buttons);
        content.Children.Add(editor);
        content.Children.Add(browser);
        Content = content;
        browser.Reload();
        FillEditor();
        Opened += (sender, e) => browser.FocusSearch();
    }

    /// <summary>Shows the window and waits until it is closed. The changes are in the draft.</summary>
    /// <param name="owner">The attribute window.</param>
    /// <param name="draft">The family being edited.</param>
    /// <param name="level">The level whose groups are shown.</param>
    /// <param name="previous">The family as it is on the map (for the larger groups and "last used"), or null for a new one.</param>
    /// <returns>A task that ends when the window closes.</returns>
    public static Task ShowAsync(Window owner, AttributeDraft draft, LevelDraft level, AttributeDefinition? previous)
    {
        ArgumentNullException.ThrowIfNull(owner);
        GroupListWindow window = new GroupListWindow(draft, level, previous);
        return ToolWindows.AskAsync(window, owner);
    }

    /// <summary>The searchable list (for the tests).</summary>
    internal ObjectBrowser Browser
    {
        get { return browser; }
    }

    /// <summary>The rows of the level, as the draft has them now.</summary>
    /// <returns>One row per group of the level.</returns>
    public List<GroupRow> Rows()
    {
        List<GroupRow> rows = new List<GroupRow>();
        for (int i = 0; i < draft.Groups.Count; i++)
        {
            GroupDraft group = draft.Groups[i];
            if (group.LevelId != level.Id)
            {
                continue;
            }

            // Which group lies in which is set on the map (side panel), so the
            // larger group and "last used" come from the family as it is there.
            ProvinceGroup? old = previous?.FindGroup(group.Id);
            string larger = old?.ParentId == null ? "" : previous!.FindGroup(old.ParentId)?.Name ?? "";
            rows.Add(new GroupRow(group.Id, group.Name, group.ColourText, LargerNames(larger, group), group.Favourite, old?.LastUsed ?? 0, i,
                group.TagsText, group.Hidden));
        }

        return rows;
    }

    // Reloads the list once the current click or focus change is over: the
    // star or box being used must not be removed while it handles it (the
    // same reason as Dispatcher.Post in AttributePanelGroupEdits.cs). The
    // group selected then (perhaps one just clicked) stays selected.
    private void ReloadLater()
    {
        Dispatcher.UIThread.Post(() => browser.Reload());
    }

    private GroupDraft? Find(string groupId)
    {
        return draft.Groups.Find(group => group.Id == groupId);
    }

    // The selected group's name, colour, star and Remove. (Removing the
    // focused name box fires its LostFocus: that only asks for a reload
    // later, never in the middle of this rebuild.)
    private void FillEditor()
    {
        editor.Children.Clear();
        if (browser.SelectedIds.Count > 1)
        {
            // Removing, copying and tagging several: the list's "Actions" menu.
            editor.Children.Add(InfoButton.Line(CountWords.Of(browser.SelectedIds.Count, "group") + " selected.", "\"Actions\" (or a right-click) copies, tags or removes them.", 0.7));
            return;
        }

        ObjectRow? row = browser.SelectedRow;
        GroupDraft? group = row == null ? null : Find(row.Id);
        if (group == null)
        {
            editor.Children.Add(InfoButton.Line("Select a group.", "Then rename it, change its colour or remove it here.", 0.7));
            return;
        }

        StackPanel line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        TextBox nameBox = new TextBox { Text = group.Name, Width = 200, PlaceholderText = "Name, e.g. Brittany" };
        nameBox.TextChanged += (sender, e) => group.Name = nameBox.Text ?? "";

        // The list is sorted again once the name is finished, not at each letter.
        nameBox.LostFocus += (sender, e) => ReloadLater();
        line.Children.Add(nameBox);
        line.Children.Add(AttributeDialog.MakeColourEditor(group.ColourText, text => group.ColourText = text));
        CheckBox star = new CheckBox { Content = "Favourite", IsChecked = group.Favourite };
        star.Click += (sender, e) =>
        {
            group.Favourite = star.IsChecked == true;
            ReloadLater();
        };
        line.Children.Add(star);
        Button remove = new Button { Content = "Remove" };
        ToolTip.SetTip(remove, "On OK, its provinces go to the larger group it was in (Ctrl+Z brings it back).");
        remove.Click += (sender, e) =>
        {
            draft.Groups.Remove(group);
            ReloadLater();  // the list then selects nothing, and the editor empties
        };
        line.Children.Add(remove);
        editor.Children.Add(line);
        editor.Children.Add(MakeLabelsLine(group));
        if (draft.GroupsMayOverlap)
        {
            editor.Children.Add(MakeAlsoInLine(group));
        }
    }
}
