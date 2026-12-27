// Handovers.cs
//
// WHAT: finds the successions that are written on the map: each time somebody
// left an office and somebody else, or the same person later, took it.
//
// AN OFFICE OF ONE SEAT: whoever left it is followed by the next one who came,
// at once or after a time without anybody. The last holder has no successor
// yet, so there is nothing to judge.
//
// CO-RULERS (a head of state of several seats): each newcomer follows the last
// one who left before they came. A co-ruler who stays takes nobody's seat: when
// one of two kings dies and the other reigns on alone, that is no succession.
//
// WHEN SOMEONE COMES: at the first year written, and never before their birth. A
// holding without a first year therefore begins at the birth (as in SeatCheck.cs).
//
// LEFT OUT: a reign of 0 years; someone who goes on in the same office at once
// with another holding.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;

namespace Worldbuilder.Model.SuccessionRisks;

/// <summary>Somebody left an office, and somebody took it.</summary>
/// <param name="Seat">Who left it, and when.</param>
/// <param name="Taker">Who took it.</param>
/// <param name="At">When they came.</param>
internal sealed record Handover(Vacancy Seat, Character Taker, double At);

/// <summary>Finds the successions of an office (see the file header).</summary>
internal static class Handovers
{
    // One time in office, with its real limits. Leaves is infinite for someone who never left.
    private sealed record Reign(Character Holder, double Comes, double Leaves);

    /// <summary>The successions of one office, in the order of time.</summary>
    /// <param name="book">The characters and holdings.</param>
    /// <param name="office">The office.</param>
    /// <returns>A new list.</returns>
    public static List<Handover> Of(CharacterBook book, StateFunction office)
    {
        List<Reign> reigns = ReignsOf(book, office.Id);
        return office.Seats == 1 ? OneAfterTheOther(office.Id, reigns) : AmongCoRulers(office.Id, reigns);
    }

    /// <summary>The number at which somebody really comes to office (see the file header).</summary>
    /// <param name="book">The characters.</param>
    /// <param name="holding">The holding.</param>
    /// <returns>The number; minus infinity when neither a first year nor a birth is known.</returns>
    public static double ComesAt(CharacterBook book, Holding holding)
    {
        double birth = book.Find(holding.CharacterId)?.Birth.Number ?? double.NegativeInfinity;
        return Math.Max(holding.Start ?? double.NegativeInfinity, birth);
    }

    // The reigns in the order of time. Two holdings of one person that touch or overlap are one reign.
    private static List<Reign> ReignsOf(CharacterBook book, string officeId)
    {
        List<Reign> reigns = new List<Reign>();
        foreach (Holding holding in book.HoldingsOf(officeId))
        {
            Character? holder = book.Find(holding.CharacterId);
            if (holder == null)
            {
                continue;
            }

            double comes = ComesAt(book, holding);
            double leaves = holding.LastNumber(holder) ?? double.PositiveInfinity;
            if (comes < leaves)
            {
                reigns.Add(new Reign(holder, comes, leaves));
            }
        }

        reigns = BloodLine.StableSort(reigns, (a, b) => a.Comes.CompareTo(b.Comes));
        List<Reign> joined = new List<Reign>();
        foreach (Reign reign in reigns)
        {
            int before = joined.FindLastIndex(known => known.Holder.Id == reign.Holder.Id);
            if (before >= 0 && joined[before].Leaves >= reign.Comes)
            {
                joined[before] = joined[before] with { Leaves = Math.Max(joined[before].Leaves, reign.Leaves) };
            }
            else
            {
                joined.Add(reign);
            }
        }

        return joined;
    }

    private static List<Handover> OneAfterTheOther(string officeId, List<Reign> reigns)
    {
        List<Handover> found = new List<Handover>();
        for (int i = 1; i < reigns.Count; i++)
        {
            Reign next = reigns[i];
            if (double.IsNegativeInfinity(next.Comes))
            {
                continue;  // nothing says when they came
            }

            // The one who was there last. The dates may overlap by mistake, or a
            // last year be unknown: the seat was free, at the latest, when the next one came.
            Reign left = reigns[0];
            for (int k = 1; k < i; k++)
            {
                if (Math.Min(reigns[k].Leaves, next.Comes) >= Math.Min(left.Leaves, next.Comes))
                {
                    left = reigns[k];  // ">=": of two who fit, the one who came later
                }
            }

            found.Add(new Handover(new Vacancy(officeId, left.Holder, Math.Min(left.Leaves, next.Comes)), next.Holder, next.Comes));
        }

        return found;
    }

    private static List<Handover> AmongCoRulers(string officeId, List<Reign> reigns)
    {
        List<Reign> waiting = new List<Reign>(reigns);  // those whom nobody has followed yet
        List<Handover> found = new List<Handover>();
        foreach (Reign next in reigns)
        {
            Reign? left = null;
            foreach (Reign one in waiting)
            {
                if (one.Leaves <= next.Comes && (left == null || one.Leaves > left.Leaves))
                {
                    left = one;
                }
            }

            if (left != null)
            {
                waiting.Remove(left);
                found.Add(new Handover(new Vacancy(officeId, left.Holder, left.Leaves), next.Holder, next.Comes));
            }
        }

        return found;
    }
}
