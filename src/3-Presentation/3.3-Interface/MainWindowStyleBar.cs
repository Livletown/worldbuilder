// MainWindowStyleBar.cs
//
// WHAT: the "line style" row of the main window: a list of terrain styles
// ("Exact (as drawn)" first) and a roughness slider. The pen tool uses
// the choice for every new line, and (step 7b) the River tool for every
// new river (pick "River" for meanders).
//
// WHY: step 5 (terrain style lab): Alban draws a rough line, picks "Fjord
// coast" or "Mountain border", and gets a natural-looking border. Kept in
// its own file (a third part of the MainWindow class) so each file stays
// short.

using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using FantasyMap.Model.TerrainStyles;

namespace FantasyMap.Presentation.Interface;

/// <summary>The line style row of the main window (see the file header).</summary>
public sealed partial class MainWindow
{
    // The styles in the list, in the same order, after "Exact".
    private readonly List<TerrainStyle> listedStyles = StyleRegistry.Newest();

    // Fills the list once, when the window opens.
    private void FillStyleBox()
    {
        List<string> names = new List<string> { "Exact (as drawn)" };
        foreach (TerrainStyle style in listedStyles)
        {
            names.Add(style.DisplayName);
        }

        StyleBox.ItemsSource = names;
        StyleBox.SelectedIndex = 0;
        StyleBox.SelectionChanged += (sender, e) => ApplyStyleChoice();
        RoughnessSlider.PropertyChanged += OnRoughnessChanged;
        ApplyStyleChoice();
    }

    private void OnRoughnessChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == RangeBase.ValueProperty)
        {
            ApplyStyleChoice();
        }
    }

    /// <summary>The style picked in the list, or null for "Exact (as drawn)".</summary>
    /// <returns>The style.</returns>
    public TerrainStyle? ChosenStyle()
    {
        int index = StyleBox.SelectedIndex;
        return index >= 1 && index <= listedStyles.Count ? listedStyles[index - 1] : null;
    }

    // Gives the current choice to the pen and explains it in a short hint.
    private void ApplyStyleChoice()
    {
        TerrainStyle? style = ChosenStyle();
        if (session != null)
        {
            session.Pen.Style = style;
            session.Pen.Roughness = RoughnessSlider.Value;
            session.Rivers.Style = style;
            session.Rivers.Roughness = RoughnessSlider.Value;
        }

        RoughnessSlider.IsEnabled = style != null;
        if (style == null)
        {
            StyleHint.Text = "Lines are kept exactly as drawn.";
        }
        else if (style.Name == "fjord-coast")
        {
            StyleHint.Text = "Fjords cut into the land on the RIGHT of your stroke's direction.";
        }
        else
        {
            StyleHint.Text = "Draw roughly; the border is generated when you release the button.";
        }
    }
}
