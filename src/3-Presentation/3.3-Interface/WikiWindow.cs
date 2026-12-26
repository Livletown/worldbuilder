// WikiWindow.cs (subset 3.3 Interface)
//
// WHAT: Help > "Wiki": the pages that explain every feature. On the left
// the pages, part by part, under a search box; on the right the page open.
// The pages themselves are texts in docs/wiki (subset 3.8 reads them).
//
// WHY INSIDE THE APP and not only on GitHub: it works without the Internet,
// stays beside the map, belongs to the version in use and shows the user's
// own keys.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Presentation.Look;
using Worldbuilder.Presentation.Wiki;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Shows the wiki (see the file header).</summary>
public sealed class WikiWindow : Window
{
    private readonly WikiLibrary library = WikiFiles.ReadAll();
    private readonly Func<ShortcutKeys> keys;
    private readonly TextBox searchBox = new TextBox { PlaceholderText = "Search in the wiki" };
    private readonly ListBox list = new ListBox();
    private readonly ScrollViewer sheet = new ScrollViewer { Padding = new Thickness(18, 10, 24, 18), HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled };
    private readonly Button backButton = new Button { Content = new UiIcon { Kind = "Previous" } };
    private readonly Stack<(WikiPage Page, double Scroll)> before = new Stack<(WikiPage Page, double Scroll)>();
    private WikiPageView? shown;
    private bool filling;  // the list is being filled: its choice is not the user's

    private WikiWindow(Func<ShortcutKeys> keys)
    {
        this.keys = keys;
        Title = "Wiki";
        Width = 1060;
        Height = 720;
        MinWidth = 640;
        MinHeight = 400;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Content = MakeContent();
        searchBox.TextChanged += (sender, e) => FillList();
        list.SelectionChanged += (sender, e) => OpenChosen();
        FillList();
        Show(library.Home, 0);
        Closed += (sender, e) => shown?.Release();
    }

    /// <summary>The page shown.</summary>
    public WikiPage PageShown
    {
        get { return shown!.Page; }
    }

    /// <summary>Opens the window beside the map, or brings the open one to the front.</summary>
    /// <param name="main">The main window.</param>
    /// <param name="keys">Gives the keys in use (they may change while the window is open).</param>
    /// <returns>The window.</returns>
    public static WikiWindow Open(Window main, Func<ShortcutKeys> keys)
    {
        ArgumentNullException.ThrowIfNull(keys);
        WikiWindow? open = ToolWindows.FindOpen<WikiWindow>(main, w => true);
        if (open != null)
        {
            open.Activate();
            return open;
        }

        WikiWindow window = new WikiWindow(keys);
        _ = ToolWindows.ShowBeside(window, main);
        return window;
    }

    /// <summary>Follows a link of the page shown: another page, or a web page.</summary>
    /// <param name="target">What the link says. Example: "../4-time/dates.md".</param>
    public void Follow(string target)
    {
        ArgumentNullException.ThrowIfNull(target);
        if (target.StartsWith("https://", StringComparison.Ordinal))
        {
            _ = Launcher.LaunchUriAsync(new Uri(target));
            return;
        }

        WikiPage? page = library.Find(WikiLibrary.PathOf(PageShown.Path, target));
        if (page != null)
        {
            GoTo(page);
        }
    }

    /// <summary>Goes back to the page shown before.</summary>
    public void GoBack()
    {
        if (before.Count > 0)
        {
            (WikiPage page, double scroll) = before.Pop();
            Show(page, scroll);
        }
    }

    /// <summary>The "back" button of a mouse: the page before.</summary>
    /// <param name="e">The mouse.</param>
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        if (e.GetCurrentPoint(this).Properties.PointerUpdateKind == PointerUpdateKind.XButton1Pressed)
        {
            GoBack();
            e.Handled = true;
        }

