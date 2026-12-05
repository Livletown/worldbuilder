// TerrainStyle.cs
//
// WHAT: what every terrain style has in common: a name, a version, and the
// steps that turn a guide into a final line. Each style (fjord coast,
// mountain, ...) only writes its own "Shape" step.
//
// WHY: design document section 4. Shared steps, written once here:
//  1. roughness 0 means "follow the guide exactly";
//  2. the style shapes the line (Shape, written by each style);
//  3. both ends are put back exactly on the guide's ends, so the border
//     still meets its neighbours at the same junctions;
//  4. self-crossings are repaired (CrossingRepair);
//  5. positions that add nothing visible are dropped (LineSimplifier, 1.1),
//     keeping files and drawing light.
//
// A released style never changes (design document section 4): to improve
// one, add a new class with the same Name and a higher Version, and keep
// the old class, so old recipes still rebuild the same lines.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.TerrainStyles;

/// <summary>
/// Base of every terrain style. Example:
/// <c>StyleRegistry.Find("mountain", 1)!.Generate(guide, 0.5, 42)</c>.
/// </summary>
public abstract class TerrainStyle
{
    // Simplification tolerance as a part of the guide's length: 1/10,000 of
    // a 100 km border is 10 m, far below anything visible on the map.
    private const double SimplifyFraction = 0.0001;

    /// <summary>The name stored in files, for example "fjord-coast". Never changes.</summary>
    public abstract string Name { get; }

    /// <summary>The recipe version (1 or more). A released version never changes its lines.</summary>
    public abstract int Version { get; }

    /// <summary>A name to show to people, for example "Fjord coast".</summary>
    public abstract string DisplayName { get; }

    /// <summary>
    /// Generates the final line of a border.
    /// </summary>
    /// <param name="guide">The rough line, at least 2 positions. Its ends are kept exactly.</param>
    /// <param name="roughness">From 0 (the guide itself) to 1 (as rough as the style allows); 0.5 is typical.</param>
    /// <param name="seed">Any number; the same seed always gives the same line.</param>
    /// <returns>The final line, from the guide's first to its last position, never crossing itself.</returns>
    /// <exception cref="ArgumentException">Fewer than 2 positions, or a roughness outside 0 to 1.</exception>
    public List<Position> Generate(IReadOnlyList<Position> guide, double roughness, int seed)
    {
        ArgumentNullException.ThrowIfNull(guide);
        if (guide.Count < 2)
        {
            throw new ArgumentException("A guide needs at least 2 positions.", nameof(guide));
        }

        if (!(roughness >= BorderRecipe.MinimumRoughness && roughness <= BorderRecipe.MaximumRoughness))
        {
            throw new ArgumentException("The roughness must be from 0 to 1.", nameof(roughness));
        }

        if (roughness == 0 || LengthOf(guide) == 0)
        {
            return new List<Position>(guide);
        }

        GuideFrame frame = new GuideFrame(guide, SampleCount);

        // Roughness 0.5 is the "typical" look tuned against real references,
        // so the styles work with a strength of 1 there (2 at roughness 1).
        // If the line cannot be repaired (very tight bends in the guide),
        // try again calmer (60 %, 30 %, then 12 % of the strength); the
        // last resort is the guide itself.
        double strength = roughness * 2;
        for (int attempt = 0; attempt < 4; attempt++)
        {
            ShapedLine shaped = Shape(frame, strength, seed);
            shaped.Points[0] = guide[0];
            shaped.Points[shaped.Count - 1] = guide[guide.Count - 1];
            List<Position>? repaired = CrossingRepair.Repair(shaped, frame);
            if (repaired != null)
            {
                // Simplifying can, rarely, make two close parts touch:
                // then the full line is kept.
                List<Position> simple = LineSimplifier.Simplify(repaired, frame.Length * SimplifyFraction);
                return CrossingFinder.FindSelfCrossings(simple).Count == 0 ? simple : repaired;
            }

            strength *= attempt == 0 ? 0.6 : (attempt == 1 ? 0.5 : 0.4);
        }

        return new List<Position>(guide);
    }

    /// <summary>How many equal steps the guide is cut into before shaping (more steps, finer detail).</summary>
    protected abstract int SampleCount { get; }

    /// <summary>
    /// The style's own work: builds the line from the guide frame.
    /// </summary>
    /// <param name="frame">The guide as a ruler (see <see cref="GuideFrame"/>).</param>
    /// <param name="strength">Roughness times 2: 1 is the typical look, 0 to 2.</param>
    /// <param name="seed">The recipe's seed.</param>
    /// <returns>The shaped line, with an anchor for every position.</returns>
    protected abstract ShapedLine Shape(GuideFrame frame, double strength, int seed);

    private static double LengthOf(IReadOnlyList<Position> line)
    {
        double length = 0;
        for (int i = 1; i < line.Count; i++)
        {
            length += SegmentMath.Distance(line[i - 1], line[i]);
        }

        return length;
    }
}
