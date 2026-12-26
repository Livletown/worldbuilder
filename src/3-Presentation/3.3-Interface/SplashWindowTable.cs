// SplashWindowTable.cs (subset 3.3 Interface)
//
// WHAT: the welcome picture of the "Cartographer" theme: the same icon, name,
// motto and version as in SplashWindow.cs, on a parchment map with its frame,
// lying on a wooden table. Behind them, the thin lines of the winds.
//
// WHY THE LINES: sea charts of the 1300s to 1500s were covered with straight
// lines leaving from one point in 32 directions (the "winds" of a compass),
// to steer by. It is what makes a sheet look like a chart at first sight.

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <content>The welcome picture on a wooden table (see the file header).</content>
public sealed partial class SplashWindow
{
    // The table around the sheet, in pixels.
    private const double TableEdge = 18;

    // The sheet with its frame, on the table (the window's own background).
    private Border BuildSheetOnTable(Control words)
    {
        Panel sheet = new Panel();
        UiColours.Paint(sheet, Panel.BackgroundProperty, UiColours.PanelBrush);
        sheet.Children.Add(new WindLines { ClipToBounds = true });
        sheet.Children.Add(words);
        return new Border
        {
            Margin = new Thickness(TableEdge),
            BoxShadow = BoxShadows.Parse("0 4 16 2 #B0000000"),
            Child = new MapFrame { Child = sheet },
        };
    }

    /// <summary>The 32 lines of the winds, leaving from the middle of the icon.</summary>
    private sealed class WindLines : Control
    {
        private const int Winds = 32;

        /// <summary>Draws the lines; the 8 main winds are stronger than the others.</summary>
        /// <param name="context">Where to draw.</param>
        public override void Render(DrawingContext context)
        {
            Point middle = new Point(Bounds.Width / 2, Bounds.Height * 0.4);
            double farthest = Bounds.Width + Bounds.Height;  // further than any corner
            IBrush ink = UiColours.BrushOf(this, UiColours.CardLineBrush);
            for (int i = 0; i < Winds; i++)
            {
                double angle = 2 * Math.PI * i / Winds;
                Point end = middle + new Vector(Math.Cos(angle) * farthest, Math.Sin(angle) * farthest);
                using (context.PushOpacity(i % 4 == 0 ? 0.4 : 0.18))
                {
                    context.DrawLine(new Pen(ink, 1), middle, end);
                }
            }
        }
    }
}
