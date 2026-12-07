// MainWindowTags.cs (subset 3.3 Interface)
//
// WHAT: another part of the MainWindow class: TAGS and HIDDEN attributes
// and groups (format 1.11, the project owner's request after 0.18.0:
// "tag and organise groups and attributes so that the user does not feel
// overwhelmed; he can hide some, following a tag, or even without"):
//   - the "Tag" list next to the map modes keeps only the attributes with
//     that tag in the "Map mode" list (and so on the keys 1 to 9);
//   - View > Show hidden attributes and groups lists the hidden ones anyway
//     (not saved: a map always opens with them hidden);
//   - View > Hide or show by tag... hides or shows at once everything with
//     a tag, character attributes included (MapEditor.HideOrShowTag, one
//     undo step).
// One attribute or group is hidden or tagged in its own window
// (Attributes > Edit..., the group list).
//
// WHY: with dozens of attributes and thousands of groups, the lists must
// show what is being worked on, without deleting the rest.

using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Tags and hidden items in the main window (see the file header).</summary>
public sealed partial class MainWindow
{
    // The "Hide or show by tag" window while it is open, else null.
    private Window? tagsWindow;

    private const string AllTagsLabel = "(all tags)";

    private bool fillingTags;
    private bool tagBoxConnected;

    // The tag chosen in the "Tag" list, or null for all.
    private string? ChosenTag()
    {
        string? chosen = MapTagBox.SelectedItem as string;
        return chosen == null || chosen == AllTagsLabel ? null : chosen;
    }

    // Fills the "Tag" list with the map's tags, keeping the choice when it still exists.
    private void FillTagBox()
    {
        if (!tagBoxConnected)
        {
            tagBoxConnected = true;
            MapTagBox.SelectionChanged += (sender, e) =>
            {
                if (!fillingTags)
                {
                    FillMapModes();
                }
            };
        }

        string? chosen = ChosenTag();
        List<string> items = new List<string> { AllTagsLabel };
        if (session != null)
        {
            items.AddRange(AllTagsOf(session.Editor));
        }

        fillingTags = true;
        MapTagBox.ItemsSource = items;
        int index = chosen == null ? 0 : items.IndexOf(chosen);
        MapTagBox.SelectedIndex = index < 0 ? 0 : index;
        MapTagBox.IsVisible = items.Count > 1;
        fillingTags = false;
    }

    /// <summary>Lists hidden attributes and groups anyway, or hides them again (View menu).</summary>
    /// <param name="shown">True to list them.</param>
    public void ShowHiddenItems(bool shown)
    {
        ShowHiddenMenuCheck.IsChecked = shown;
        if (session == null)
        {
            return;
        }

        session.ShowHidden = shown;
        FillMapModes();
        RefreshPaintRow();
        AttributeSidePanel.Refresh();
    }

    private void OnShowHiddenClick(object? sender, RoutedEventArgs e)
    {
        ShowHiddenItems(ShowHiddenMenuCheck.IsChecked != true);
    }

    /// <summary>
    /// Hides or shows everything with a tag (attributes, groups, states and,
    /// format 1.16, character attributes), as one undo step (MapEditorTags.cs).
    /// </summary>
    /// <param name="tag">The tag.</param>
    /// <param name="hidden">True to hide.</param>
    /// <returns>What happened, or null without a map.</returns>
    public CommandResult? HideTag(string tag, bool hidden)
    {
        if (session == null)
        {
            return null;
        }

        CommandResult result = session.Editor.HideOrShowTag(tag, hidden);
        MessageText.Text = result.WasDone
            ? (hidden ? "Hid" : "Showed") + " everything tagged '" + tag + "' (Ctrl+Z to undo)."
            : "Not done: " + result.RefusalReason;
        return result;
    }

    // The tags of the province attributes and groups and of the character and state attributes, once each, sorted.
    private static List<string> AllTagsOf(MapEditor editor)
    {
        List<string> all = editor.Attributes.AllTags();
        all.AddRange(editor.Characters.CharacterAttributeTags());
        all.AddRange(editor.Characters.StateAttributeTags());  // format 1.18
        List<string> tags = new List<string>(TagList.Clean(all));
        tags.Sort(System.StringComparer.OrdinalIgnoreCase);
        return tags;
    }

    private void OnTagsClick(object? sender, RoutedEventArgs e)
    {
        OpenTagsWindow();
    }

    // A small window: one row per tag, with "Hide" and "Show" buttons. It
    // does not block the main window (ToolWindows.cs); asking again brings
    // it to the front, and its rows follow the tags given meanwhile.
    private void OpenTagsWindow()
    {
        if (tagsWindow != null)
        {
            tagsWindow.Activate();
            return;
        }

        Window window = new Window
        {
            Title = "Hide or show by tag",
            SizeToContent = SizeToContent.WidthAndHeight,
            CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
        };
        window.Content = MakeTagRows(window);
        if (session != null)
        {
            ToolWindows.FollowChanges(window, session.Editor, () => window.Content = MakeTagRows(window));
        }

        tagsWindow = window;
        window.Closed += (s, a) => tagsWindow = null;
        _ = ToolWindows.ShowBeside(window, this);
    }

    // The rows of the tags window, for the tags there are now.
    private StackPanel MakeTagRows(Window window)
    {
        List<string> tags = session == null ? new List<string>() : AllTagsOf(session.Editor);
        StackPanel rows = new StackPanel { Margin = new Avalonia.Thickness(14), Spacing = 6 };
        rows.Children.Add(new TextBlock
        {
            Text = tags.Count == 0
                ? "Nothing is tagged yet. Give tags in Attributes > Edit... (an attribute, or a group in its list)."
                : "Hidden attributes and groups are left out of the lists; they stay on the map and in the file.",
            MaxWidth = 380,
            TextWrapping = Avalonia.Media.TextWrapping.Wrap,
        });
        foreach (string tag in tags)
        {
            StackPanel row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
            row.Children.Add(new TextBlock { Text = tag, Width = 180, VerticalAlignment = VerticalAlignment.Center });
            Button hide = new Button { Content = "Hide" };
            hide.Click += (s, a) => HideTag(tag, true);
            Button show = new Button { Content = "Show" };
            show.Click += (s, a) => HideTag(tag, false);
            row.Children.Add(hide);
            row.Children.Add(show);
            rows.Children.Add(row);
        }

        Button close = new Button { Content = "Close", HorizontalAlignment = HorizontalAlignment.Right };
        close.Click += (s, a) => window.Close();
        rows.Children.Add(close);
        return rows;
    }
}
