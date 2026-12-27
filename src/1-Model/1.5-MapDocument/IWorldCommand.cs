// IWorldCommand.cs
//
// WHAT: what a command looks like that changes the history of the provinces
// (subset 1.4), the characters (1.9) AND the timeline (1.12) in one step. Its one
// example so far: putting the results of elections on the map (subset 1.20).
//
// WHY ONE MORE KIND OF COMMAND: the user presses one button and expects ONE undo
// step: Ctrl+Z takes the elected people, the events and the colours back together.

using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Chronicle;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Model.MapDocument;

/// <summary>The parts of the map such a command may change.</summary>
/// <param name="History">The attributes of the provinces, at every date.</param>
/// <param name="Characters">The people, states' offices and states' values.</param>
/// <param name="Timeline">The periods and events.</param>
public sealed record WorldParts(TimedAttributes History, CharacterBook Characters, TimelineBook Timeline);

/// <summary>A command on the provinces, the characters and the timeline together (see the file header).</summary>
public interface IWorldCommand
{
    /// <summary>What is done, for the undo list.</summary>
    string Name { get; }

    /// <summary>Works out the parts after the command; the ones given are never changed.</summary>
    /// <param name="before">The parts as they are.</param>
    /// <returns>The parts as they become; the same objects where nothing changes.</returns>
    WorldParts Apply(WorldParts before);
}
