// MainWindowToolControls.cs (subset 3.3 Interface)
//
// WHAT: another part of the MainWindow class ("partial class"): the tool
// controls bar and the Tools menu (step 13, Inkscape-style window).
//   - The bar under the menu shows the name of the tool in use and only
//     ITS settings (the line style for the pens, the selection options for
//     Select, the value for Paint...), like Inkscape's "tool
//     controls bar". The "i" beside the name
//     explains how the tool works.
//   - The toolbox and the Tools menu are filled from the table of tools
//     (ToolHelp.cs); picking a tool in the menu is the same as clicking
//     its toolbox button.
//
// WHY: before step 13 every setting of every tool was on screen at once,
// in three crowded rows. Showing one tool's settings at a time is how
// Inkscape stays tidy with many tools.

using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Worldbuilder.Presentation.Look;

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
        ImageControls.IsVisible = tool == ToolChoice.Background;
        ShowCartographyPanel(tool == ToolChoice.Cartography);  // MainWindowCartography.cs

        ToolInfo.Info = ToolHelp.Describe(tool);

        // The roughness slider is greyed out for lines kept as drawn, except for the tools with their own styles.
        ApplyStyleChoice();
    }

    // True for the tools whose lines use the roughness slider.
    private static bool UsesRoughness(ToolChoice tool)
    {
        return tool == ToolChoice.Draw || tool == ToolChoice.DrawStraight || tool == ToolChoice.River
            || tool == ToolChoice.Split || tool == ToolChoice.Island;
    }

    // The Mirror buttons of Select and Transform (0.43.0).
    private void OnMirrorLeftRightClick(object? sender, RoutedEventArgs e)
    {
        session?.MirrorSelected(true);
    }

    private void OnMirrorUpDownClick(object? sender, RoutedEventArgs e)
    {
        session?.MirrorSelected(false);
    }

    // Fills the Tools menu: one entry per tool (its key is added by ShowShortcutKeys, MainWindowCommands.cs).
    private void FillToolsMenu()
    {
        List<MenuItem> items = new List<MenuItem>();
        foreach (ToolWords words in ToolHelp.Tools)
        {
            ToolChoice tool = words.Tool;
            MenuItem item = new MenuItem { Header = words.Name, Icon = new UiIcon(words.Icon) };
            item.Click += (sender, e) => PickTool(tool);
            items.Add(item);
            menuItemsOfCommands[Shortcuts.IdOf(tool)] = item;
        }

        ToolsMenu.ItemsSource = items;
    }

    // Fills the toolbox: the icon and the name of each tool.
    private void FillToolbox()
    {
        foreach (ToolWords words in ToolHelp.Tools)
        {
            StackPanel content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
            content.Children.Add(new UiIcon(words.Icon));
            TextBlock name = new TextBlock { Text = words.Name, VerticalAlignment = VerticalAlignment.Center };
            content.Children.Add(name);
            toolNames.Add(name);
            ButtonOf(words.Tool).Content = content;
        }
    }

    // The names beside the icons, shown or not by the settings (MainWindowSettings.cs).
    private readonly List<TextBlock> toolNames = new List<TextBlock>();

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
            ToolChoice.Cartography => CartographyToolButton,
            ToolChoice.Background => BackgroundToolButton,
            _ => PanToolButton,
        };
    }
}
