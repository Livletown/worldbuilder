// MainWindowSplit.cs (subset 3.3 Interface)
//
// WHAT: another part of the MainWindow class ("partial class"): the Split
// row (step 10d), shown only while the Split tool is in use. It holds the
// tool's settings in plain words (spec 3.2): how many provinces (an exact
// number, or an average size in km²), the method, evenness, irregular
// borders, size variation, stretch and its direction, the style of all
// new borders, the style of the selected pinned centre's province, and the
// Re-roll and Apply buttons. A hint says what the preview will make.
//
// WHY A SHORT WAIT BEFORE PLANNING AGAIN: planning takes up to about half
// a second for 120 provinces. While a slider is dragged it would plan
// dozens of times; instead the plan is made once the slider has been
// still for a quarter of a second. Lists and number boxes plan at once.

using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Worldbuilder.Model.Splitting;
using Worldbuilder.Model.TerrainStyles;
using Worldbuilder.Presentation.EditingTools;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The Split row of the main window (see the file header).</summary>
public sealed partial class MainWindow
{
    private readonly DispatcherTimer splitWait = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
    private bool fillingSplit;

    // The name of the style chosen for all new borders ("" for straight). Kept by
    // name, because the style list is rebuilt when the map's custom styles change.
    private string splitStyleName = "smooth-fractured";

    // Fills the row's lists once, when the window opens, and listens to its controls.
    private void FillSplitRow()
    {
        SplitCountModeBox.ItemsSource = new List<string> { "Exact number", "Average size (km²)" };
        SplitCountModeBox.SelectedIndex = 0;
        // The order of the list (after 0.15.0): from the most organic to the
        // straightest; ChosenSplitMethod turns a position into a method.
        SplitMethodBox.ItemsSource = new List<string> { "Grow from centres", "Curved cuts", "Straight cuts" };
        SplitMethodBox.SelectedIndex = 0;
        splitWait.Tick += (sender, e) =>
        {
            splitWait.Stop();
            ApplySplitSettings();
        };
        SplitCountModeBox.SelectionChanged += (sender, e) => OnSplitSettingChanged(false);
        SplitMethodBox.SelectionChanged += (sender, e) => OnSplitSettingChanged(false);
        SplitStyleBox.SelectionChanged += (sender, e) =>
        {
            if (!fillingSplit)
            {
                splitStyleName = ChosenSplitStyle()?.Name ?? string.Empty;
            }

            OnSplitSettingChanged(false);
        };
        SplitNumberBox.ValueChanged += (sender, e) => OnSplitSettingChanged(false);
        SplitSizeBox.ValueChanged += (sender, e) => OnSplitSettingChanged(false);
        SplitPinStyleBox.SelectionChanged += (sender, e) => OnPinStylePicked();
        foreach (RangeBase slider in new RangeBase[] { SplitEvennessSlider, SplitIrregularSlider, SplitVariationSlider, SplitStretchSlider, SplitDirectionSlider })
        {
            slider.PropertyChanged += (sender, e) =>
            {
                if (e.Property == RangeBase.ValueProperty)
                {
                    OnSplitSettingChanged(true);
                }
            };
        }

        RefreshSplitStyles();
    }

    // Connects the row to a new session's Split tool (called for every map opened).
    private void ConnectSplit()
    {
        if (session == null)
        {
            return;
        }

        session.Splitter.Changed += (sender, e) => RefreshSplitHint();
        session.Splitter.Settings = ReadSplitSettings();
        RefreshSplitHint();
    }

    // Fills both style lists from the line style row's list (built-in and custom styles).
    private void RefreshSplitStyles()
    {
        if (SplitStyleBox == null)
        {
            return;
        }

        fillingSplit = true;
        List<string> names = new List<string> { "Straight (no style)" };
        List<string> pinNames = new List<string> { "Same as all new borders" };
        int index = 0;
        for (int i = 0; i < listedStyles.Count; i++)
        {
            names.Add(listedStyles[i].DisplayName);
            pinNames.Add(listedStyles[i].DisplayName);
            if (listedStyles[i].Name == splitStyleName)
            {
                index = i + 1;
            }
        }

        SplitStyleBox.ItemsSource = names;
        SplitStyleBox.SelectedIndex = index;
        SplitPinStyleBox.ItemsSource = pinNames;
        fillingSplit = false;

        // The tool gets the style objects of the new list (an edited custom style is a new object).
        ApplySplitSettings();
        RefreshSplitHint();
    }

    private TerrainStyle? ChosenSplitStyle()
    {
        int index = SplitStyleBox.SelectedIndex;
        return index >= 1 && index <= listedStyles.Count ? listedStyles[index - 1] : null;
    }

