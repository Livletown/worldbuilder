// LookWindowRows.cs (subset 3.3 Interface)
//
// WHAT: another part of the LookWindow class ("partial class"): the small
// building blocks of its rows: a heading, a labelled row, a check box, a
// slider with its value written beside it, and the font list.
//
// WHY APART: they are the same for every setting; keeping them here keeps
// LookWindow.cs about WHICH settings there are, not how a slider is made.

using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Labels;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Building blocks of the look window's rows (see the file header).</summary>
public sealed partial class LookWindow
{
    /// <summary>
    /// The fonts offered first in the font list, when the computer has them:
    /// book and map lettering that suit an old map [inferred: a matter of taste].
    /// </summary>
    public static readonly IReadOnlyList<string> SuggestedFonts = new[]
    {
        "Georgia", "Palatino Linotype", "Palatino", "Book Antiqua", "Garamond", "Baskerville", "Cambria",
        "Constantia", "Times New Roman", "Trajan Pro", "Papyrus",
    };

    private static TextBlock Heading(string text)
    {
        return new TextBlock { Text = text, FontWeight = FontWeight.SemiBold, FontSize = 15, Margin = new Thickness(0, 8, 0, 0) };
    }

    private static Control Row(string label, Control control)
    {
        DockPanel row = new DockPanel();
        TextBlock name = new TextBlock { Text = label, Width = 130, VerticalAlignment = VerticalAlignment.Center };
        DockPanel.SetDock(name, Dock.Left);
        row.Children.Add(name);
        row.Children.Add(control);
        return row;
    }

    private CheckBox Check(string text, bool value, Func<bool, MapLook> changed, string? tip)
    {
        CheckBox box = new CheckBox { Content = text, IsChecked = value, Margin = new Thickness(0, 0, 12, 0) };
        if (tip != null)
        {
            ToolTip.SetTip(box, tip);
        }

        box.IsCheckedChanged += (sender, e) => Change(changed(box.IsChecked == true));
        return box;
    }

    // A slider and its value, written with two decimals at most.
    private Control Slide(double low, double high, double value, Func<double, MapLook> changed, string? tip)
    {
        StackPanel row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        Slider slider = new Slider { Minimum = low, Maximum = high, Value = value, Width = 240 };
        TextBlock shown = new TextBlock { Text = Written(value), VerticalAlignment = VerticalAlignment.Center, MinWidth = 40 };
        if (tip != null)
        {
            ToolTip.SetTip(slider, tip);
        }

        slider.ValueChanged += (sender, e) =>
        {
            shown.Text = Written(slider.Value);
            Change(changed(Math.Round(slider.Value, 2)));
        };
        row.Children.Add(slider);
        row.Children.Add(shown);
        return row;
    }

    private static string Written(double value)
    {
        return Math.Round(value, 2).ToString("0.##", CultureInfo.InvariantCulture);
    }

    // The font list: the suggested fonts the computer has, then every other
    // font it has, alphabetically; the look's font is always in the list.
    private Control FontBox()
    {
        List<string> installed = new List<string>();
        foreach (FontFamily family in FontManager.Current.SystemFonts)
        {
            installed.Add(family.Name);
        }

        installed.Sort(StringComparer.OrdinalIgnoreCase);
        List<string> names = new List<string>();
        foreach (string suggested in SuggestedFonts)
        {
            if (installed.Contains(suggested))
            {
                names.Add(suggested);
            }
        }

        foreach (string name in installed)
        {
            if (!names.Contains(name))
            {
                names.Add(name);
            }
        }

        if (!names.Contains(look.FontFamily))
        {
            names.Insert(0, look.FontFamily);
        }

        ComboBox box = new ComboBox { Width = 260, ItemsSource = names, SelectedItem = look.FontFamily };
        ToolTip.SetTip(box, "A friend without this font sees the usual font of their computer instead");
        box.SelectionChanged += (sender, e) =>
        {
            if (box.SelectedItem is string name)
            {
                Change(look with { FontFamily = name });
            }
        };
        return box;
    }
}
