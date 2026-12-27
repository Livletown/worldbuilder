// ThroneYears.cs
//
// WHAT: the years proposed at first for an office in "Generate people": the first
// time nobody holds it. In this order: between two holders; after the last one
// who left it; before the first one; and, for an office nobody ever held, the
// two centuries before the date shown.
//
// WHY: filling a gap is what the tool is for, and years that are already taken
// would be refused (ThroneCheck.cs).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Model.ThroneHistories;

/// <summary>Proposes years for a throne (see the file header).</summary>
public static class ThroneYears
{
    /// <summary>How long a history is at first, when nothing bounds it (inferred: about eight rulers).</summary>
    public const double UsualLength = 200;

    /// <summary>The years proposed.</summary>
    /// <param name="book">The characters.</param>
    /// <param name="officeId">The office; one that is not on the map yet counts as never held.</param>
    /// <param name="shown">The number of the date shown on the map, or null.</param>
    /// <returns>The first and the last year.</returns>
    public static (double From, double Until) Propose(CharacterBook book, string officeId, double? shown)
    {
        ArgumentNullException.ThrowIfNull(book);
        List<(double Start, double? End)> reigns = ReignsOf(book, officeId);
        if (reigns.Count == 0)
        {
            double until = shown ?? UsualLength;
            return (until - UsualLength, until);
        }

        double? free = reigns[0].End;
        for (int i = 1; i < reigns.Count && free != null; i++)
        {
            if (reigns[i].Start - free >= 1)
            {
                return (free.Value, reigns[i].Start);
            }

            free = reigns[i].End == null ? null : Math.Max(free.Value, reigns[i].End!.Value);
        }

        if (free == null)
        {
            return (reigns[0].Start - UsualLength, reigns[0].Start);  // someone is still in office
        }

        return (free.Value, shown > free ? shown.Value : free.Value + UsualLength);
    }

    // The holders' years, in the order of time; those whose beginning cannot be told are left out.
    private static List<(double Start, double? End)> ReignsOf(CharacterBook book, string officeId)
    {
        List<(double Start, double? End)> reigns = new List<(double Start, double? End)>();
        foreach (Holding holding in book.HoldingsInOrder(officeId))
        {
            Character? holder = book.Find(holding.CharacterId);
            double? start = holding.Start ?? holder?.Birth.Number;
            if (holder != null && start != null)
            {
                reigns.Add((start.Value, holding.LastNumber(holder)));
            }
        }

        reigns.Sort((a, b) => a.Start.CompareTo(b.Start));
        return reigns;
    }
}