    // A list or number box plans again at once; a slider waits until it is still.
    private void OnSplitSettingChanged(bool fromSlider)
    {
        if (fillingSplit)
        {
            return;
        }

        bool bySize = SplitCountModeBox.SelectedIndex == 1;
        SplitNumberBox.IsVisible = !bySize;
        SplitSizeBox.IsVisible = bySize;
        splitWait.Stop();
        if (fromSlider)
        {
            splitWait.Start();
        }
        else
        {
            ApplySplitSettings();
        }
    }

    // Gives the row's settings to the tool and plans again.
    private void ApplySplitSettings()
    {
        if (session == null)
        {
            return;
        }

        session.Splitter.Settings = ReadSplitSettings();
        session.Splitter.Replan();
    }

    // The settings as the row shows them (the roughness is the line style row's).
    private SplitSettings ReadSplitSettings()
    {
        return new SplitSettings
        {
            ByAverageSize = SplitCountModeBox.SelectedIndex == 1,
            Number = (int)Math.Clamp(SplitNumberBox.Value ?? 10, 2, SplitSettings.MaximumCount),
            AverageSize = (double)Math.Max(SplitSizeBox.Value ?? 10000, 1),
            Method = ChosenSplitMethod(),
            Evenness = SplitEvennessSlider.Value,
            Irregular = SplitIrregularSlider.Value,
            SizeVariation = SplitVariationSlider.Value,
            Stretch = SplitStretchSlider.Value,
            StretchDirection = SplitDirectionSlider.Value,
            Style = ChosenSplitStyle(),
            Roughness = RoughnessSlider.Value,
        };
    }

    private void OnPinStylePicked()
    {
        if (fillingSplit || session == null)
        {
            return;
        }

        int index = SplitPinStyleBox.SelectedIndex;
        session.Splitter.SetSelectedPinStyle(index >= 1 && index <= listedStyles.Count ? listedStyles[index - 1] : null);
    }

    private void OnSplitRerollClick(object? sender, RoutedEventArgs e)
    {
        if (session != null)
        {
            splitWait.Stop();
            session.Splitter.Settings = ReadSplitSettings();
            session.Splitter.Reroll();
        }
    }

    private void OnSplitApplyClick(object? sender, RoutedEventArgs e)
    {
        if (session != null)
        {
            splitWait.Stop();
            MessageText.Text = "Splitting... (on a large map this can take several seconds)";
            SplitApplyButton.IsEnabled = false;

            // Split once the message is on screen: a job of lower priority than drawing.
            EditingSession current = session;
            Dispatcher.UIThread.Post(() => current.Splitter.Apply(), DispatcherPriority.Background);
        }
    }

    // Says what the preview will make, and shows the selected pin's style.
    private void RefreshSplitHint()
    {
        SplitTool? tool = session?.Splitter;
        SplitPlan? plan = tool?.Plan;
        SplitApplyButton.IsEnabled = plan != null;
        SplitRerollButton.IsEnabled = plan != null;
        SplitPinStyleBox.IsEnabled = tool != null && tool.SelectedPin >= 0;
        fillingSplit = true;
        TerrainStyle? pinStyle = tool == null || tool.SelectedPin < 0 ? null : tool.Pins[tool.SelectedPin].OwnStyle;
        // "Same as all new borders" (0) when the pin has no style of its own, or its style is no longer listed.
        SplitPinStyleBox.SelectedIndex = pinStyle == null ? 0 : listedStyles.IndexOf(pinStyle) + 1;
        fillingSplit = false;
        if (plan == null)
        {
            SplitHint.Text = "Click the province to split.";
            return;
        }

        double smallest = double.MaxValue;
        double largest = 0;
        double total = 0;
        foreach (double area in plan.Areas)
        {
            smallest = Math.Min(smallest, area);
            largest = Math.Max(largest, area);
            total += area;
        }

        SplitHint.Text = string.Format(CultureInfo.InvariantCulture,
            "{0} provinces: smallest {1:N0} km², average {2:N0}, largest {3:N0}. {4} pinned centres.",
            plan.ProvinceCount, smallest, total / plan.ProvinceCount, largest, tool!.Pins.Count);
    }

    // The method chosen in the list (see the order where it is filled).
    private SplitMethod ChosenSplitMethod()
    {
        if (SplitMethodBox.SelectedIndex == 1)
        {
            return SplitMethod.CurvedCuts;
        }

        return SplitMethodBox.SelectedIndex == 2 ? SplitMethod.StraightCuts : SplitMethod.GrowFromCentres;
    }
}
