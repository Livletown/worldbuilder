// IPeopleMaker.cs (subset 3.3 Interface)
//
// WHAT: one way of generating people, as the window "Generate people"
// (GeneratePeopleWindow.cs) sees it. There are five:
//   A throne  ThroneMakerPart     rulers between two years, with events
//   Houses    HousesMakerPart     a tree of houses the user defines
//             FamiliesMakerPart   families married at random
//   People    KinMakerPart        the family around people
//             FamiliesMakerPart   their descendants
//   Two people  LinkMakerPart     the ways to link them (a wedding, a common ancestor...)
//
// WHO DOES WHAT: the window has what they share (how people live, their
// names, the seed, "Keep"); a maker has its own choices and its own picture.
//
// WHY THE WORK IS GIVEN AS A FUNCTION (PeopleWork): the window runs it beside
// the app (Task.Run), so that typing never waits for it. It must therefore only
// read what is never changed in place: the map's characters, the numbers read from the boxes.

using System;
using System.Collections.Generic;
using System.Threading;
using Avalonia.Controls;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;

namespace Worldbuilder.Presentation.Interface;

/// <summary>What is asked before "Keep" adds what was made.</summary>
/// <param name="Title">The title of the small window.</param>
/// <param name="Text">The question.</param>
/// <param name="Yes">The button that keeps it.</param>
internal sealed record KeepQuestion(string Title, string Text, string Yes);

/// <summary>What a maker made; nothing is added to the map yet.</summary>
/// <param name="Additions">Everything to add.</param>
/// <param name="Preview">The map's characters with all of it added.</param>
internal abstract record PeopleMade(BookAdditions Additions, CharacterBook Preview)
{
    /// <summary>The person to show once it is kept, or null for the first one made.</summary>
    public string? FirstPersonId { get; init; }

    /// <summary>What to ask before it is kept, or null.</summary>
    public KeepQuestion? Question { get; init; }
}

/// <summary>Makes the people, given a way to stop. Called beside the app (see the file header).</summary>
/// <param name="stop">Stops the work when its result is no longer wanted.</param>
/// <returns>The people.</returns>
internal delegate PeopleMade PeopleWork(CancellationToken stop);

/// <summary>The choices shared by every maker, as read from the window.</summary>
/// <param name="Numbers">How people live.</param>
/// <param name="HouseLabel">The word in front of the names of new dynasties.</param>
/// <param name="Spouses">Where husbands and wives come from.</param>
internal sealed record SharedChoices(LineageSettings Numbers, string HouseLabel, SpouseChoices Spouses);

/// <summary>One way of generating people (see the file header).</summary>
internal interface IPeopleMaker
{
    /// <summary>The user chose something that no box tells of, such as a person in another window.</summary>
    event EventHandler? Changed;

    /// <summary>The choices: one part of the window for each name, in order.</summary>
    IReadOnlyList<(string Name, Control[] Content)> Parts { get; }

    /// <summary>The picture of what was made.</summary>
    Control Preview { get; }

    /// <summary>The name of the step, shown by Undo.</summary>
    string StepName { get; }

    /// <summary>Reads the choices, and says beside them what is impossible.</summary>
    /// <param name="shared">The choices shared by every maker.</param>
    /// <param name="seed">The seed.</param>
    /// <param name="problem">Why nothing can be made, or null.</param>
    /// <returns>The work to do, or null with a problem.</returns>
    PeopleWork? Read(SharedChoices shared, long seed, out string? problem);

    /// <summary>Shows what was made.</summary>
    /// <param name="made">What this maker's work gave.</param>
    /// <returns>A sentence for the bottom of the window, or "".</returns>
    string Show(PeopleMade made);

    /// <summary>Called when the maker is shown again, or when the map changed: reads again what comes from the map.</summary>
    void Follow();

    /// <summary>Remembers the choices for the next time the window opens on this map.</summary>
    /// <param name="kept">True when what was made was added to the map.</param>
    void Remember(bool kept);
}
