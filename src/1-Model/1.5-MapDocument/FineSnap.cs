// FineSnap.cs
//
// WHAT: the small snap distance used when a GENERATED line (a styled
// border, a river's water channel) is added to the map, and the gap such a
// line must keep from itself.
//
// WHY (step 10b, bug found in testing 0.7.0): this distance used to be the
// pen's snap distance divided by 100. The pen's snap distance is 8 screen
// pixels, so it grows when one zooms out. Zoomed out on a large map (a
// typical view of a whole continent), the generated line then had to keep
// about 1 km from itself. The fine details of "rough steps", "clean
// steps" (then called "noisy fractured" and "smooth fractured") and
// "fjords" come closer than that, so every random pattern was refused, and DrawLineCommand fell back to the line as drawn: the border
// looked smooth. Big provinces are usually drawn zoomed out, so they were
// the ones that turned smooth. The style's sizes are in map units (km),
// so the gap must be in map units too, never in screen pixels.
//
// The rule now: the pen's snap distance divided by 100 (as before), but
// never more than 0.01 map units (10 metres on a map in km, as the styles
// assume). Zoomed in, nothing changes; zoomed
// out, the generated line keeps its details.

using System;

namespace Worldbuilder.Model.MapDocument;

/// <summary>The snap distance for generated lines (see the file header).</summary>
public static class FineSnap
{
    /// <summary>The largest fine snap distance: 0.01 map units (10 metres on a map in km).</summary>
    public const double Largest = 0.01;

    // The fine snap distance is at most the pen's divided by this.
    private const double Divisor = 100;

    /// <summary>
    /// The fine snap distance for a given pen snap distance.
    /// Example: From(2.0) is 0.01 (capped), From(0.5) is 0.005.
    /// </summary>
    /// <param name="snapDistance">The pen's snap distance, in map units.</param>
    /// <returns>The smaller of snapDistance / 100 and 0.01.</returns>
    public static double From(double snapDistance)
    {
        return Math.Min(snapDistance / Divisor, Largest);
    }
}