        base.OnPointerPressed(e);
    }

    /// <summary>Alt+Left, or a keyboard's "back" key: the page before. Escape empties the search.</summary>
    /// <param name="e">The key.</param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        if (e.Key == Key.BrowserBack || (e.Key == Key.Left && e.KeyModifiers == KeyModifiers.Alt))
        {
            GoBack();
            e.Handled = true;
        }
        else if (e.Key == Key.Escape && !string.IsNullOrEmpty(searchBox.Text))
        {
            searchBox.Text = "";
            e.Handled = true;
        }

        base.OnKeyDown(e);
    }

    private Control MakeContent()
    {
        Button homeButton = new Button { Content = "All pages" };
        homeButton.Click += (sender, e) => GoTo(library.Home);
        backButton.Classes.Add("icon");
        backButton.Click += (sender, e) => GoBack();
        ToolTip.SetTip(backButton, "Back to the page before");
        AutomationProperties.SetName(backButton, "Back");
        StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        buttons.Children.Add(backButton);
        buttons.Children.Add(homeButton);

        DockPanel left = new DockPanel { Margin = new Thickness(10), Width = 250 };
        DockPanel.SetDock(buttons, Dock.Top);
        DockPanel.SetDock(searchBox, Dock.Top);
        searchBox.Margin = new Thickness(0, 8);
        left.Children.Add(buttons);
        left.Children.Add(searchBox);
        left.Children.Add(list);

        DockPanel content = new DockPanel();
        DockPanel.SetDock(left, Dock.Left);
        content.Children.Add(left);
        content.Children.Add(sheet);
        return content;
    }

    // Every page under the title of its part, or what the search finds.
    private void FillList()
    {
        string typed = (searchBox.Text ?? "").Trim();
        List<ListBoxItem> lines = new List<ListBoxItem>();
        if (typed.Length == 0)
        {
            foreach (WikiPart part in library.Parts)
            {
                lines.Add(TitleLine(part.Name));
                foreach (WikiPage page in part.Pages)
                {
                    lines.Add(PageLine(page, ""));
                }
            }
        }
        else
        {
            foreach (WikiFound found in library.Search(typed))
            {
                lines.Add(PageLine(found.Page, found.Line));
            }

            if (lines.Count == 0)
            {
                lines.Add(TitleLine("No page has these words."));
            }
        }

        filling = true;
        list.ItemsSource = lines;
        MarkShownPage();
        filling = false;
    }

    // The title of a part: it cannot be chosen.
    private static ListBoxItem TitleLine(string words)
    {
        TextBlock title = new TextBlock { Text = words, TextWrapping = TextWrapping.Wrap };
        title.Classes.Add("heading");
        return new ListBoxItem { Content = title, IsHitTestVisible = false, Focusable = false, Padding = new Thickness(4, 0) };
    }

    private static ListBoxItem PageLine(WikiPage page, string foundLine)
    {
        StackPanel words = new StackPanel();
        words.Children.Add(new TextBlock { Text = page.Title, TextWrapping = TextWrapping.Wrap });
        if (foundLine.Length > 0)
        {
            words.Children.Add(new TextBlock { Text = foundLine, FontSize = 12, Opacity = 0.75, TextWrapping = TextWrapping.Wrap, MaxLines = 2, TextTrimming = TextTrimming.CharacterEllipsis });
        }

        return new ListBoxItem { Content = words, Tag = page, Padding = new Thickness(12, 3, 4, 3) };
    }

    private void OpenChosen()
    {
        if (!filling && list.SelectedItem is ListBoxItem { Tag: WikiPage page })
        {
            GoTo(page);
        }
    }

    private void GoTo(WikiPage page)
    {
        if (page != PageShown)
        {
            before.Push((PageShown, sheet.Offset.Y));
            Show(page, 0);
        }
    }

    private void Show(WikiPage page, double scroll)
    {
        shown?.Release();
        shown = new WikiPageView(page, usual => WikiPageView.KeysInUse(usual, keys()));
        shown.LinkClicked += (sender, target) => Follow(target);
        sheet.Content = shown;
        sheet.UpdateLayout();  // the new page has its height only now; without it the place cannot be set
        sheet.Offset = new Vector(0, scroll);
        backButton.IsEnabled = before.Count > 0;
        filling = true;
        MarkShownPage();
        filling = false;
    }

    // Marks the page shown in the list, when it is there.
    private void MarkShownPage()
    {
        list.SelectedItem = null;
        foreach (object? line in list.Items)
        {
            if (shown != null && line is ListBoxItem item && item.Tag == shown.Page)
            {
                list.SelectedItem = item;
            }
        }
    }
}
