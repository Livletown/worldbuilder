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
// NOTHING NEW: when the one who left held both offices, and the same person takes
// both after them, the two pass on together: nobody added an office to their own.
//
// AT THE SAME TIME: dates are often whole years. Someone who takes two offices in the
// same year, after two different people, is found: which came first is not known.
//
// WHEN YEARS ARE MISSING: the times in office are those of Handovers.cs, like for the
// succession itself.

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
        double free = succession.Seat.At;
        List<Handovers.Reign> reigns = Handovers.ReignsOf(book, office.Id);
        foreach (Handovers.Reign reign in reigns)
        {
            if (reign.Holder.Id != succession.Taker.Id || reign.Comes > at || LeavesOf(reign, office, reigns) <= at)
            {
                continue;
            }

            // The one who left held both, and the same person took both after them.
            string before = succession.Seat.Before.Id;
            bool passedOnTogether = reign.Comes >= free
                && reigns.Exists(one => one.Holder.Id == before && one.Comes < free && LeavesOf(one, office, reigns) >= free);
            return passedOnTogether ? null : reign;
        }

        return null;
    }

    // No last year and no death, in an office of one seat: they left when the next one came.
    private static double LeavesOf(Handovers.Reign reign, StateFunction office, List<Handovers.Reign> reigns)
    {
        if (office.Seats != 1 || !double.IsPositiveInfinity(reign.Leaves))
        {
            return reign.Leaves;
        }

        Handovers.Reign? next = reigns.Find(one => one.Comes > reign.Comes);  // they are in the order of time
        return next == null ? reign.Leaves : next.Comes;
    }

    private static SuccessionWarning Describe(string name, StateFunction office, PoliticalState state, bool atTheSameTime)
    {
        if (office.IsHeadOfState)
        {
            return new SuccessionWarning(WarningKind.AlreadyRuler,
                atTheSameTime ? name + " came to rule " + state.Name + " at the same time." : name + " already ruled " + state.Name + ".");
        }

        return new SuccessionWarning(WarningKind.AlreadyInOffice,
            name + (atTheSameTime ? " became " + office.ShownName + " in " + state.Name + " at the same time." : " was already " + office.ShownName + " in " + state.Name + "."));
    }
}
