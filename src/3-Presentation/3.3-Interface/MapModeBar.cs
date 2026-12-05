// MapModeBar.cs (subset 3.3 Interface)
//
// WHAT: the row of map mode buttons under the map (step 8), one button
// per mode, each with its key: "1 Provinces", "2 Culture", "3 Geography:
// Region"... The shown mode's button is pressed in. A "Legend" box at the
// end shows or hides the legend.
//
// WHY: the step 8 layout (Paradox-like, see docs/steps/step-08.md): every
// mode visible at a glance, a click or a key away. The bar only shows the list and reports
// clicks; the window decides what a mode does (MainWindowMapModes.cs).

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;

namespace FantasyMap.Presentation.Interface;

/// <summary>The row of map mode buttons (see the file header).</summary>
public sealed class MapModeBar : UserControl
{
    private readonly WrapPanel buttons = new WrapPanel { Orientation = Orientation.Horizontal };
    private readonly List<ToggleButton> modeButtons = new List<ToggleButton>();
    private readonly CheckBox legendCheck = new CheckBox { Content = "Legend", IsChecked = true, Margin = new Thickness(12, 0, 0, 0) };

    /// <summary>Creates an empty bar.</summary>
    public MapModeBar()
    {
        DockPanel row = new DockPanel { Margin = new Thickness(10, 4) };
        TextBlock title = new TextBlock { Text = "Map mode:", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
        DockPanel.SetDock(title, Dock.Left);
        DockPanel.SetDock(legendCheck, Dock.Right);
        row.Children.Add(title);
        row.Children.Add(legendCheck);
        row.Children.Add(buttons);
        Content = row;
        legendCheck.IsCheckedChanged += (sender, e) => LegendToggled?.Invoke(this, LegendWanted);
    }

    /// <summary>Raised when a mode button is clicked, with the mode's position in the list (from 0).</summary>
    public event EventHandler<int>? ModeClicked;

    /// <summary>Raised when the Legend box is ticked or unticked, with its new state.</summary>
    public event EventHandler<bool>? LegendToggled;

    /// <summary>True while the Legend box is ticked.</summary>
    public bool LegendWanted
    {
        get { return legendCheck.IsChecked == true; }
        set { legendCheck.IsChecked = value; }
    }

    /// <summary>The names on the buttons, in order (for tests).</summary>
    public IReadOnlyList<string> ButtonNames
    {
        get
        {
            List<string> names = new List<string>();
            foreach (ToggleButton button in modeButtons)
            {
                names.Add((string)button.Content!);
            }

            return names;
        }
    }

    /// <summary>The position of the pressed-in button, or -1.</summary>
    public int PressedPosition { get; private set; } = -1;

    /// <summary>Shows a new list of modes, with one of them pressed in.</summary>
    /// <param name="modes">The modes, from MapModeList.Build.</param>
    /// <param name="shownPosition">The position of the shown mode.</param>
    public void Show(IReadOnlyList<MapModeEntry> modes, int shownPosition)
    {
        ArgumentNullException.ThrowIfNull(modes);
        buttons.Children.Clear();
        modeButtons.Clear();
        for (int i = 0; i < modes.Count; i++)
        {
            MapModeEntry mode = modes[i];
            int position = i;
            ToggleButton button = new ToggleButton
            {
                Content = mode.KeyLabel.Length > 0 ? mode.KeyLabel + "  " + mode.Name : mode.Name,
                Margin = new Thickness(0, 0, 6, 4),
            };
            ToolTip.SetTip(button, mode.KeyLabel.Length > 0 ? "Key " + mode.KeyLabel : "No key: modes after the tenth have none.");

            // A toggle button would also switch itself off when clicked
            // again; the window decides which one is pressed (see Press).
            button.Click += (sender, e) =>
            {
                ModeClicked?.Invoke(this, position);
                Press(PressedPosition);
            };
            modeButtons.Add(button);
            buttons.Children.Add(button);
        }

        Press(shownPosition);
    }

    /// <summary>Presses in one button (and releases the others).</summary>
    /// <param name="position">The position of the shown mode.</param>
    public void Press(int position)
    {
        PressedPosition = position;
        for (int i = 0; i < modeButtons.Count; i++)
        {
            modeButtons[i].IsChecked = i == position;
        }
    }
}
