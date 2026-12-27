// FamilyTreeLookTests.cs
//
// WHAT: the family tree window in dark mode and its zoom. With the
// computer in dark mode, the boxes were white with white text (they looked
// empty): every text in a box must now be dark, in the family tree and in
// the house view. The texts that say what is wrong ("problem" style) take
// a red that is readable on each theme. The zoom steps, "Fit", and the
// "−" button are checked too, and a dark-mode picture is saved.

using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Tests.LookTests;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class FamilyTreeLookTests
{
    [Fact]
    public void Zoom_steps_go_one_at_a_time_and_stop_at_the_ends()
    {
        Assert.Equal(0.8, FamilyTreeWindow.NextZoomStep(1, false));
        Assert.Equal(1.25, FamilyTreeWindow.NextZoomStep(1, true));
        Assert.Equal(0.1, FamilyTreeWindow.NextZoomStep(0.1, false));
        Assert.Equal(2, FamilyTreeWindow.NextZoomStep(2, true));
        Assert.Equal(0.65, FamilyTreeWindow.NextZoomStep(0.7, false));   // between two steps
    }

    [Fact]
    public void Fit_picks_the_largest_step_that_fits_and_never_enlarges()
    {
        Assert.Equal(0.5, FamilyTreeWindow.FittingZoomStep(2000, 500, 1000, 600));
        Assert.Equal(1, FamilyTreeWindow.FittingZoomStep(100, 100, 1000, 600));
        Assert.Equal(0.1, FamilyTreeWindow.FittingZoomStep(100000, 100, 1000, 600));  // too large even at the smallest step
    }

    [AvaloniaFact]
    public void Tree_and_house_view_text_is_dark_in_dark_mode_and_zoom_is_kept()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            MapEditor editor = window.Session!.Editor;
            editor.Execute(new AddLineageCommand(new Lineage("ln-a", "Aldric", new MapColour(21, 101, 192))));
            editor.Execute(new AddCharacterCommand(new Character("ch-father", "Robert") { LineageId = "ln-a" }));
            editor.Execute(new AddCharacterCommand(new Character("ch-mother", "Emma")));
            editor.Execute(new AddMarriageCommand(new Marriage("mg-1", "ch-father", "ch-mother")));
            editor.Execute(new AddCharacterCommand(new Character("ch-son", "Hugh") { FatherId = "ch-father", MotherId = "ch-mother", LineageId = "ln-a" }));

            _ = FamilyTreeWindow.ShowAsync(window, window.Session!, "ch-father");
            Dispatcher.UIThread.RunJobs();
            FamilyTreeWindow tree = Assert.IsType<FamilyTreeWindow>(Assert.Single(window.OwnedWindows));
            tree.RequestedThemeVariant = ThemeVariant.Dark;
            Dispatcher.UIThread.RunJobs();
            Assert.True(CheckBoxTexts(tree, new[] { "Robert", "Emma", "Hugh" }) >= 3);
            RenderingTests.MapImages.Save(tree.CaptureRenderedFrame()!, "family-tree-dark-mode.png");

            // "−" zooms out one step; selecting someone keeps the zoom.
            CharactersWindowTests.Press(tree, "ZoomOut");
            Assert.Equal(0.8, tree.Zoom);
            CharactersWindowTests.ClickBox(tree, "ch-son");
            Assert.Equal("ch-son", tree.SelectedId);
            Assert.Equal(0.8, tree.Zoom);

            CharactersWindowTests.Press(tree, "Dynasties");
            Assert.True(tree.ShowingHouses);
            Assert.Equal(0.8, tree.Zoom);
            Assert.True(CheckBoxTexts(tree, new[] { "Aldric" }) >= 1);
            tree.Close();
            Dispatcher.UIThread.RunJobs();
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Problem_text_is_a_red_chosen_for_each_theme()
    {
        Assert.Equal(Color.Parse("#B00020"), ProblemColourIn(ThemeVariant.Light));
        Assert.Equal(Color.Parse("#FF8A80"), ProblemColourIn(ThemeVariant.Dark));
    }

    private static Color ProblemColourIn(ThemeVariant theme)
    {
        TextBlock problem = new TextBlock { Text = "That name is already used.", Classes = { "problem" } };
        Window window = new Window { RequestedThemeVariant = theme, Content = problem };
        window.Show();
        try
        {
            Dispatcher.UIThread.RunJobs();
            ISolidColorBrush? brush = problem.Foreground as ISolidColorBrush;
            Assert.NotNull(brush);
            return brush!.Color;
        }
        finally
        {
            window.Close();
        }
    }

    // Checks that every text inside a box can be read on it, and that the
    // expected names are there; returns how many box texts were checked.
    private static int CheckBoxTexts(Window tree, IEnumerable<string> names)
    {
        List<string> seen = new List<string>();
        int checkedTexts = 0;
        foreach (Avalonia.LogicalTree.ILogical item in Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(tree))
        {
            if (item is Border box && box.Tag is string)
            {
                foreach (Avalonia.LogicalTree.ILogical inside in Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(box))
                {
                    if (inside is TextBlock text)
                    {
                        ISolidColorBrush? brush = text.Foreground as ISolidColorBrush;
                        Assert.NotNull(brush);
                        Assert.True(Contrast.Between(brush, box.Background) >= Contrast.Readable, text.Text + " cannot be read on its box");
                        seen.Add(text.Text ?? "");
                        checkedTexts++;
                    }
                }
            }
        }

        foreach (string name in names)
        {
            Assert.Contains(seen, text => text.Contains(name, System.StringComparison.Ordinal));
        }

        return checkedTexts;
    }
}
