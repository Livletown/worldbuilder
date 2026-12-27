// SecondOffices.cs
//
// WHAT: finds who already held an office in one state when they took an office in
// another one, for example a Duke of Normandy who becomes King of England (0.89.0:
// the project owner's main use of "Succession risks").
//
// DIFFERENT STATES, NOT REALMS: unlike in ForeignTies.cs, a state and its vassal or
// overlord count as two. A duke who inherits the crown above him is found too. Two
// offices of the same state are left out (the project owner's choice).
//
// NOTHING NEW: when the one who left held both offices to the end, and the same person
// follows them in both within a year, the two pass on together: nobody added an office
// to their own. Someone who waited longer for the second one is found.
//
// AT THE SAME TIME: dates are often whole years. Someone who takes two offices in the
// same year, after two different people, is found: which came first is not known.
//
// WHEN YEARS ARE MISSING OR OVERLAP: as in Handovers.cs. In an office of one seat,
// whoever holds it has left, at the latest, when the next one comes.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Model.SuccessionRisks;

/// <summary>Finds the offices that somebody already held in other states (see the file header).</summary>
internal static class SecondOffices
{
    /// <summary>What whoever took the office already held in other states.</summary>
    /// <param name="book">The characters, offices and holdings.</param>
    /// <param name="realms">The states.</param>
    /// <param name="succession">The succession.</param>
    /// <returns>A new list, one line per office, the thrones first.</returns>
    public static List<SuccessionWarning> Of(CharacterBook book, Realms realms, Succession succession)
    {
        List<SuccessionWarning> found = new List<SuccessionWarning>();
        HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
        string name = book.WholeNameOf(succession.Taker);
        foreach (Holding holding in book.HoldingsOfCharacter(succession.Taker.Id))
        {
            StateFunction? office = book.FindFunction(holding.FunctionId);
            PoliticalState? state = office == null ? null : realms.Find(office.StateId);
            if (office == null || state == null || state.Id == succession.State.Id || !seen.Add(office.Id))
            {
                continue;
            }

            Handovers.Reign? held = HeldThen(book, office, succession);
            if (held != null)
            {
                found.Add(Describe(name, office, state, atTheSameTime: held.Comes == succession.TakenAt));
            }
        }

        found.Sort((a, b) => a.Kind != b.Kind ? a.Kind.CompareTo(b.Kind) : string.CompareOrdinal(a.Text, b.Text));
        return found;
    }

    // The time in this other office during which the first one was taken; null when there is none, or nothing new.
    private static Handovers.Reign? HeldThen(CharacterBook book, StateFunction office, Succession succession)
    {
        double at = succession.TakenAt;
        List<Handovers.Reign> reigns = Handovers.ReignsOf(book, office.Id);
        foreach (Handovers.Reign reign in reigns)
        {
            bool isTaker = reign.Holder.Id == succession.Taker.Id;
            if (isTaker && reign.Comes <= at && LeavesOf(reign, office, reigns) > at)
            {
                return PassedOnTogether(book, office, reigns, reign, succession) ? null : reign;
            }
        }

        return null;
    }

    // Whether both offices came from the same person at once.
    // Example: Harold holds England and Normandy until he dies in 1066, and William follows him in both that year.
    private static bool PassedOnTogether(CharacterBook book, StateFunction office, List<Handovers.Reign> reigns, Handovers.Reign held, Succession succession)
    {
        if (succession.TakenAt - held.Comes > SuccessionCheck.LongestUsualGap)
        {
            return false;  // held long enough before to be their own
        }

        Character before = succession.Seat.Before;
        bool followedInBoth = Handovers.Of(book, office).Exists(one => one.Taker.Id == held.Holder.Id && one.At == held.Comes && one.Seat.Before.Id == before.Id);
        bool heldToTheEnd = reigns.Exists(one => one.Holder.Id == before.Id && one.Leaves >= succession.Seat.At);
        return followedInBoth && heldToTheEnd;
    }

    // When a time in office really ended: in an office of one seat, when the next one came at the latest.
    private static double LeavesOf(Handovers.Reign reign, StateFunction office, List<Handovers.Reign> reigns)
    {
        double leaves = reign.Leaves;
        if (office.Seats == 1)
        {
            foreach (Handovers.Reign other in reigns)
            {
                if (other.Holder.Id != reign.Holder.Id && other.Comes > reign.Comes)
                {
                    leaves = Math.Min(leaves, other.Comes);
                }
            }
        }

        return leaves;
    }

    // The sentence for the user.
    private static SuccessionWarning Describe(string name, StateFunction office, PoliticalState state, bool atTheSameTime)
    {
        if (office.IsHeadOfState)
        {
            string ruled = atTheSameTime ? " came to rule " + state.Name + " at the same time." : " already ruled " + state.Name + ".";
            return new SuccessionWarning(WarningKind.RulerElsewhere, name + ruled);
        }

        string where = office.ShownName + " in " + state.Name;
        string served = atTheSameTime ? " became " + where + " at the same time." : " was already " + where + ".";
        return new SuccessionWarning(WarningKind.OfficeElsewhere, name + served);
    }
}
