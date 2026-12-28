// IWorldCommand.cs
//
// WHAT: what a command looks like that changes the history of the provinces
// (subset 1.4), the characters (1.9), the timeline (1.12) AND the election
// simulator (1.18) in one step. Examples: putting the results of elections on the
// map, and making the offices that elections fill (both in subset 1.20).
//
// WHY ONE MORE KIND OF COMMAND: the user presses one button and expects ONE undo
// step: Ctrl+Z takes the elected people, the events and the colours back together.

using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Chronicle;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Model.MapDocument;

/// <summary>The parts of the map such a command may change.</summary>
/// <param name="History">The attributes of the provinces, at every date.</param>
/// <param name="Characters">The people, states' offices and states' values.</param>
/// <param name="Timeline">The periods and events.</param>
/// <param name="Elections">The countries of the election simulator.</param>
public sealed record WorldParts(TimedAttributes History, CharacterBook Characters, TimelineBook Timeline, SocietyBook Elections);

/// <summary>A command on several parts of the map together (see the file header).</summary>
public interface IWorldCommand
{
    /// <summary>What is done, for the undo list.</summary>
    string Name { get; }

    /// <summary>Works out the parts after the command; the ones given are never changed.</summary>
    /// <param name="before">The parts as they are.</param>
    /// <returns>The parts as they become; the same objects where nothing changes.</returns>
    WorldParts Apply(WorldParts before);
}
