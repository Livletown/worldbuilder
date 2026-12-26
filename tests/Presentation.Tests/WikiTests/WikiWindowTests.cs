// WikiWindowTests.cs (tests of WikiWindow and WikiPageView, subset 3.3)
//
// WHAT: opens the wiki in the real window: every page is drawn with its
// pictures, links and "back" work, the search fills the list, and the
// menus of the app are all in the page of commands.

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Tests.InterfaceTests;
using Worldbuilder.Presentation.Wiki;
using Xunit;

namespace Worldbuilder.Presentation.Tests.WikiTests;

/// <summary>Tests of the wiki in the app (see the file header).</summary>
public sealed class WikiWindowTests
{
    /// <summary>Help > Wiki opens it on the home page; every page of the list can be drawn, with all its pictures.</summary>
    [AvaloniaFact]
    public void Every_page_opens()
    {
        MainWindow main = OpenMain();
        Assert.True(main.RunCommand("Wiki"));
        WikiWindow window = main.OwnedWindows.OfType<WikiWindow>().Single();
        Assert.Equal(WikiLibrary.HomePath, window.PageShown.Path);
        ListBox list = window.GetLogicalDescendants().OfType<ListBox>().Single();
        List<ListBoxItem> lines = list.Items.OfType<ListBoxItem>().Where(line => line.Tag is WikiPage).ToList();
        Assert.True(lines.Count > 35, "Only " + lines.Count + " pages are listed.");
        foreach (ListBoxItem line in lines)
        {
            list.SelectedItem = line;
            Dispatcher.UIThread.RunJobs();
            Assert.Same(line.Tag, window.PageShown);
            WikiPageView page = window.GetLogicalDescendants().OfType<WikiPageView>().Single();
            Assert.Equal(window.PageShown.Blocks.Count, page.Children.Count);
        }

        main.Close();
    }

    /// <summary>A click on a link opens its page; "back" returns; another map leaves the wiki open.</summary>
    [AvaloniaFact]
    public void Links_and_back_work()
    {
        MainWindow main = OpenMain();
        WikiWindow window = WikiWindow.Open(main, () => main.ShortcutKeysNow);
        Dispatcher.UIThread.RunJobs();

        // The first link of the home page: "- New here: [Your first map](...)".
        TextBlock text = window.GetLogicalDescendants().OfType<TextBlock>().First(block => block.Inlines?.Text?.StartsWith("New here", StringComparison.Ordinal) == true);
        Point link = text.TranslatePoint(new Point(text.TextLayout.HitTestTextPosition(12).X + 2, 8), window)!.Value;
        window.MouseDown(link, MouseButton.Left);
        window.MouseUp(link, MouseButton.Left);
        Assert.Equal("1-start/first-map.md", window.PageShown.Path);
        window.Follow("../2-provinces/line-styles.md");
        Assert.Equal("Line styles", window.PageShown.Title);
        window.Follow("nowhere.md");
        Assert.Equal("Line styles", window.PageShown.Title);
        window.GoBack();
        window.GoBack();
        window.GoBack();
        Assert.Equal(WikiLibrary.HomePath, window.PageShown.Path);

        main.StartEmptyMap();
        Dispatcher.UIThread.RunJobs();
        Assert.Same(window, WikiWindow.Open(main, () => main.ShortcutKeysNow));
        main.Close();
    }

    /// <summary>The search lists the pages found; emptying it lists them all again.</summary>
    [AvaloniaFact]
    public void Search_fills_the_list()
    {
        MainWindow main = OpenMain();
        WikiWindow window = WikiWindow.Open(main, () => main.ShortcutKeysNow);
        TextBox search = window.GetLogicalDescendants().OfType<TextBox>().Single();
        ListBox list = window.GetLogicalDescendants().OfType<ListBox>().Single();
        int all = list.Items.Count;
        search.Text = "parliament";
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("Offices and parliament", ((WikiPage)((ListBoxItem)list.Items[0]!).Tag!).Title);
        Assert.InRange(list.Items.Count, 1, 12);
        search.Text = "zzz";
        Dispatcher.UIThread.RunJobs();
        Assert.Null(((ListBoxItem)list.Items.Single()!).Tag);
        search.Text = "";
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(all, list.Items.Count);
        main.Close();
    }

    /// <summary>The pages show the user's own keys.</summary>
    [Fact]
    public void Own_keys_are_shown()
    {
        ShortcutKeys keys = new ShortcutKeys(new Dictionary<string, string> { ["Save"] = "Ctrl+Shift+D", ["Merge"] = "" });
        Assert.Equal("Ctrl+Shift+D", WikiPageView.KeysInUse("Ctrl+S", keys));
        Assert.Equal("(no key)", WikiPageView.KeysInUse("Ctrl+M", keys));
        Assert.Equal("Page Up", WikiPageView.KeysInUse("Page Up", keys));
    }

    /// <summary>The page of commands has every menu entry under its menu, in the same order, with its usual keys.</summary>
    [AvaloniaFact]
    public void Every_menu_entry_has_its_line()
    {
        MainWindow main = OpenMain();
        IReadOnlyList<string> lines = WikiFiles.ReadAll().Find("8-app/commands.md")!.Lines;
        int at = 0;
        foreach (FoundCommand command in FindCommandWindow.CommandsOf(main.FindControl<Menu>("MainMenu")!))
        {
            string menu = command.Place.Split(" > ")[0];
            if (command.Place == "File > Open recent")
            {
                continue;  // the maps opened on this computer
            }

            string keys = command.Item.InputGesture == null ? "" : KeyText.Describe(KeyText.Write(command.Item.InputGesture));
            int from = FirstWith(lines, 0, line => line == menu);
            int found = FirstWith(lines, from + 1, line => line.Contains(command.Name, StringComparison.Ordinal) && line.Contains(keys, StringComparison.Ordinal));
            Assert.True(from >= 0 && found > 0, "docs/wiki/8-app/commands.md has no line for " + command.Place + " > " + command.Name + " " + keys);
            Assert.True(found >= at || menu == "Edit" || menu == "View", command.Name + " is not at its place");
            at = found;
        }

        main.Close();
    }

    private static int FirstWith(IReadOnlyList<string> lines, int from, Func<string, bool> fits)
    {
        for (int i = from; i < lines.Count; i++)
        {
            if (fits(lines[i]))
            {
                return i;
            }
        }

        return -1;
    }

    private static MainWindow OpenMain()
    {
        MainWindow main = new MainWindow { Width = 1200, Height = 800 };
        main.Show();
        GroupPanelTests.WaitForDemoMap(main);
        main.StartEmptyMap();  // the menus of a map add their own entries (attributes of its states)
        return main;
    }
}
