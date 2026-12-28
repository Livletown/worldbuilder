// ModelOffices.cs
//
// WHAT: which office of the country an office of a model can become: one of its state
// that nobody elects yet, one that has elections already (their law then changes), or
// a new one. It also makes the first choice.
//
// WHY THE FIRST CHOICE NEVER CHANGES A LAW: the user made it. They can still choose it.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.MapElections;

namespace Worldbuilder.Model.HistoricalElections;

/// <summary>What an office of a model becomes.</summary>
/// <param name="Name">The name of the office, or of the new one.</param>
/// <param name="Seats">Its seats on the map; 0 for a new one, or for one that is not on the map.</param>
public sealed record OfficeTarget(string Name, int Seats)
{
    /// <summary>The election whose law changes, or null.</summary>
    public string? ElectionId { get; init; }

    /// <summary>The office of the map that gets its first election, or null.</summary>
    public string? OfficeId { get; init; }

    /// <summary>True for an office that does not exist yet.</summary>
    public bool IsNew
    {
        get { return ElectionId == null && OfficeId == null; }
    }
}

/// <summary>Finds offices for a model (see the file header).</summary>
public static class ModelOffices
{
    /// <summary>What an office of a model can become.</summary>
    /// <param name="office">The office of the model.</param>
    /// <param name="society">The country.</param>
    /// <param name="book">The offices of the map.</param>
    /// <returns>The offices without elections, the new one, then the offices with elections.</returns>
    public static List<OfficeTarget> Targets(ModelOffice office, Society society, CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(office);
        ArgumentNullException.ThrowIfNull(society);
        ArgumentNullException.ThrowIfNull(book);
        List<OfficeTarget> targets = new List<OfficeTarget>();
        List<StateFunction> free = society.StateId == null ? new List<StateFunction>() : LinkedOffices.FreeOffices(society, book, society.StateId);
        foreach (StateFunction one in free)
        {
            if (Fits(office, one.Seats))
            {
                targets.Add(new OfficeTarget(one.ShownName, one.Seats) { OfficeId = one.Id });
            }
        }

        targets.Add(new OfficeTarget(office.Name, 0));
        foreach (OfficeElection election in society.Elections)
        {
            StateFunction? linked = book.FindFunction(election.OfficeId);
            if (Fits(office, linked?.Seats ?? election.Laws[^1].Seats))
            {
                targets.Add(new OfficeTarget(linked?.ShownName ?? election.Name, linked?.Seats ?? 0) { ElectionId = election.Id });
            }
        }

        return targets;
    }

    /// <summary>The first choice: a free office with the same name, else a free one that is usually elected, else a new one.</summary>
    /// <param name="office">The office of the model.</param>
    /// <param name="targets">What it can become.</param>
    /// <param name="book">The offices of the map.</param>
    /// <param name="taken">The IDs of the offices already chosen for the other offices of the model.</param>
    /// <returns>The place of the choice in the list.</returns>
    public static int FirstChoice(ModelOffice office, List<OfficeTarget> targets, CharacterBook book, ICollection<string> taken)
    {
        ArgumentNullException.ThrowIfNull(office);
        ArgumentNullException.ThrowIfNull(targets);
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(taken);
        int found = targets.FindIndex(one => one.OfficeId != null && !taken.Contains(one.OfficeId) && string.Equals(one.Name, office.Name, StringComparison.OrdinalIgnoreCase));
        if (found < 0)
        {
            found = targets.FindIndex(one => one.OfficeId != null && !taken.Contains(one.OfficeId) && LinkedOffices.IsUsuallyElected(book.FindFunction(one.OfficeId)!));
        }

        return found >= 0 ? found : targets.FindIndex(one => one.IsNew);
    }

    // One person is not a council; only a drawing by lot can give both.
    private static bool Fits(ModelOffice office, int seats)
    {
        return ElectionLaw.Fits(office.System, seats);
    }
}
