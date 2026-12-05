// FeaturePicker.cs
//
// WHAT: finds the river or the city nearest to a position (step 7b), within
// a distance, so a click can pick it.
//
// WHY: the River tool and the City tool both pick features by clicking.
// Rivers and cities are few (hundreds at most), so checking each one costs
// nothing noticeable [inferred].

using System;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Presentation.EditingTools;

/// <summary>Finds rivers and cities near a position (see the file header).</summary>
public static class FeaturePicker
{
    /// <summary>The river nearest to a position, if within the distance.</summary>
    /// <param name="features">The rivers and cities.</param>
    /// <param name="where">The position, in map units.</param>
    /// <param name="distance">The largest distance, in map units.</param>
    /// <returns>The river's ID, or null.</returns>
    public static string? NearestRiver(MapFeatures features, Position where, double distance)
    {
        ArgumentNullException.ThrowIfNull(features);
        string? best = null;
        double bestDistance = distance;
        foreach (River river in features.Rivers)
        {
            double away = SegmentMath.DistanceToLine(where, river.Line);
            if (away <= bestDistance)
            {
                bestDistance = away;
                best = river.Id;
            }
        }

        return best;
    }

    /// <summary>The city nearest to a position, if within the distance.</summary>
    /// <param name="features">The rivers and cities.</param>
    /// <param name="where">The position, in map units.</param>
    /// <param name="distance">The largest distance, in map units.</param>
    /// <returns>The city's ID, or null.</returns>
    public static string? NearestCity(MapFeatures features, Position where, double distance)
    {
        ArgumentNullException.ThrowIfNull(features);
        string? best = null;
        double bestDistance = distance;
        foreach (City city in features.Cities)
        {
            double away = SegmentMath.Distance(where, city.Position);
            if (away <= bestDistance)
            {
                bestDistance = away;
                best = city.Id;
            }
        }

        return best;
    }
}
