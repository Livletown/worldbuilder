// RiverMaker.cs
//
// WHAT: makes a new river from a stroke of the River tool (step 7b): with a
// terrain style (for example "river", which meanders), the stroke becomes
// the guide and the style generates the final line; without one, the
// stroke is the line.
//
// WHY: as for borders (DrawLineCommand.cs), a generated line that crosses
// itself is no use: the roughness is halved and the line generated again
// (3 times), then the stroke is kept as drawn. The recipe records the
// roughness really used, so the same line can be made again.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Model.MapDocument;

/// <summary>Makes a river from a stroke (see the file header).</summary>
public static class RiverMaker
{
    /// <summary>Makes the river (it is not on the map yet: add it with an <see cref="AddRiverCommand"/>).</summary>
    /// <param name="id">The new river's ID.</param>
    /// <param name="name">Its name.</param>
    /// <param name="stroke">The stroke, at least 2 positions, in map units.</param>
    /// <param name="style">A terrain style for the line, or null to keep the stroke exactly.</param>
    /// <param name="effects">The river's effects.</param>
    /// <returns>The river.</returns>
    public static River Make(string id, string name, IReadOnlyList<Position> stroke, BorderStyleChoice? style, RiverEffects effects)
    {
        ArgumentNullException.ThrowIfNull(stroke);
        if (style == null)
        {
            return new River(id, name, stroke, null, effects);
        }

        double roughness = style.Roughness;
        for (int attempt = 0; attempt < 4 && roughness > 0; attempt++)
        {
            List<Position> line = style.Style.Generate(stroke, roughness, style.Seed);
            if (CrossingFinder.FindSelfCrossings(line).Count == 0)
            {
                BorderRecipe recipe = new BorderRecipe(id, stroke, style.Style.Name, style.Style.Version, roughness, style.Seed);
                return new River(id, name, line, recipe, effects);
            }

            roughness = attempt < 2 ? roughness / 2 : 0;
        }

        return new River(id, name, stroke, null, effects);
    }
}
