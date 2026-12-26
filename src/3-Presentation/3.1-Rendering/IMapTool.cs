// IMapTool.cs
//
// WHAT: what MapView expects from an editing tool (the pen, the selection
// tool...): it receives the left mouse button's presses, moves and
// releases, and may draw on top of the map (a stroke being drawn, a snap
// marker, the selection).
//
// WHY HERE, IN 3.1: the tools themselves live in 3.2 Editing tools, which
// may use 3.1 but not the other way round. So 3.1 only says what a tool
// looks like (this interface) and MapView talks to "some tool" without
// knowing which. Positions are in screen pixels inside the map view; the
// tool converts them to map units with the viewport.

using Avalonia.Media;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Presentation.Rendering;

/// <summary>An editing tool plugged into a <see cref="MapView"/> (see the file header).</summary>
public interface IMapTool
{
    /// <summary>
    /// True (what every tool gets unless it says otherwise) when the province
    /// under the cursor is outlined; a tool that does not act on provinces
    /// answers false.
    /// </summary>
    bool OutlinesProvince
    {
        get { return true; }
    }

    /// <summary>The left button was pressed over the map.</summary>
    /// <param name="screen">Where, in pixels inside the map view.</param>
    /// <param name="extend">True when Shift (or Ctrl/Cmd) was held, for example to add to a selection.</param>
    void Pressed(Position screen, bool extend);

    /// <summary>The cursor moved over the map.</summary>
    /// <param name="screen">Where, in pixels inside the map view.</param>
    /// <param name="buttonDown">True while the left button is held (dragging).</param>
    void Moved(Position screen, bool buttonDown);

    /// <summary>The left button was released.</summary>
    /// <param name="screen">Where, in pixels inside the map view.</param>
    void Released(Position screen);

    /// <summary>Stops whatever the tool was doing, without changing the map (Escape key, tool switched).</summary>
    void Cancel();

    /// <summary>Draws the tool's marks on top of the map. Called after every redraw of the top sheet.</summary>
    /// <param name="context">Where to draw, in screen pixels (no map transform applied).</param>
    /// <param name="viewport">The current pan and zoom, to place map positions on screen.</param>
    void PaintOverlay(DrawingContext context, Viewport viewport);
}
