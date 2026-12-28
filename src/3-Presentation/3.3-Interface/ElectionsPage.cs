// ElectionsPage.cs (subset 3.3 Interface)
//
// WHAT: the common part of the five pages of the Elections window (People,
// Changes, Parties, Elections, Opinion): a page is made again from the country whenever
// it changes, and the user must not notice it.
//
// WHY MADE AGAIN WHOLE: one change touches many places (a new party adds a
// column, a value removed shortens rules), and undo can change anything. Making
// all of it again is one simple way that is never wrong. Four things keep it
// unnoticed:
//   - the page stays scrolled where it was;
//   - the box that had the keyboard is found again by its name;
//   - what is over the scrolled part stays there (MakeTop), such as the names of the
//     parties over their long table;
//   - nothing is replaced while a mouse button is down: leaving a box by a click
//     on a button would otherwise take that button away before it is released.

using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Threading;
using Worldbuilder.Model.Elections;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>One page of the Elections window (see the file header).</summary>
internal abstract partial class ElectionsPage : UserControl
{
    private readonly ScrollViewer scroll = new ScrollViewer();  // up and down only: a wide table has its own (Wide)
    private readonly ScrollViewer sideways = new ScrollViewer { HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled };
    private readonly DockPanel whole = new DockPanel();
    private readonly ContentControl years = new ContentControl();  // for which year the settings hold (YearsBar.cs)
    private readonly ContentControl top = new ContentControl();
    private readonly ContentControl bottom = new ContentControl();
    private double leastWidth;
    private object? shown;  // what the page was last made from
    private bool mouseDown;
    private bool waiting;

    /// <summary>Creates the page, empty until <see cref="Refresh"/>.</summary>
    /// <param name="desk">What the parts of the window share.</param>
    protected ElectionsPage(ElectionDesk desk)
    {
        Desk = desk;
        foreach ((ContentControl part, Dock side) in new[] { (years, Dock.Top), (Tools, Dock.Top), (top, Dock.Top), (bottom, Dock.Bottom) })
        {
            DockPanel.SetDock(part, side);
            part.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            whole.Children.Add(part);
        }

        whole.Children.Add(scroll);
        sideways.Content = whole;
        SizeChanged += (sender, e) => FitWidth();
        Content = sideways;
        desk.Refused += (sender, e) => MakeAgain();
        desk.SettingsYearChanged += (sender, e) => Refresh();
        AddHandler(PointerPressedEvent, (sender, e) => mouseDown = true, RoutingStrategies.Tunnel, true);
        AddHandler(PointerReleasedEvent, (sender, e) => OnMouseUp(), RoutingStrategies.Tunnel | RoutingStrategies.Bubble, true);
        AddHandler(PointerCaptureLostEvent, (sender, e) => OnMouseUp(), RoutingStrategies.Bubble, true);
    }

    /// <summary>What the parts of the window share.</summary>
    protected ElectionDesk Desk { get; }

    /// <summary>What stays at the very top and is never made again, such as a search box; empty unless a page fills it.</summary>
    protected ContentControl Tools { get; } = new ContentControl();

    /// <summary>True for a page whose settings can be other ones in later years.</summary>
    protected bool ChangesWithTime { get; init; }

    /// <summary>The country as the page shows it: with the settings of the year chosen, if they can change.</summary>
    protected Society? Shown
    {
        get { return ChangesWithTime ? Desk.SocietyThen : Desk.Society; }
    }

    /// <summary>The width under which the page scrolls sideways as a whole (a table that cannot be narrower).</summary>
    protected double LeastWidth
    {
        get
        {
            return leastWidth;
        }

        set
        {
            leastWidth = value;
            FitWidth();
        }
    }

    /// <summary>Makes the page again if the country has changed.</summary>
    public virtual void Refresh()
    {
        if (!Equals(shown, MadeFrom()))
        {
            MakeAgain();
        }
    }

    /// <summary>Makes the page again: something else than the country has changed (a part was unfolded).</summary>
    protected void MakeAgain()
    {
        if (mouseDown)
        {
            waiting = true;
            return;
        }

        waiting = false;
        shown = MadeFrom();
        string? place = (TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() as Control)?.Name;
        Vector offset = scroll.Offset;
        Society? society = Shown;
        years.Content = society == null || !ChangesWithTime ? null : Padded(YearsBar.Of(Desk), 4, 0);
        scroll.Content = society == null ? null : Padded(Make(society), 4, 12);
        top.Content = society == null ? null : Padded(MakeTop(society), 4, 0);
        bottom.Content = society == null ? null : Padded(MakeBottom(society), 6, 6);
        Dispatcher.UIThread.Post(() =>
        {
            scroll.Offset = offset;
            FocusAgain(place);
        }, DispatcherPriority.Loaded);
    }

    /// <summary>What the page depends on: it is made again when this is another object.</summary>
    /// <returns>The country, unless a page needs more.</returns>
    protected virtual object? MadeFrom()
    {
        return ChangesWithTime ? (Desk.Society, Desk.SettingsYear) : Desk.Society;
    }

    /// <summary>Makes the content of the page.</summary>
    /// <param name="society">The country.</param>
    /// <returns>The content.</returns>
    protected abstract Control Make(Society society);

