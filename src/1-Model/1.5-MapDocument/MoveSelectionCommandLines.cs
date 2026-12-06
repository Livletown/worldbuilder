// MoveSelectionCommandLines.cs
//
// WHAT: the lone-line part of MoveSelectionCommand (steps 2 and 4 of its
// file header): the selected lone lines are noted and erased BEFORE the
// provinces move, then drawn again at their new place AFTER.
//
// WHY BEFORE AND AFTER: if the moved provinces landed on a lone line that
// was still on the map, it would become one of their borders (no longer
// lone) and could not be moved any more. Erasing it first avoids that.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Model.MapDocument;

public sealed partial class MoveSelectionCommand
{
    // One lone line to draw again: its moved positions, and for a styled
    // line its moved recipe (null for a plain line).
    private sealed record MovedLine(List<Position> Line, BorderRecipe? Recipe);

    // Step 2 of the file header: notes each selected lone line's moved
    // positions (and recipe) in "movedLines", then erases the lines.
    private string? TakeLoneLines(ProvinceMap map, ShapeTransform move, List<MovedLine> movedLines)
    {
        HashSet<string> loneNow = new HashSet<string>(map.FindLoneBorderIds(), StringComparer.Ordinal);
        List<string> lines = new List<string>();
        foreach (string borderId in loneBorderIds)
        {
            if (!map.HasBorder(borderId))
            {
                continue;  // gone meanwhile (for example joined by a river taken back)
            }

            if (!loneNow.Contains(borderId))
            {
                return "A selected line is now a province border, so it cannot be moved as a lone line.";
            }

            lines.Add(borderId);
        }

        if (lines.Count == 0)
        {
            return null;
        }

        foreach (string borderId in lines)
        {
            List<Position> moved = Moved(map.FullLine(map.GetBorder(borderId)), move);
            (List<Position> Line, BorderRecipe Recipe)? styled = restyler.NewLine(map, borderId, move, 1, false);
            movedLines.Add(new MovedLine(moved, styled?.Recipe));
        }

        return map.EraseBorders(lines).RefusalReason;
    }

    // Step 4 of the file header: draws the noted lines at their new place.
    // A drawn line may be cut into pieces (by the moved provinces or by
    // another line): each piece gets its part of the recipe.
    private string? AddLoneLines(ProvinceMap map, List<MovedLine> movedLines)
    {
        List<(BorderRecipe Recipe, List<Position> Line)> styled = new List<(BorderRecipe Recipe, List<Position> Line)>();
        foreach (MovedLine moved in movedLines)
        {
            if (moved.Recipe != null)
            {
                styled.Add((moved.Recipe, moved.Line));
            }
        }

        RecipePieceIndex index = new RecipePieceIndex(styled);
        double fineSnap = FineSnap.From(snapDistance);
        foreach (MovedLine moved in movedLines)
        {
            ProvinceChanges added = map.AddLine(moved.Line, fineSnap);
            if (added.WasRefused)
            {
                return added.RefusalReason;
            }

            foreach (string borderId in added.Borders.AddedBorderIds)
            {
                BorderRecipe? recipe = index.FindEitherWay(borderId, map.FullLine(map.GetBorder(borderId)));
                if (recipe != null)
                {
                    madeRecipes.Add(recipe);
                }
            }
        }

        return null;
    }
}
