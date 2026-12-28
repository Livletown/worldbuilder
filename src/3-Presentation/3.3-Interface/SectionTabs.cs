// SectionTabs.cs (subset 3.3 Interface)
//
// WHAT: a row of names ("Family", "Attributes"...) with one part of a
// window under it at a time. The States, Characters and Dynasties windows
// show what they know about the selected object this way.
// WHY: all the parts one under the other made a very long page, in which a
// newcomer had to scroll to find anything. The other parts are only
// hidden, not removed: what was typed in them stays. The windows make their
// details again after every change, so the chosen name is kept in a
// SectionChoice, given again each time.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.LogicalTree;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Remembers which part a window shows (see the file header).</summary>
public sealed class SectionChoice
{
    /// <summary>The name of the part shown; "" for the first one.</summary>
    public string Name { get; set; } = "";
}

/// <summary>Parts of a window, one shown at a time (see the file header).</summary>
public sealed class SectionTabs : DockPanel
{
    private readonly SectionChoice choice;
    private readonly TabStrip names = new TabStrip();
    private readonly List<StackPanel> parts = new List<StackPanel>();
    private readonly StackPanel partsPanel = new StackPanel();
    private readonly ScrollViewer? scroller;

    // True from the moment a part is shown until its boxes have been drawn.
    private bool partJustShown;

    /// <summary>Creates the row of names, without parts yet.</summary>
    /// <param name="choice">Which part is shown; the same object each time the window makes its details again.</param>
    /// <param name="scrolls">True when only the part scrolls, with the names always in sight above it; false when the window scrolls it all.</param>
    public SectionTabs(SectionChoice choice, bool scrolls = false)
    {
        ArgumentNullException.ThrowIfNull(choice);
        this.choice = choice;
        SetDock(names, Dock.Top);
        Children.Add(names);
        scroller = scrolls ? new ScrollViewer { Content = partsPanel } : null;
        Children.Add(scroller != null ? scroller : partsPanel);

        // The boxes of a part tell of their text when they are first shown: that is no edit either.
        AddHandler(TextBox.TextChangedEvent, (sender, e) => e.Handled = e.Handled || partJustShown);
        AddHandler(SelectingItemsControl.SelectionChangedEvent, (sender, e) => e.Handled = e.Handled || partJustShown);
        AddHandler(ToggleButton.IsCheckedChangedEvent, (sender, e) => e.Handled = e.Handled || partJustShown);
        names.SelectionChanged += (sender, e) =>
        {
            ShowChosen();
            e.Handled = true;  // looking at another part changes nothing in the map: the window must not take it for an edit (ToolWindows.WatchEdits)
        };
    }

    /// <summary>Adds a part.</summary>
    /// <param name="name">Its name, one word when possible.</param>
    /// <param name="content">What it shows, from top to bottom.</param>
    public void Add(string name, params Control[] content)
    {
        ArgumentNullException.ThrowIfNull(content);
        StackPanel part = new StackPanel { Spacing = 8, Margin = new Thickness(0, 10, scroller == null ? 0 : 12, 0), IsVisible = false };  // 12: room for the scroll bar
        part.Children.AddRange(content);
        parts.Add(part);
        partsPanel.Children.Add(part);
        names.Items.Add(new TabStripItem { Content = name, FontSize = 14, MinHeight = 32, Padding = new Thickness(9, 0) });
        if (parts.Count == 1 || name == choice.Name)
        {
            names.SelectedIndex = parts.Count - 1;
        }
    }

    /// <summary>Shows a part, as a click on its name does.</summary>
    /// <param name="name">Its name; nothing happens for an unknown one.</param>
    public void Select(string name)
    {
        for (int i = 0; i < parts.Count; i++)
        {
            if (NameOf(i) == name)
            {
                choice.Name = name;
                names.SelectedIndex = i;
            }
        }
    }

    /// <summary>Shows the part of a window that a click elsewhere is about, for example on the picture beside it.</summary>
    /// <param name="inside">Something in one of the parts of the window.</param>
    /// <param name="name">The name of the part to show.</param>
    public static void SelectAround(Control inside, string name)
    {
        inside.FindLogicalAncestorOfType<SectionTabs>()?.Select(name);
    }

    // Adding the first part selects it before the remembered one is there:
    // only a choice made once every part exists is remembered, by the click.
    private void ShowChosen()
    {
        partJustShown = true;
        ToolWindows.AfterFilling(() => partJustShown = false);
        int chosen = names.SelectedIndex;
        for (int i = 0; i < parts.Count; i++)
        {
            parts[i].IsVisible = i == chosen;
        }

        scroller?.ScrollToHome();  // another part begins at its top

        if (IsLoaded && chosen >= 0)
        {
            choice.Name = NameOf(chosen);
        }
    }

    private string NameOf(int index)
    {
        return (string)((TabStripItem)names.Items[index]!).Content!;
    }
}
