// InkscapeLayoutTests.cs
//
// WHAT: tests of the Inkscape-style window of step 13: the tool controls
// bar shows only the settings of the tool in use; the Tools menu lists
// every tool and picking one there works like its toolbox button; the
// Edit menu's Undo names the last change; a picture of the window with
// the Draw tool is saved for people (artifacts/visual-tests/window-step-13.png).

using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Worldbuilder.Presentation.EditingTools;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Tests.RenderingTests;
using Xunit;

using Window = Worldbuilder.Presentation.Tests.EditingToolsTests.RiverAndCityToolTests;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class InkscapeLayoutTests
{
    // The tool controls groups of the bar, by name.
    private static readonly string[] Groups =
    {
        "DrawControls", "RoughnessControls", "SelectControls", "ShapeControls", "PaintControls", "RiverControls", "SplitRow", "IslandControls", "EraserControls",
    };

    [AvaloniaTheory]
    [InlineData(ToolChoice.Draw, "DrawControls RoughnessControls")]
    [InlineData(ToolChoice.DrawStraight, "DrawControls RoughnessControls")]
    [InlineData(ToolChoice.Select, "SelectControls")]
    [InlineData(ToolChoice.Transform, "SelectControls")]
    [InlineData(ToolChoice.Shape, "ShapeControls")]
    [InlineData(ToolChoice.Paint, "PaintControls")]
    [InlineData(ToolChoice.River, "DrawControls RoughnessControls RiverControls")]
    [InlineData(ToolChoice.Split, "RoughnessControls SplitRow")]
    [InlineData(ToolChoice.Island, "RoughnessControls IslandControls")]
    [InlineData(ToolChoice.Erase, "EraserControls")]
    [InlineData(ToolChoice.Background, null)]
    [InlineData(ToolChoice.Pan, null)]
    public void The_bar_shows_only_the_settings_of_the_tool_in_use(ToolChoice tool, string? shown)
    {
        MainWindow window = Window.OpenWithIsland();
        try
        {
            window.PickTool(tool);
            Assert.Equal(tool, window.Session!.CurrentTool);
            foreach (string group in Groups)
            {
                bool wanted = shown != null && System.Array.IndexOf(shown.Split(' '), group) >= 0;
                Assert.True(wanted == window.FindControl<Control>(group)!.IsVisible, group);
            }

            TextBlock hint = window.FindControl<TextBlock>("ToolHintText")!;
            Assert.Equal(shown == null, hint.IsVisible);
            Assert.Equal(ToolHelp.NameOf(tool), window.FindControl<TextBlock>("ToolNameText")!.Text);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void The_eraser_mode_buttons_set_the_eraser_mode()
    {
        MainWindow window = Window.OpenWithIsland();
        try
        {
            window.PickTool(ToolChoice.Erase);
            RadioButton rectangle = window.FindControl<RadioButton>("EraserRectangleRadio")!;
            rectangle.IsChecked = true;
            rectangle.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            Assert.Equal(EraserMode.Rectangle, window.Session!.Eraser.Mode);
            Assert.Equal(EraserMode.Lines, window.Session.RightButtonEraser.Mode);

            RadioButton lines = window.FindControl<RadioButton>("EraserLinesRadio")!;
            lines.IsChecked = true;
            lines.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            Assert.Equal(EraserMode.Lines, window.Session.Eraser.Mode);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void The_Tools_menu_lists_every_tool_and_picks_it()
    {
        MainWindow window = Window.OpenWithIsland();
        try
        {
            MenuItem toolsMenu = window.FindControl<MenuItem>("ToolsMenu")!;
            List<MenuItem> items = new List<MenuItem>();
            foreach (object? item in toolsMenu.ItemsSource!)
            {
                items.Add((MenuItem)item!);
            }

            Assert.Equal(ToolHelp.Tools.Count, items.Count);
            int island = items.FindIndex(item => (string?)item.Header == "Island");
            Assert.True(island >= 0);
            items[island].RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Assert.Equal(ToolChoice.Island, window.Session!.CurrentTool);
            Assert.True(window.FindControl<RadioButton>("IslandToolButton")!.IsChecked);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Split_and_Island_can_change_the_roughness_even_when_the_pen_draws_exact_lines()
    {
        MainWindow window = Window.OpenWithIsland();
        try
        {
            window.FindControl<ComboBox>("StyleBox")!.SelectedIndex = 0; // "Exact (as drawn)"
            Slider roughness = window.FindControl<Slider>("RoughnessSlider")!;
            window.PickTool(ToolChoice.Draw);
            Assert.False(roughness.IsEnabled);
            window.PickTool(ToolChoice.Island);
            Assert.True(roughness.IsEnabled);
            window.PickTool(ToolChoice.Split);
            Assert.True(roughness.IsEnabled);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Every_tool_has_a_different_key()
    {
        HashSet<string> keys = new HashSet<string>();
        foreach ((ToolChoice Tool, string Name, string Key, string Help) entry in ToolHelp.Tools)
        {
            Assert.True(keys.Add(entry.Key), "two tools share the key " + entry.Key);
            Assert.NotEmpty(entry.Help);
        }
    }

    [AvaloniaFact]
    public void Undo_in_the_Edit_menu_names_the_last_change_and_a_picture_is_saved()
    {
        MainWindow window = Window.OpenWithIsland();
        try
        {
            MenuItem undo = window.FindControl<MenuItem>("UndoButton")!;
            Assert.True(undo.IsEnabled);
            Assert.StartsWith("_Undo draw", (string)undo.Header!);
            window.PickTool(ToolChoice.Draw);
            Dispatcher.UIThread.RunJobs();
            MapImages.Save(window.CaptureRenderedFrame()!, "window-step-13.png");

            undo.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Assert.Equal(0, window.Session!.Editor.Map.ProvinceCount);
        }
        finally
        {
            window.Close();
        }
    }
}
