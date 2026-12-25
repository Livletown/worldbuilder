// GroupChooserWindow.cs (subset 3.3 Interface)
//
// WHAT: the window that finds a group among thousands (0.18.0), opened by
// the "Find..." buttons of the side panel and of the Paint row. It shows
// the searchable, sortable list (ObjectBrowser, subset 3.5) of one level of a family,
// with how many provinces each group holds, and:
//   - "Choose" (or a double-click, or Enter in the search box): closes the
//     window and hands back the group, which the side panel places the
//     selected provinces in, or the Paint tool paints with;
//   - "(none)": hands back "no group" (take the provinces out of the level);
//   - a star: makes the group a favourite or not, at once (an undoable
//     command, run by the owner through the function given);
//   - "Show on map": selects the group's provinces and zooms to them,
//     leaving this window open to look at another group.
//
// WHY: the drop-down lists of the side panel and the Paint row only hold
// the favourites and the recently used groups (GroupListing.ShortList);
// this window reaches every group, by typing a few letters.

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Threading;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Presentation.ObjectLists;

namespace Worldbuilder.Presentation.Interface;

/// <summary>What the group chooser hands back: a group, or "no group" (GroupId null).</summary>
/// <param name="GroupId">The group chosen, or null for "(none)".</param>
public sealed record GroupChoice(string? GroupId);

/// <summary>
/// Finds a group of one level (see the file header).
/// Example: <c>GroupChoice? choice = await GroupChooserWindow.AskAsync(owner, () => book.Find(id), level, ...);</c>.
/// </summary>
public sealed class GroupChooserWindow : Window
{
    private readonly ObjectBrowser browser;
    private GroupChoice? choice;

    private GroupChooserWindow(Func<AttributeDefinition?> family, GroupLevel level, Func<string, int>? countOf,
        Action<string, bool>? setFavourite, Action<string>? showOnMap, bool showHidden, IListFolders? folders)
    {
        Title = "Find a group: " + (level.Name.Length > 0 ? level.Name : "(level without a name)");
        Width = 640;
        Height = 560;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        browser = GroupList.MakeChooser(family()?.Id ?? "", level.Id, () => Rows(family, level.Id), countOf, folders, showHidden);
        browser.Picked += (sender, row) => Finish(new GroupChoice(row.Id));
        browser.StarClicked += (sender, row) =>
        {
            setFavourite?.Invoke(row.Id, !row.Favourite);

            // After the click: the star clicked must not be removed while it handles it.
            Dispatcher.UIThread.Post(() => browser.Reload());
        };

        Button choose = new Button { Content = "Choose" };
        choose.Click += (sender, e) =>
        {
            ObjectRow? row = browser.SelectedRow;
            if (row != null)
            {
                Finish(new GroupChoice(row.Id));
            }
        };
        Button none = new Button { Content = "(none)" };
        ToolTip.SetTip(none, "No group of this level");
        none.Click += (sender, e) => Finish(new GroupChoice(null));
        Button show = new Button { Content = "Show on map", IsVisible = showOnMap != null };
        ToolTip.SetTip(show, "Selects the group's provinces and zooms to them; this window stays open");
        show.Click += (sender, e) =>
        {
            ObjectRow? row = browser.SelectedRow;
            if (row != null)
            {
                showOnMap?.Invoke(row.Id);
            }
        };
        Button cancel = new Button { Content = "Cancel", IsCancel = true };
        cancel.Click += (sender, e) => Finish(null);

        StackPanel buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 6,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 8, 0, 0),
        };
        buttons.Children.Add(show);
        buttons.Children.Add(none);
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

    /// <summary>Shows the window and waits for a choice.</summary>
    /// <param name="owner">The main window.</param>
    /// <param name="family">Returns the family as it is now (read again after each star).</param>
    /// <param name="level">The level whose groups are offered.</param>
    /// <param name="countOf">How many provinces a group holds, or null to show no numbers.</param>
    /// <param name="setFavourite">Stars a group (true) or not (false), or null when stars cannot change here.</param>
    /// <param name="showOnMap">Selects a group's provinces and zooms to them, or null for no such button.</param>
    /// <param name="showHidden">False to leave hidden groups out (format 1.11; View > Show hidden).</param>
    /// <param name="folders">The folders the groups were put in, or null to show none.</param>
    /// <returns>The choice, or null after Cancel.</returns>
    public static async Task<GroupChoice?> AskAsync(Window owner, Func<AttributeDefinition?> family, GroupLevel level,
        Func<string, int>? countOf, Action<string, bool>? setFavourite, Action<string>? showOnMap, bool showHidden = true, IListFolders? folders = null)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(family);
        ArgumentNullException.ThrowIfNull(level);
        GroupChooserWindow window = new GroupChooserWindow(family, level, countOf, setFavourite, showOnMap, showHidden, folders);
        await ToolWindows.AskAsync(window, owner);
        return window.choice;
    }

    // The rows of the level (the list leaves out the hidden ones, format 1.11).
    private static List<GroupRow> Rows(Func<AttributeDefinition?> family, string levelId)
    {
        AttributeDefinition? now = family();
        return now == null ? new List<GroupRow>() : GroupListing.RowsOf(now, levelId);
    }

    private void Finish(GroupChoice? chosen)
    {
        choice = chosen;
        Close();
    }
}
