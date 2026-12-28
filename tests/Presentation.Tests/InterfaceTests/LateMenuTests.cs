// LateMenuTests.cs
//
// WHAT: opens, by a real click, the menus that are written when they open
// (LateMenu.cs), and looks at what is on the screen.
// WHY: until 0.96.1 these menus opened empty: a thin stroke under the
// button. The tests of the time read the lines of the menu, which were
// there, and not the picture, where they were missing.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Tests.RenderingTests;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class LateMenuTests
{
    // Clicks each button of a window that has a menu; gives the lines seen, menu by menu.
    private static List<List<string>> LinesSeen(Window window)
    {
        List<List<string>> menus = new List<List<string>>();
        foreach (Button button in window.GetLogicalDescendants().OfType<Button>().Where(one => one.Flyout is MenuFlyout && one.IsEffectivelyVisible).ToList())
        {
            // Twice: a menu that opens well once must open well again.
            for (int time = 0; time < 2; time++)
            {
                ((IInvokeProvider)new ButtonAutomationPeer(button)).Invoke();
                Dispatcher.UIThread.RunJobs();
                MenuFlyoutPresenter menu = Assert.Single(window.GetVisualDescendants().OfType<MenuFlyoutPresenter>());
                List<string> lines = menu.GetVisualDescendants().OfType<MenuItem>()
                    .Where(line => line.Bounds.Width > 40 && line.Bounds.Height > 10).Select(line => line.Header as string ?? "").ToList();
                Assert.NotEmpty(lines);
                Assert.DoesNotContain("", lines);
                if (time == 0)
                {
                    menus.Add(lines);
                }
                else
                {
                    Assert.Equal(menus[^1], lines);
                }

                button.Flyout!.Hide();
                Dispatcher.UIThread.RunJobs();
            }
        }

        return menus;
    }

    [AvaloniaFact]
    public void The_menus_of_a_throne_an_office_and_a_country_show_their_lines()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            MapEditor editor = window.Session!.Editor;
            RegnalNumbersWindowTests.TenHarolds(editor);
            _ = GeneratePeopleWindow.ShowThroneAsync(window, window.Session!, "fn-king", message => { });
            GeneratePeopleWindow generator = GeneratorSteps.Opened(window);
            generator.GetLogicalDescendants().OfType<SectionTabs>().First().Select("Events");
            Dispatcher.UIThread.RunJobs();
            Assert.Contains("Election", Assert.Single(LinesSeen(generator)));
            generator.Close();

            FunctionsWindow offices = FunctionsWindow.Open(window, window.Session!, "st-a", "Arles", null, message => { });
            Dispatcher.UIThread.RunJobs();
            List<List<string>> numbers = LinesSeen(offices);
            Assert.Equal(10, numbers.Count);
            Assert.All(numbers, lines => Assert.Equal(new[] { "Automatic", "No number", "I" }, lines.Take(3)));
            offices.Close();

            window.FindControl<MenuItem>("ElectionsMenuItem")!.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            ElectionsWindow elections = window.OwnedWindows.OfType<ElectionsWindow>().Single();
            Dispatcher.UIThread.RunJobs();
            Assert.Contains("New country", LinesSeen(elections)[0]);
            elections.Close();
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>A menu filled by hand in its Opening event would open empty.</summary>
    [Fact]
    public void Only_LateMenu_fills_a_menu_when_it_opens()
    {
        string path = Path.Combine(MapImages.RepositoryFolder(), "src", "3-Presentation");
        List<string> others = new List<string>();
        foreach (string file in Directory.GetFiles(path, "*.cs", SearchOption.AllDirectories))
        {
            if (Path.GetFileName(file) != "LateMenu.cs" && File.ReadAllText(file).Contains(".Opening +=", StringComparison.Ordinal))
            {
                others.Add(Path.GetFileName(file));
            }
        }

        Assert.Empty(others);
    }
}
