// RuleStack.cs (subset 3.3 Interface)
//
// WHAT: the block that holds the whole rule of "who can vote": orange, with the
// curved notch and tab of the blocks of Scratch 3, and the words "People can vote
// if" before the condition (RuleHexagon.cs), like Scratch's "wait until".

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The block of the whole rule (see the file header).</summary>
internal sealed class RuleStack : Decorator
{
    private const double Corner = 4;
    private const double NotchLeft = 12;
    private const double NotchDepth = 5;

    /// <summary>Creates the block.</summary>
    /// <param name="words">What is written before the condition.</param>
    /// <param name="condition">The condition.</param>
    public RuleStack(string words, Control condition)
    {
        HorizontalAlignment = HorizontalAlignment.Left;
        DockPanel content = new DockPanel { Margin = new Thickness(10, NotchDepth + 3, 8, NotchDepth + 4) };
        TextBlock text = new TextBlock { Text = words, Foreground = UiColours.LightInk, FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
        DockPanel.SetDock(text, Dock.Left);
        content.Children.Add(text);
        content.Children.Add(condition);
        Child = content;
        ActualThemeVariantChanged += (sender, e) => InvalidateVisual();  // its colours are read while painting
    }

    /// <inheritdoc/>
    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.DrawGeometry(UiColours.BrushOf(this, UiColours.RuleBlockBrush), new Pen(new SolidColorBrush(Colors.Black, 0.35), 1), Shape());
    }

    // The outline, clockwise from the top left corner; the tab hangs under the bottom edge.
    private StreamGeometry Shape()
    {
        double right = Bounds.Width - 0.5;
        double bottom = Bounds.Height - NotchDepth - 0.5;
        StreamGeometry shape = new StreamGeometry();
        using StreamGeometryContext pen = shape.Open();
        pen.BeginFigure(new Point(0.5, Corner), true);
        pen.QuadraticBezierTo(new Point(0.5, 0.5), new Point(Corner, 0.5));
        Notch(pen, NotchLeft, 0.5, 1);
        pen.LineTo(new Point(right - Corner, 0.5));
        pen.QuadraticBezierTo(new Point(right, 0.5), new Point(right, Corner));
        pen.LineTo(new Point(right, bottom - Corner));
        pen.QuadraticBezierTo(new Point(right, bottom), new Point(right - Corner, bottom));
        Notch(pen, NotchLeft + 22, bottom, -1);
        pen.LineTo(new Point(Corner, bottom));
        pen.QuadraticBezierTo(new Point(0.5, bottom), new Point(0.5, bottom - Corner));
        pen.EndFigure(true);
        return shape;
    }

    // The soft notch of Scratch, 22 wide: down a slope, along, and up again. "way" is 1 to the right, -1 to the left.
    private static void Notch(StreamGeometryContext pen, double x, double y, int way)
    {
        pen.LineTo(new Point(x, y));
        pen.CubicBezierTo(new Point(x + (3 * way), y), new Point(x + (4 * way), y + NotchDepth), new Point(x + (7 * way), y + NotchDepth));
        pen.LineTo(new Point(x + (15 * way), y + NotchDepth));
        pen.CubicBezierTo(new Point(x + (18 * way), y + NotchDepth), new Point(x + (19 * way), y), new Point(x + (22 * way), y));
    }
}
