// InfoButton.cs (subset 3.3 Interface)
//
// WHAT: the small round "i" beside a title, a box or a button (0.59.0, the
// project owner's request). A click shows its explanation in a bubble; a
// click elsewhere, or Escape, closes it.
//
// WHY: long explanations written in the windows took space every day for
// something read once. The rule for every window: a title or a button says
// WHAT it is in a few words; HOW it works, what else it changes and examples
// go in the "i". Written out in full, as before: problems, results, and the
// one thing to do when a list is empty.
//
// WHY A CLICK and not only the mouse resting on it (a tooltip): one sees
// that there is something to read, and the text stays as long as wanted.

using System;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The "i" that shows an explanation when clicked (see the file header). Example: <c>InfoButton.Beside(box, "Left out of the lists, still drawn.")</c>.</summary>
public sealed class InfoButton : Button
{
    private const double Size = 18;

    private readonly TextBlock explanation = new TextBlock { TextWrapping = TextWrapping.Wrap, MaxWidth = 340 };
    private readonly Flyout bubble;

    /// <summary>Creates an "i" without explanation (it is hidden until it has one).</summary>
    public InfoButton()
    {
        Content = new TextBlock { Text = "i", FontSize = 12, FontWeight = FontWeight.Bold, FontStyle = FontStyle.Italic, LineHeight = 14 };
        Width = Size;
        Height = Size;
        MinWidth = 0;
        MinHeight = 0;
        Padding = new Thickness(0);
        CornerRadius = new CornerRadius(Size / 2);
        HorizontalContentAlignment = HorizontalAlignment.Center;
        VerticalContentAlignment = VerticalAlignment.Center;
        VerticalAlignment = VerticalAlignment.Center;
        IsVisible = false;
        AutomationProperties.SetName(this, "Explanation");
        bubble = new Flyout { Content = explanation, Placement = PlacementMode.BottomEdgeAlignedLeft };

        // The keyboard stays on the "i", so that Escape reaches OnKeyDown below.
        bubble.ShowMode = FlyoutShowMode.Transient;
        Flyout = bubble;
    }

    /// <summary>Creates an "i" with its explanation.</summary>
    /// <param name="info">The explanation.</param>
    public InfoButton(string info)
        : this()
    {
        Info = info;
    }

    /// <summary>The explanation shown by a click; with "" the "i" is hidden.</summary>
    public string Info
    {
        get
        {
            return explanation.Text ?? "";
        }

        set
        {
            explanation.Text = value;
            IsVisible = !string.IsNullOrEmpty(value);
            AutomationProperties.SetHelpText(this, value);  // read aloud by screen readers
        }
    }

    /// <summary>True while the explanation is shown.</summary>
    public bool IsOpen
    {
        get { return bubble.IsOpen; }
    }

    /// <summary>It looks like any other button.</summary>
    protected override Type StyleKeyOverride => typeof(Button);

    /// <summary>A control with an "i" on its right.</summary>
    /// <param name="control">The control, for example a check box.</param>
    /// <param name="info">The explanation.</param>
    /// <returns>Both, side by side; long words wrap in the room there is.</returns>
    public static Control Beside(Control control, string info)
    {
        ArgumentNullException.ThrowIfNull(control);
        Grid line = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), HorizontalAlignment = HorizontalAlignment.Left };
        InfoButton button = new InfoButton(info) { Margin = new Thickness(6, 0, 0, 0) };
        Grid.SetColumn(button, 1);
        line.Children.Add(control);
        line.Children.Add(button);
        return line;
    }

    /// <summary>A few words with an "i" on their right.</summary>
    /// <param name="words">The words, short enough for one line.</param>
    /// <param name="info">The explanation.</param>
    /// <param name="opacity">How strongly the words are written: 1, or less for a remark.</param>
    /// <returns>Both, side by side.</returns>
    public static Control Line(string words, string info, double opacity = 1)
    {
        return Beside(new TextBlock { Text = words, Opacity = opacity, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center }, info);
    }

    /// <summary>
    /// With a bubble open, a click on another "i" opens that one at once: the
    /// click that closes the bubble also acts on what is under it. Not in the
    /// main window, where that click could draw on the map.
    /// </summary>
    /// <param name="e">Where the "i" was placed.</param>
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        bubble.OverlayDismissEventPassThrough = TopLevel.GetTopLevel(this) is not MainWindow;
    }

    /// <summary>Escape closes the explanation, not the window it is in.</summary>
    /// <param name="e">The key.</param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        if (e.Key == Key.Escape && bubble.IsOpen)
        {
            bubble.Hide();
            e.Handled = true;
            return;
        }

        base.OnKeyDown(e);
    }
}
