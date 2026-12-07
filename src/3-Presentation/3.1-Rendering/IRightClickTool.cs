// IRightClickTool.cs
//
// WHAT: an extra door for an editing tool that also wants a right CLICK
// (press and release without moving). The Select tool uses it (0.34.0):
// a right click selects the whole state or group under the cursor.
//
// WHY A SEPARATE INTERFACE: most tools leave the right button to the map
// view, which drags the map with it. A tool that implements this one still
// lets a right DRAG move the map; only a right click that did not move
// (less than MapView.RightClickPixels) comes here. So moving the map with
// the right button keeps working as before, and the tools that do not care
// (the pens, the eraser) need no new code.
//
// WHY IN 3.1: as for IMapTool, the map view (3.1) must not know the tools
// (3.2), so it only knows this interface.

using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Presentation.Rendering;

/// <summary>A tool that also hears right clicks (see the file header).</summary>
public interface IRightClickTool
{
    /// <summary>The right button was pressed and released without the cursor moving.</summary>
    /// <param name="screen">Where, in pixels inside the map view.</param>
    /// <param name="extend">True when Shift (or Cmd on a Mac) was held, for example to add to a selection.</param>
    /// <param name="control">True when Ctrl was held.</param>
    void RightClicked(Position screen, bool extend, bool control);
}
