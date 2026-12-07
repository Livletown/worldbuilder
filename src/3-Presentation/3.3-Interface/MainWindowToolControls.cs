// MainWindowToolControls.cs (subset 3.3 Interface)
//
// WHAT: another part of the MainWindow class ("partial class"): the tool
// controls bar and the Tools menu (step 13, Inkscape-style window).
//   - The bar under the menu shows the name of the tool in use and only
//     ITS settings (the line style for the pens, the selection options for
//     Select / move, the value for Paint...), like Inkscape's "tool
//     controls bar". Tools without settings show a short reminder instead.
//   - The Tools menu lists every tool with its key; picking one there is
//     the same as clicking its toolbox button.
//
// WHY: before step 13 every setting of every tool was on screen at once,
// in three crowded rows. Showing one tool's settings at a time is how
// Inkscape stays tidy with many tools.

using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The tool controls bar and the Tools menu (see the file header).</summary>
public sealed partial class MainWindow
{
    // Shows the settings of one tool in the tool controls bar, and hides the others.
    private void ShowToolControls(ToolChoice tool)
    {
        ToolNameText.Text = ToolHelp.NameOf(tool);
        bool pen = tool == ToolChoice.Draw || tool == ToolChoice.DrawStraight;
        bool selecting = tool == ToolChoice.Select || tool == ToolChoice.Transform;
        DrawControls.IsVisible = pen || tool == ToolChoice.River;
        RoughnessControls.IsVisible = UsesRoughness(tool);
        SelectControls.IsVisible = selecting;
        LassoCheckBox.IsVisible = tool == ToolChoice.Select;
        RegenerateCheckBox.IsVisible = tool == ToolChoice.Transform;
        ShapeControls.IsVisible = tool == ToolChoice.Shape;
        EraserControls.IsVisible = tool == ToolChoice.Erase;
        PaintControls.IsVisible = tool == ToolChoice.Paint;
        RiverControls.IsVisible = tool == ToolChoice.River;
        SplitRow.IsVisible = tool == ToolChoice.Split;
        IslandControls.IsVisible = tool == ToolChoice.Island;

        // Tools with nothing to set: a short reminder in the bar.
        bool hasControls = pen || selecting || UsesRoughness(tool) || tool == ToolChoice.Shape || tool == ToolChoice.Paint
            || tool == ToolChoice.Erase;
        ToolHintText.IsVisible = !hasControls;
        ToolHintText.Text = hasControls ? string.Empty : ToolHelp.Describe(tool);

        // The roughness slider is greyed out for "Exact" lines, except for the tools with their own styles.
        ApplyStyleChoice();
    }

    // True for the tools whose lines use the roughness slider.
    private static bool UsesRoughness(ToolChoice tool)
    {
        return tool == ToolChoice.Draw || tool == ToolChoice.DrawStraight || tool == ToolChoice.River
            || tool == ToolChoice.Split || tool == ToolChoice.Island;
    }

    // The Mirror buttons of Select / move and Scale and rotate (0.42.0).
    private void OnMirrorLeftRightClick(object? sender, RoutedEventArgs e)
    {
        session?.MirrorSelected(true);
    }

    private void OnMirrorUpDownClick(object? sender, RoutedEventArgs e)
    {
        session?.MirrorSelected(false);
    }

    // Fills the Tools menu: one entry per tool, with its key.
    private void FillToolsMenu()
    {
        List<MenuItem> items = new List<MenuItem>();
        foreach ((ToolChoice Tool, string Name, string Key, string Help) entry in ToolHelp.Tools)
        {
            ToolChoice tool = entry.Tool;
            MenuItem item = new MenuItem { Header = entry.Name, InputGesture = Avalonia.Input.KeyGesture.Parse(entry.Key) };
            item.Click += (sender, e) => PickTool(tool);
            items.Add(item);
        }

        ToolsMenu.ItemsSource = items;
    }

    /// <summary>Picks a tool, exactly as clicking its toolbox button does.</summary>
    /// <param name="tool">The tool.</param>
    public void PickTool(ToolChoice tool)
    {
        ToggleButton button = ButtonOf(tool);
        button.IsChecked = true;
        OnToolClick(button, new RoutedEventArgs());
    }

    private ToggleButton ButtonOf(ToolChoice tool)
    {
        return tool switch
        {
            ToolChoice.Select => SelectToolButton,
            ToolChoice.Shape => ShapeToolButton,
            ToolChoice.Transform => TransformToolButton,
            ToolChoice.Draw => DrawToolButton,
            ToolChoice.DrawStraight => StraightToolButton,
            ToolChoice.Erase => EraseToolButton,
            ToolChoice.Split => SplitToolButton,
            ToolChoice.Paint => PaintToolButton,
            ToolChoice.River => RiverToolButton,
            ToolChoice.City => CityToolButton,
            ToolChoice.Island => IslandToolButton,
            ToolChoice.Background => BackgroundToolButton,
            _ => PanToolButton,
        };
    }
}
