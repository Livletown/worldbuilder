// LookWindow.cs (subset 3.3 Interface)
//
// WHAT: the "Names and borders..." window of the View menu (0.19.0): every
// setting of the map's look (MapLook, subset 1.8), in two parts:
//   - Names: shown or not, font, bold, italic, capitals, letter spacing,
//     curved / straight / level, size, the smallest size still drawn,
//     colour and opacity, the outline round the letters, and the map modes
//     that show names;
//   - Borders: every province border, faint province borders with strong
//     borders between values, or only borders between values; and the
//     colour and width of the borders between values.
// Every change is shown on the map at once (no "OK" button): the window
// hands each new look to the main window, which gives it to the map.
// "Default look" puts every setting back as it was for a new map.
//
// WHY LIVE: choosing a font or a colour is a matter of taste; seeing the
// map change while trying is the quickest way to decide (the project
// owner asked for names that are "beautiful and customisable").

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Labels;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The window of the map's look (see the file header).</summary>
public sealed partial class LookWindow : Window
{
    private readonly Action<MapLook> apply;
    private readonly Func<IReadOnlyList<MapModeEntry>> modes;
    private readonly StackPanel body = new StackPanel { Spacing = 8 };
    private MapLook look;

    // True while the controls are being built: their "changed" events must not apply anything.
    private bool building;

