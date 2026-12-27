// YearBands.cs (subset 3.3 Interface)
//
// WHAT: the pieces of the small pictures along the years in "Generate people"
// (ReignBar.cs, HouseTimeline.cs): the axis with its round years, and a coloured band
// from one year to another with a name in it. Where a year goes is worked out by
// TimelineView.cs, as in the timeline panel.

using System;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Draws bands along the years (see the file header).</summary>
internal static class YearBands
{
    /// <summary>The height of the axis with its years, in pixels.</summary>
    public const double AxisHeight = 22;

    /// <summary>The view in which the years fill a width.</summary>
    /// <param name="from">The first year.</param>
    /// <param name="until">The last year.</param>
    /// <param name="width">The width in pixels.</param>
    /// <returns>The view.</returns>
    public static TimelineView Fitting(double from, double until, double width)
    {
        return new TimelineView(from, Math.Max(1, width) / Math.Max(1, until - from));
    }

    /// <summary>Draws the axis: a line, and round years under it.</summary>
    /// <param name="canvas">Where.</param>
    /// <param name="view">Which years.</param>
    /// <param name="top">The height of the line.</param>
    /// <param name="width">The width, in pixels.</param>
    /// <param name="ticksUpTo">The ticks go up to this height, thin, through the bands.</param>
    public static void DrawAxis(Canvas canvas, TimelineView view, double top, double width, double ticksUpTo)
    {
        long step = view.YearStep();
        long last = (long)Math.Floor(view.PositionAt(width));
        for (long year = (long)Math.Ceiling(view.FirstYear / step) * step; year <= last; year += step)
        {
            double x = view.X(year);
            Line tick = new Line { StartPoint = new Point(x, ticksUpTo), EndPoint = new Point(x, top + 4), StrokeThickness = 1, Opacity = 0.5 };
            UiColours.Paint(tick, Shape.StrokeProperty, UiColours.LineBrush);
            canvas.Children.Add(tick);
            TextBlock words = new TextBlock { Text = year.ToString(CultureInfo.InvariantCulture), Opacity = 0.8, [!TextBlock.FontSizeProperty] = UiColours.Live(UiLetters.TinySize) };
            Put(canvas, words, Math.Min(x + 3, width - 34), top + 3);
        }

        Line line = new Line { StartPoint = new Point(0, top), EndPoint = new Point(width, top), StrokeThickness = 1 };
        UiColours.Paint(line, Shape.StrokeProperty, UiColours.TreeLineBrush);
        canvas.Children.Add(line);
    }

    /// <summary>A coloured band with a name.</summary>
    /// <param name="width">Its width, in pixels.</param>
    /// <param name="height">Its height.</param>
    /// <param name="words">The name in it, cut off when there is no room.</param>
    /// <param name="colour">Its colour, or null for a plain card.</param>
    /// <param name="tip">What is told when the mouse is on it.</param>
    /// <param name="pressed">What a click does, or null.</param>
    /// <returns>The band.</returns>
    public static Border Make(double width, double height, string words, MapColour? colour, string tip, Action? pressed)
    {
        TextBlock text = new TextBlock
        {
            Text = words, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0),
            [!TextBlock.FontSizeProperty] = UiColours.Live(UiLetters.TinySize),
        };
        Border band = new Border { Width = Math.Max(3, width - 1), Height = height, CornerRadius = new CornerRadius(3), BorderThickness = new Thickness(1), Child = text, ClipToBounds = true };
        if (colour == null)
        {
            UiColours.Paint(band, Border.BackgroundProperty, UiColours.CardBrush);
            UiColours.Paint(band, Border.BorderBrushProperty, UiColours.CardLineBrush);
            UiColours.Paint(text, TextBlock.ForegroundProperty, UiColours.CardTextBrush);
        }
        else
        {
            Color shown = TimelineColours.Of(colour.Value);
            band.Background = new SolidColorBrush(shown);
            band.BorderBrush = new SolidColorBrush(TimelineColours.Darker(shown));
            text.Foreground = TimelineColours.IsLight(shown) ? UiColours.DarkInk : UiColours.LightInk;
        }

        ToolTip.SetTip(band, tip);
        if (pressed != null)
        {
            band.Cursor = new Cursor(StandardCursorType.Hand);
            band.PointerPressed += (sender, e) => pressed();
        }

        return band;
    }

    /// <summary>Puts a control on a canvas.</summary>
    /// <param name="canvas">The canvas.</param>
    /// <param name="control">The control.</param>
    /// <param name="x">Its left side.</param>
    /// <param name="y">Its top.</param>
    public static void Put(Canvas canvas, Control control, double x, double y)
    {
        Canvas.SetLeft(control, x);
        Canvas.SetTop(control, y);
        canvas.Children.Add(control);
    }

    /// <summary>A year in words, for example "1066".</summary>
    /// <param name="year">The year.</param>
    /// <returns>The words.</returns>
    public static string Words(double year)
    {
        return CharacterDate.NumberText(year);
    }
}
