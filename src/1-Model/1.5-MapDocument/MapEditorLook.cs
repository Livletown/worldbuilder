// MapEditorLook.cs
//
// WHAT: another part of the MapEditor class ("partial class"): how names
// and borders look on the map (MapLook, subset 1.8, format 1.10): the
// names of regions on or off, their font, colours and size, and which
// borders are drawn.
//
// WHY NOT AN UNDO STEP: like the background image (MapEditorBackground.cs)
// and the "Map colours" slider, the look changes how the map is shown, not
// what is on it. Undo stays for real map changes; a look is changed back
// in its window just as easily. It still goes through this class, so the
// change is counted (the map then has unsaved changes, since the look is
// saved in the file: the project owner's choice, 6 December 2026) and
// every part of the app hears about it.

using System;
using Worldbuilder.Model.Labels;

namespace Worldbuilder.Model.MapDocument;

/// <summary>How names and borders look on a map open for editing.</summary>
public sealed partial class MapEditor
{
    /// <summary>Raised after the look changed.</summary>
    public event EventHandler? LookChanged;

    /// <summary>How names and borders look on this map (saved with it).</summary>
    public MapLook Look { get; private set; } = MapLook.Default;

    /// <summary>Changes the look (not an undo step: see the file header). Nothing happens when it is the same.</summary>
    /// <param name="look">The new look; its numbers are brought within their ranges (MapLook.Checked).</param>
    public void SetLook(MapLook look)
    {
        ArgumentNullException.ThrowIfNull(look);
        if (StopsInViewMode())
        {
            return;
        }

        MapLook safe = look.Checked();
        if (safe.SameAs(Look))
        {
            return;
        }

        Look = safe;
        ChangeCount++;
        LookChanged?.Invoke(this, EventArgs.Empty);
    }
}
