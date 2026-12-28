// SocietyCommands.cs
//
// WHAT: the commands of the election simulator: put a country (new, or changed
// in any way), put several at once (parties of several countries are changed
// together in the Parties window), and remove one.
//
// WHY SO FEW: a country is one small object that never changes in place
// (subset 1.18). Every edit of the window makes a changed copy with
// SocietyEditing, and puts it back whole under a name that says what the edit
// was. One command for each of the forty possible edits would only repeat this.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Model.MapDocument;

/// <summary>Puts a new or changed country in the election simulator.</summary>
public sealed class PutSocietyCommand : ISocietyCommand
{
    private readonly Society society;

    /// <summary>Prepares the command.</summary>
    /// <param name="name">What was done, for the undo list. Example: "Add party".</param>
    /// <param name="society">The country as it must be now; it replaces the one with its ID.</param>
    public PutSocietyCommand(string name, Society society)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(society);
        Name = name;
        this.society = society;
    }

    /// <inheritdoc/>
    public string Name { get; }

    /// <inheritdoc/>
    public SocietyBook Apply(SocietyBook societies)
    {
        ArgumentNullException.ThrowIfNull(societies);
        // A window puts the very same object when nothing was edited.
        return ReferenceEquals(societies.Find(society.Id), society) ? societies : societies.With(society);
    }
}

/// <summary>Removes a country from the election simulator. What it already put on the map stays.</summary>
public sealed class RemoveSocietyCommand : ISocietyCommand
{
    private readonly string societyId;

    /// <summary>Prepares the command.</summary>
    /// <param name="societyId">The ID of the country.</param>
    public RemoveSocietyCommand(string societyId)
    {
        ArgumentException.ThrowIfNullOrEmpty(societyId);
        this.societyId = societyId;
    }

    /// <inheritdoc/>
    public string Name
    {
        get { return "Remove country"; }
    }

    /// <inheritdoc/>
    public SocietyBook Apply(SocietyBook societies)
    {
        ArgumentNullException.ThrowIfNull(societies);
        return societies.Find(societyId) == null ? societies : societies.Without(societyId);
    }
}

/// <summary>Changes several countries at once, or adds them: parties pasted, tagged or removed in more than one.</summary>
public sealed class PutSocietiesCommand : ISocietyCommand
{
    private readonly List<Society> changed;

    /// <summary>Prepares the command.</summary>
    /// <param name="name">What was done, for the undo list. Example: "Remove 3 parties".</param>
    /// <param name="changed">The countries as they must be now (the list is copied).</param>
    public PutSocietiesCommand(string name, IEnumerable<Society> changed)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Name = name;
        this.changed = new List<Society>(changed);
    }

    /// <inheritdoc/>
    public string Name { get; }

    /// <inheritdoc/>
    public SocietyBook Apply(SocietyBook societies)
    {
        ArgumentNullException.ThrowIfNull(societies);
        foreach (Society society in changed)
        {
            if (!ReferenceEquals(societies.Find(society.Id), society))
            {
                societies = societies.With(society);
            }
        }

        return societies;
    }
}
