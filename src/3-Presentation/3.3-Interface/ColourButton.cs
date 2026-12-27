// ColourButton.cs (subset 3.3 Interface)
//
// WHAT: a small square of colour; a click opens the usual colours to pick from,
// and a box to type any other one (#2F7FDD). Used for the parties and values of
// the Elections window.

using System;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Elections;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>A button that shows and changes a colour (see the file header).</summary>
internal sealed class ColourButton : Button
{
    private const int InOneRow = 6;

    /// <summary>Creates the button.</summary>
    /// <param name="colour">The colour now.</param>
    /// <param name="what">Whose colour it is, for the hover text. Example: "Greens".</param>
    /// <param name="set">Called with the new colour.</param>
    public ColourButton(MapColour colour, string what, Action<MapColour> set)
    {
        Content = Square(colour, 16);
        Classes.Add("icon");
        ToolTip.SetTip(this, "Colour of " + what);
        AutomationProperties.SetName(this, "Colour of " + what);
        Flyout flyout = new Flyout { Placement = PlacementMode.BottomEdgeAlignedLeft };
        WrapPanel choices = new WrapPanel { Width = InOneRow * 30 };
        for (int i = 0; i < ElectionColours.Count; i++)
        {
            MapColour choice = ElectionColours.At(i);  // its own variable: each button needs its own colour
            Button button = new Button { Content = Square(choice, 18), Classes = { "icon" } };
            AutomationProperties.SetName(button, choice.ToHex());
            button.Click += (sender, e) => Pick(flyout, choice, set);
            choices.Children.Add(button);
        }

        TextField typed = new TextField("ColourBox", colour.ToHex(), text =>
        {
            if (MapColour.TryParse(text, out MapColour other))
            {
                Pick(flyout, other, set);
            }
        });
        StackPanel content = new StackPanel { Spacing = 6 };
        content.Children.Add(choices);
        content.Children.Add(typed);
        flyout.Content = content;
        Flyout = flyout;
    }

    /// <summary>It looks like any other button.</summary>
    protected override Type StyleKeyOverride => typeof(Button);

    /// <summary>A map colour as a brush to draw with.</summary>
    /// <param name="colour">The colour.</param>
    /// <returns>The brush.</returns>
    public static IBrush BrushOf(MapColour colour)
    {
        return new SolidColorBrush(Color.FromRgb(colour.Red, colour.Green, colour.Blue));
    }

    /// <summary>A small square filled with a colour.</summary>
    /// <param name="colour">The colour.</param>
    /// <param name="size">Its side.</param>
    /// <returns>The square.</returns>
    public static Border Square(MapColour colour, double size)
    {
        Border square = new Border
        {
            Width = size, Height = size, CornerRadius = new CornerRadius(3), BorderThickness = new Thickness(1),
            Background = BrushOf(colour), VerticalAlignment = VerticalAlignment.Center,
        };
        UiColours.Paint(square, Border.BorderBrushProperty, UiColours.SwatchLineBrush);
        return square;
    }

    private static void Pick(Flyout flyout, MapColour colour, Action<MapColour> set)
    {
        flyout.Hide();
        set(colour);
    }
}
