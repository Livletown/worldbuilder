// CreateOfficesCommand.cs
//
// WHAT: puts a country in the election simulator and, in the same undo step, adds
// to its state the offices that some of its elections do not have yet.
//
// WHY ONE STEP: the user presses one button ("Create the office"). With two steps,
// Ctrl+Z would leave an office that nothing elects, or an election without one.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Model.MapElections;

/// <summary>Makes the offices of elections (see the file header).</summary>
public sealed class CreateOfficesCommand : IWorldCommand
{
    private readonly Society society;
    private readonly HashSet<string> electionIds;

    /// <summary>Prepares the command.</summary>
    /// <param name="name">What is done, for the undo list. Example: "Create office".</param>
    /// <param name="society">The country as it must be, except for the offices; without a state, no office is made.</param>
    /// <param name="electionIds">Its elections that need an office; those that have one are left as they are.</param>
    public CreateOfficesCommand(string name, Society society, IEnumerable<string> electionIds)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(society);
        ArgumentNullException.ThrowIfNull(electionIds);
        Name = name;
        this.society = society;
        this.electionIds = new HashSet<string>(electionIds, StringComparer.Ordinal);
    }

    /// <inheritdoc/>
    public string Name { get; }

    /// <inheritdoc/>
    public WorldParts Apply(WorldParts before)
    {
        ArgumentNullException.ThrowIfNull(before);
        CharacterBook characters = before.Characters;
        Society changed = society;
        foreach (OfficeElection election in society.Elections)
        {
            if (society.StateId == null || !electionIds.Contains(election.Id) || characters.FindFunction(election.OfficeId) != null)
            {
                continue;
            }

            int seats = election.Laws[^1].Seats;

            // Who is elected alone in a state without a ruler rules it, as the first office of a state does in World > States...
            bool rules = seats == 1 && characters.HeadOf(society.StateId) == null;
            StateFunction office = new StateFunction(StableIds.NewFunctionId(), society.StateId, election.Name) { Seats = seats, IsHeadOfState = rules };
            characters = characters.WithFunction(office);
            changed = SocietyEditing.WithElection(changed, election with { OfficeId = office.Id });
        }

        return before with { Characters = characters, Elections = before.Elections.With(changed) };
    }
}
