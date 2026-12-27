// LinkedOffices.cs
//
// WHAT: an election can be linked to an office of the map (World > States...).
// It then fills the seats that office has: this file reads them.
//
// WHY READ EACH TIME, not saved with the election: the number would otherwise be
// kept twice, and be wrong as soon as the office changes.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Model.ElectionsOnMap;

/// <summary>Elections and the offices of the map (see the file header).</summary>
public static class LinkedOffices
{
    /// <summary>A society whose linked elections have the seats of their offices.</summary>
    /// <param name="society">The society.</param>
    /// <param name="book">The characters and offices of the map.</param>
    /// <returns>The society to run; the same one when nothing differs.</returns>
    public static Society WithTheirSeats(Society society, CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(society);
        ArgumentNullException.ThrowIfNull(book);
        List<OfficeElection> elections = new List<OfficeElection>();
        bool changed = false;
        foreach (OfficeElection election in society.Elections)
        {
            StateFunction? office = book.FindFunction(election.OfficeId);
            List<ElectionLaw> laws = new List<ElectionLaw>();
            foreach (ElectionLaw law in election.Laws)
            {
                ElectionLaw fitted = office == null ? law : law.ForSeats(office.Seats);
                changed = changed || !ReferenceEquals(fitted, law);
                laws.Add(fitted);
            }

            elections.Add(election with { Laws = laws });
        }

        return changed ? society with { Elections = elections } : society;
    }
}
