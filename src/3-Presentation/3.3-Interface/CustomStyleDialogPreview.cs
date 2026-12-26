// CustomStyleDialogPreview.cs (subset 3.3 Interface)
//
// WHAT: another part of the CustomStyleDialog class ("partial class"): the
// preview, a long and a short stroke with the border the style makes of them.
// WHY APART: to keep both files short.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Media;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.TerrainStyles;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The preview of the window (see the file header).</summary>
public sealed partial class CustomStyleDialog
{
    // Draws a 700 km and a 140 km line with the current values.
    private void DrawPreview()
    {
        preview.Children.Clear();
        problemText.Text = Problem(draft) ?? "";
        List<Position> longStroke = new List<Position>();
        for (int i = 0; i <= 14; i++)
        {
            double x = i * 50;
            longStroke.Add(new Position(x, 40 * Math.Sin((x / 170) + 0.4)));
        }

        List<Position> shortStroke = new List<Position> { new Position(780, 0), new Position(920, 0) };
        double scale = PreviewWidth / 960;
        DrawLine(longStroke, UiColours.BrushOf(this, UiColours.MarriageBrush), scale);
        DrawLine(shortStroke, UiColours.BrushOf(this, UiColours.MarriageBrush), scale);
        preview.Children.Add(new Rectangle { Width = 100 * scale, Height = 3, Fill = UiColours.BrushOf(this, UiColours.CardTextBrush), [Canvas.LeftProperty] = 8.0, [Canvas.TopProperty] = PreviewHeight - 10 });
        // The preview is drawn whenever the settings themselves are valid
        // (a missing name does not stop it).
        WalkSettings settings = draft.ToSettings();
        try
        {
            settings.Check();
        }
        catch (ArgumentException)
        {
            return; // The problem text already says what is wrong.
        }

        WalkStyle style = new WalkStyle("custom-preview", 1, "Preview", settings);
        DrawLine(style.Generate(longStroke, 0.5, 11), UiColours.BrushOf(this, UiColours.CardTextBrush), scale);
        DrawLine(style.Generate(shortStroke, 0.5, 12), UiColours.BrushOf(this, UiColours.CardTextBrush), scale);
    }

    private void DrawLine(List<Position> line, IBrush colour, double scale)
    {
        List<Point> points = new List<Point>();
        foreach (Position p in line)
        {
            points.Add(new Point(((p.X + 20) * scale), (PreviewHeight / 2) + (p.Y * scale)));
        }

        preview.Children.Add(new Polyline { Points = points, Stroke = colour, StrokeThickness = 1.2 });
    }
}
