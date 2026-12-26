// MainWindowIslands.cs (subset 3.3 Interface)
//
// WHAT: another part of the MainWindow class ("partial class"): the
// Island tool's settings in the tool controls bar (step 13): how many
// islands, how many provinces in all, how irregular and stretched they
// are, the coast's style and the style of borders inland, and the Re-roll
// and Apply buttons. A hint says what the preview will add.
//
// The size and the direction are not here: they come from the mouse drag
// on the map (IslandTool.cs in 3.2). The roughness is the bar's Roughness
// slider, shared with the pens, River and Split.
//
// WHY A SHORT WAIT AFTER A SLIDER MOVES: like the Split row, the preview is
// planned again once the slider has been still for a moment, not dozens of
// times while it is dragged.

using System;
using System.Collections.Generic;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Worldbuilder.Model.Islands;
using Worldbuilder.Model.TerrainStyles;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The Island tool's settings (see the file header).</summary>
public sealed partial class MainWindow
{
    private readonly DispatcherTimer islandWait = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
    private bool fillingIslands;

    // The chosen styles, kept by name because the style list is rebuilt
    // when the map's custom styles change ("" means no style).
    private string islandCoastName = "noisy-fractured";
    private string islandInlandName = "smooth-fractured";

    // Listens to the island controls (once, when the window opens).
    private void FillIslandControls()
    {
        islandWait.Tick += (sender, e) =>
        {
            islandWait.Stop();
            ApplyIslandSettings();
        };
        IslandCountBox.ValueChanged += (sender, e) => ApplyIslandSettings();
        IslandProvincesBox.ValueChanged += (sender, e) => ApplyIslandSettings();
        IslandCoastBox.SelectionChanged += (sender, e) =>
        {
            if (!fillingIslands)
            {
                islandCoastName = ChosenIslandStyle(IslandCoastBox.SelectedIndex)?.Name ?? string.Empty;
                ApplyIslandSettings();
            }
        };
        IslandInlandBox.SelectionChanged += (sender, e) =>
        {
            if (!fillingIslands)
            {
                islandInlandName = ChosenIslandStyle(IslandInlandBox.SelectedIndex)?.Name ?? string.Empty;
                ApplyIslandSettings();
            }
        };
        foreach (RangeBase slider in new RangeBase[] { IslandIrregularSlider, IslandStretchSlider })
        {
            slider.PropertyChanged += (sender, e) =>
            {
                if (e.Property == RangeBase.ValueProperty)
                {
                    OnIslandSliderMoved();
                }
            };
        }

        RefreshIslandStyles();
    }

    // A slider moved: plan again once it has been still for a moment.
    private void OnIslandSliderMoved()
    {
        islandWait.Stop();
        islandWait.Start();
    }

    // Connects the controls to a new session's Island tool (for every map opened).
    private void ConnectIslands()
    {
        if (session == null)
        {
            return;
        }

        session.Islands.Changed += (sender, e) => RefreshIslandHint();
        ApplyIslandSettings();
    }

    // Fills both style lists from the line style list (built-in and custom styles).
    private void RefreshIslandStyles()
    {
        if (IslandCoastBox == null)
        {
            return;
        }

        fillingIslands = true;
        List<string> names = new List<string> { "Smooth outline" };
        int coast = 0;
        int inland = 0;
        for (int i = 0; i < listedStyles.Count; i++)
        {
            names.Add(listedStyles[i].DisplayName);
            coast = listedStyles[i].Name == islandCoastName ? i + 1 : coast;
            inland = listedStyles[i].Name == islandInlandName ? i + 1 : inland;
        }

        IslandCoastBox.ItemsSource = names;
        IslandCoastBox.SelectedIndex = coast;
        IslandInlandBox.ItemsSource = new List<string>(names);
        IslandInlandBox.SelectedIndex = inland;
        fillingIslands = false;
        ApplyIslandSettings();
    }

    private TerrainStyle? ChosenIslandStyle(int index)
    {
        return index >= 1 && index <= listedStyles.Count ? listedStyles[index - 1] : null;
    }

    // Gives the bar's settings to the tool and plans the preview again.
    private void ApplyIslandSettings()
    {
        if (session == null || fillingIslands)
        {
            return;
        }

        session.Islands.Settings = ReadIslandSettings();
        session.Islands.Replan();
    }

    // The settings as the bar shows them (size, direction and draw are the tool's).
    private IslandSettings ReadIslandSettings()
    {
        return new IslandSettings
        {
            IslandCount = (int)Math.Clamp(IslandCountBox.Value ?? 1, 1, IslandSettings.MaximumIslands),
            Provinces = (int)Math.Clamp(IslandProvincesBox.Value ?? 1, 1, IslandSettings.MaximumProvinces),
            Irregularity = IslandIrregularSlider.Value,
            Elongation = IslandStretchSlider.Value,
            CoastStyle = ChosenIslandStyle(IslandCoastBox.SelectedIndex),
            InlandStyle = ChosenIslandStyle(IslandInlandBox.SelectedIndex),
            Roughness = RoughnessSlider.Value,
        };
    }

    private void OnIslandRerollClick(object? sender, RoutedEventArgs e)
    {
        if (session != null)
        {
            islandWait.Stop();
            session.Islands.Settings = ReadIslandSettings();
            session.Islands.Reroll();
        }
    }

    private void OnIslandApplyClick(object? sender, RoutedEventArgs e)
    {
        if (session != null)
        {
            // Plan with the bar's latest values first: a slider moved a moment
            // ago may not have been planned yet (the short wait above).
            islandWait.Stop();
            ApplyIslandSettings();
            session.Islands.Apply();
        }
    }

    // Says what the preview will add.
    private void RefreshIslandHint()
    {
        IslandPlan? plan = session?.Islands.Plan;
        IslandApplyButton.IsEnabled = plan != null && plan.Outlines.Count > 0;
        IslandRerollButton.IsEnabled = plan != null;
        if (plan == null)
        {
            IslandHint.Text = "Drag on the map from the centre outwards.";
            return;
        }

        int provinces = 0;
        foreach (int count in plan.ProvinceCounts)
        {
            provinces += count;
        }

        string leftOut = plan.LeftOut == 0 ? string.Empty : " " + plan.LeftOut + " left out (they would touch existing land).";
        IslandHint.Text = CountWords.Of(plan.Outlines.Count, "island") + ", " + CountWords.Of(provinces, "province") + "." + leftOut;
    }
}
