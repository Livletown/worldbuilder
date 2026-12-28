// JoinedParties.cs
//
// WHAT: whose supporters a party has in a year: its own, and those of the parties
// that ended by joining it. A party joins another one when it is in the list
// "Replaces" of a party that existed already and goes on.
//
// WHY WORKED OUT, and not written in the leanings of the party joined: a leaning has
// no date. Raised, it would also make the party stronger in the years before.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Elections;

/// <summary>The supporters of parties that joined others (see the file header).</summary>
public static class JoinedParties
{
    /// <summary>A party and all those that have joined it, one after another.</summary>
    /// <param name="society">The country.</param>
    /// <param name="party">The party.</param>
    /// <param name="year">The year.</param>
    /// <returns>
    /// The parties, this one first, each with the part of its supporters that came here. Example: a party that
    /// split between a new one and this one gives a half.
    /// </returns>
    public static List<(Party Party, double Part)> With(Society society, Party party, double year)
    {
        ArgumentNullException.ThrowIfNull(society);
        ArgumentNullException.ThrowIfNull(party);
        List<(Party Party, double Part)> all = new List<(Party, double)> { (party, 1) };
        foreach (string id in party.Replaces)
        {
            // It never goes round in circles: the party joined always ends later than the one that joins.
            if (society.FindParty(id) is Party old && old.Until <= year && HasJoined(old, party))
            {
                double part = 1.0 / Math.Max(1, MapParties.HeirsOf(society, id).FindAll(heir => heir.From == old.Until || HasJoined(old, heir)).Count);
                all.AddRange(With(society, old, old.Until.Value).ConvertAll(one => (one.Party, one.Part * part)));
            }
        }

        return all;
    }

    // The other one was there before the end of this one, and went on.
    private static bool HasJoined(Party old, Party other)
    {
        return old.Until != null && (other.From == null || other.From < old.Until) && (other.Until == null || other.Until > old.Until);
    }
}