    /// <summary>Makes what stays in view over the scrolled part.</summary>
    /// <param name="society">The country.</param>
    /// <returns>The control; null for nothing.</returns>
    protected virtual Control? MakeTop(Society society)
    {
        return null;
    }

    /// <summary>Makes what stays in view under the scrolled part.</summary>
    /// <param name="society">The country.</param>
    /// <returns>The control; null for nothing.</returns>
    protected virtual Control? MakeBottom(Society society)
    {
        return null;
    }

    /// <summary>A title over a group of settings, with an explanation behind an "i".</summary>
    /// <param name="words">One to four words.</param>
    /// <param name="info">The explanation; "" for none.</param>
    /// <returns>The title.</returns>
    protected static Control Heading(string words, string info = "")
    {
        TextBlock text = new TextBlock { Text = words, Classes = { "heading" } };
        return info.Length == 0 ? text : InfoButton.Beside(text, info);
    }

    /// <summary>Controls side by side, all at the same height; they go to a new line when there is no more room.</summary>
    /// <param name="controls">The controls.</param>
    /// <returns>The line.</returns>
    protected static WrapPanel Line(params Control[] controls)
    {
        WrapPanel line = new WrapPanel { Orientation = Orientation.Horizontal };
        foreach (Control control in controls)
        {
            control.Margin = new Thickness(control.Margin.Left, 2, 6, 2);
            control.VerticalAlignment = VerticalAlignment.Center;
            line.Children.Add(control);
        }

        return line;
    }

    /// <summary>A table that may be wider than the page: it scrolls sideways alone, so that the rest of the page still fits.</summary>
    /// <param name="table">The table.</param>
    /// <returns>The table, able to scroll.</returns>
    protected static Control Wide(Control table)
    {
        return new ScrollViewer
        {
            Content = new Border { Child = table, Padding = new Thickness(0, 0, 0, 10) },  // room for the bar under it
            HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
        };
    }

    /// <summary>A word of a line.</summary>
    /// <param name="text">The word.</param>
    /// <returns>The text.</returns>
    protected static TextBlock Word(string text)
    {
        return new TextBlock { Text = text, VerticalAlignment = VerticalAlignment.Center };
    }

    /// <summary>The arrow of something that unfolds: down when it is open, to the right when it is not.</summary>
    /// <param name="open">Whether it is open.</param>
    /// <returns>The arrow.</returns>
    protected static Control FoldArrow(bool open)
    {
        Control arrow = UiIcon.Small(open ? "Down" : "Next", 10);
        arrow.HorizontalAlignment = HorizontalAlignment.Left;
        return arrow;
    }

    /// <summary>A remark in small letters under something.</summary>
    /// <param name="text">The remark.</param>
    /// <returns>The text.</returns>
    protected static TextBlock Remark(string text)
    {
        return new TextBlock { Text = text, FontSize = 12, Opacity = 0.8, TextWrapping = TextWrapping.Wrap };
    }

    /// <summary>A button.</summary>
    /// <param name="words">What is written on it.</param>
    /// <param name="click">What it does.</param>
    /// <returns>The button.</returns>
    protected static Button Push(string words, Action click)
    {
        Button button = new Button { Content = words };
        button.Click += (sender, e) => click();
        return button;
    }

    /// <summary>A small cross.</summary>
    /// <param name="tip">What it removes, for example "Remove this party".</param>
    /// <param name="click">What it does.</param>
    /// <returns>The button.</returns>
    protected static Button Cross(string tip, Action click)
    {
        Button button = UiIcon.ButtonWith("Close", tip, 11);
        button.Click += (sender, e) => click();
        return button;
    }

    /// <summary>A line for a slider: the results move with it, the map changes when it is let go.</summary>
    /// <param name="slider">The slider.</param>
    /// <param name="name">What is done, for the undo list.</param>
    /// <param name="change">Gives the country with the slider's value.</param>
    protected void Follow(SliderRow slider, string name, Func<Society, double, Society> change)
    {
        slider.Changed += (sender, e) => Desk.Try(society => change(society, slider.Value));
        slider.Settled += (sender, e) => Desk.Change(name, society => change(society, slider.Value));
    }

    // The same margins at the sides for the three parts, so that their columns are one under the other.
    private static Border? Padded(Control? part, double above, double below)
    {
        return part == null ? null : new Border { Padding = new Thickness(2, above, 14, below), Child = part };
    }

    private void FitWidth()
    {
        whole.Width = Bounds.Width <= 0 ? double.NaN : Math.Max(Bounds.Width, leastWidth);
    }

    private void OnMouseUp()
    {
        mouseDown = false;
        if (waiting)
        {
            Dispatcher.UIThread.Post(() =>
            {
                if (waiting)
                {
                    MakeAgain();
                }
            });
        }
    }

    private void FocusAgain(string? name)
    {
        if (!string.IsNullOrEmpty(name) && this.GetLogicalDescendants().OfType<Control>().FirstOrDefault(one => one.Name == name) is Control again)
        {
            again.Focus(NavigationMethod.Tab);  // as if Tab had been pressed: a text box then selects its text
        }
    }
}