    /// <summary>Creates the window.</summary>
    /// <param name="start">The map's look now.</param>
    /// <param name="modes">Gives the map modes as they are now, in the order of the Map mode list (for the "show names in" boxes).</param>
    /// <param name="apply">Called with each new look, at every change.</param>
    public LookWindow(MapLook start, Func<IReadOnlyList<MapModeEntry>> modes, Action<MapLook> apply)
    {
        ArgumentNullException.ThrowIfNull(start);
        ArgumentNullException.ThrowIfNull(modes);
        ArgumentNullException.ThrowIfNull(apply);
        look = start;
        this.modes = modes;
        this.apply = apply;
        Title = "Names and borders";
        Width = 560;
        Height = 720;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        Button reset = new Button { Content = "Default look" };
        ToolTip.SetTip(reset, "Puts every setting back as for a new map (names stay shown or hidden as they are; the order of map modes, the state panel's and the substates' settings and those of newer app versions are kept)");
        reset.Click += (sender, e) =>
        {
            // The order of map modes, the state panel's and the substates' settings are not shown in this window, so they are kept.
            Change(MapLook.Default with
            {
                ShowNames = look.ShowNames,
                ModeOrder = look.ModeOrder,
                ShowStatePanel = look.ShowStatePanel,
                StatePanelAttributes = look.StatePanelAttributes,
                Substates = look.Substates,
                Extras = look.Extras,
            });
            Build();
        };
        Button close = new Button { Content = "Close", IsCancel = true, IsDefault = true };
        close.Click += (sender, e) => Close();
        StackPanel buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 6,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 8, 0, 0),
        };
        buttons.Children.Add(reset);
        buttons.Children.Add(close);

        DockPanel content = new DockPanel { Margin = new Thickness(12) };
        DockPanel.SetDock(buttons, Dock.Bottom);
        content.Children.Add(buttons);
        content.Children.Add(new ScrollViewer { Content = body });
        Content = content;
        Build();
    }

    /// <summary>The look as the window last set it (for tests).</summary>
    public MapLook Look
    {
        get { return look; }
    }

    /// <summary>Changes the look from outside (for example the View menu's own items, or another map opened) and shows it in the window, with the map modes as they are now.</summary>
    /// <param name="changed">The new look.</param>
    public void ShowLook(MapLook changed)
    {
        ArgumentNullException.ThrowIfNull(changed);
        look = changed;
        Build();
    }

    // Applies a new look: kept here, and handed to the map.
    private void Change(MapLook changed)
    {
        if (building)
        {
            return;
        }

        look = changed.Checked();
        apply(look);
    }

    // (Re)builds every control from the current look.
    private void Build()
    {
        building = true;
        body.Children.Clear();
        body.Children.Add(Heading("Names of regions"));
        body.Children.Add(Check("Show names on the map", look.ShowNames, value => look with { ShowNames = value },
            "Each area of touching provinces with the same value gets its name (also View > Show names, key K)"));
        body.Children.Add(Row("Font", FontBox()));
        WrapPanel styles = new WrapPanel { Orientation = Orientation.Horizontal };
        styles.Children.Add(Check("Bold", look.Bold, value => look with { Bold = value }, null));
        styles.Children.Add(Check("Italic", look.Italic, value => look with { Italic = value }, null));
        styles.Children.Add(Check("Capital letters", look.Capitals, value => look with { Capitals = value }, null));
        body.Children.Add(Row("", styles));
        body.Children.Add(Row("Shape", ShapeBox()));
        body.Children.Add(Row("Size", Slide(0.3, 2, look.SizeFactor, value => look with { SizeFactor = value },
            "1 = as large as the region allows")));
        body.Children.Add(Row("Letter spacing", Slide(0, 1, look.LetterSpacing, value => look with { LetterSpacing = value }, null)));
        body.Children.Add(Row("Hide below (pixels)", Slide(4, 40, look.SmallestPixels, value => look with { SmallestPixels = value },
            "Names smaller than this many pixels on screen are hidden; zoom in to see them")));
        body.Children.Add(Row("Letter colour", Colour(look.TextColour, value => look with { TextColour = value })));
        body.Children.Add(Row("Opacity", Slide(0.1, 1, look.TextOpacity, value => look with { TextOpacity = value }, null)));
        body.Children.Add(Row("Outline colour", Colour(look.OutlineColour, value => look with { OutlineColour = value })));
        body.Children.Add(Row("Outline width", Slide(0, 0.3, look.OutlineWidth, value => look with { OutlineWidth = value },
            "0 = no outline; an outline keeps names readable on dark and light colours")));
        body.Children.Add(new TextBlock { Text = "Show names in these map modes:", Margin = new Thickness(0, 6, 0, 0) });
        body.Children.Add(ModeChecks());

        body.Children.Add(Heading("Borders"));
        body.Children.Add(BorderChoices());
        body.Children.Add(Check("Thicker borders for larger groups", look.LargerGroupBorders, value => look with { LargerGroupBorders = value },
            "In a group level's map mode (for example counties), the borders of the larger groups around it (duchies, kingdoms) "
            + "are drawn thicker: twice as wide one level up, three times two levels up"));
        body.Children.Add(Row("Colour", Colour(look.ValueBorderColour, value => look with { ValueBorderColour = value })));
        body.Children.Add(Row("Width (pixels)", Slide(0.5, 8, look.ValueBorderPixels, value => look with { ValueBorderPixels = value },
            "The width of borders between different values")));
        building = false;
    }

    // One check box per map mode: checked = names shown in that mode.
    private Control ModeChecks()
    {
        StackPanel list = new StackPanel { Spacing = 2, Margin = new Thickness(12, 0, 0, 0) };
        foreach (MapModeEntry mode in modes())
        {
            string key = MapLook.ModeKey(mode.AttributeId, mode.LevelId);
            bool shown = (look with { ShowNames = true }).ShowsNamesIn(key);
            list.Children.Add(Check(mode.Name, shown, value => look with { HiddenModes = WithMode(look.HiddenModes, key, !value) }, null));
        }

        return list;
    }

    // The hidden modes with one mode added (hide) or taken out (show).
    private static List<string> WithMode(IReadOnlyList<string> hidden, string key, bool hide)
    {
        List<string> changed = new List<string>(hidden);
        changed.Remove(key);
        if (hide)
        {
            changed.Add(key);
        }

        return changed;
    }

    private Control BorderChoices()
    {
        StackPanel list = new StackPanel { Spacing = 2 };
        (BorderDisplay Display, string Text)[] choices =
        {
            (BorderDisplay.AllProvinces, "Every province border"),
            (BorderDisplay.FaintProvinces, "Faint province borders, strong borders between values"),
            (BorderDisplay.ValuesOnly, "Only borders between values (and coasts)"),
        };
        foreach ((BorderDisplay display, string text) in choices)
        {
            RadioButton button = new RadioButton { Content = text, GroupName = "borders", IsChecked = look.Borders == display };
            button.IsCheckedChanged += (sender, e) =>
            {
                if (button.IsChecked == true)
                {
                    Change(look with { Borders = display });
                }
            };
            list.Children.Add(button);
        }

        return list;
    }

    private Control ShapeBox()
    {
        ComboBox box = new ComboBox { Width = 260 };
        box.ItemsSource = new[] { "Curved (follows the region)", "Straight (along the region)", "Level" };
        box.SelectedIndex = (int)look.Shape;
        box.SelectionChanged += (sender, e) =>
        {
            if (box.SelectedIndex >= 0)
            {
                Change(look with { Shape = (LabelShape)box.SelectedIndex });
            }
        };
        return box;
    }

    private Control Colour(MapColour start, Func<MapColour, MapLook> changed)
    {
        return AttributeDialog.MakeColourEditor(start.ToHex(), text =>
        {
            if (MapColour.TryParse(text.Trim(), out MapColour colour))
            {
                Change(changed(colour));
            }
        });
    }
}
