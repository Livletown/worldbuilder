// IslandToolGroups.cs
//
// WHAT: the part of the Island tool ("partial class") for several islands
// or groups placed at once (after 0.15.0, "more than one island at a
// time"): how many are placed, Ctrl+Z taking back the last one, and the
// preview drawing (every coast, a grey dot at each earlier centre, a white
// dot at the last one).
//
// WHY A SEPARATE FILE: IslandTool.cs stays under the 300-line limit.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Media;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.Islands;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.EditingTools;

/// <summary>Several island groups, and the preview (see the file header).</summary>
public sealed partial class IslandTool
{
    /// <summary>How many islands or groups are placed in the preview (the last one included).</summary>
    public int PlacedGroups
    {
        get { return centre == null ? 0 : earlier.Count + 1; }
    }

    /// <inheritdoc/>
    public string? UndoOwnStep()
    {
        if (centre == null)
        {
            return null;
        }

        if (earlier.Count == 0)
        {
            Cancel();
            return "the island preview";
        }

        // The last group goes; the one before it becomes the last again.
        (Position Centre, IslandSettings Settings) last = earlier[earlier.Count - 1];
        earlier.RemoveAt(earlier.Count - 1);
        centre = last.Centre;
        settings = last.Settings;
        dragging = false;
        Replan();
        return "the last island placed";
    }

    /// <inheritdoc/>
    public string? RedoOwnStep()
    {
        return null;
    }

    /// <inheritdoc/>
    public void ForgetRedo()
    {
        // Nothing to forget: this tool never puts an own step back.
    }

    /// <inheritdoc/>
    public void PaintOverlay(DrawingContext context, Viewport viewport)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(viewport);
        if (centre == null)
        {
            return;
        }

        Pen coast = new Pen(new SolidColorBrush(ToolSettings.StrokeColour), 2);
        foreach (List<Position> line in previewCoasts)
        {
            for (int i = 0; i + 1 < line.Count; i++)
            {
                Position a = viewport.ToScreen(line[i]);
                Position b = viewport.ToScreen(line[i + 1]);
                context.DrawLine(coast, new Point(a.X, a.Y), new Point(b.X, b.Y));
            }
        }

        foreach ((Position Centre, IslandSettings Settings) group in earlier)
        {
            Position before = viewport.ToScreen(group.Centre);
            context.DrawEllipse(Brushes.LightGray, new Pen(Brushes.Black, 1), new Point(before.X, before.Y), 3, 3);
        }

        Position at = viewport.ToScreen(centre.Value);
        context.DrawEllipse(ToolSettings.HandleBrush, new Pen(Brushes.Black, 1.5), new Point(at.X, at.Y), 4, 4);
    }
}
