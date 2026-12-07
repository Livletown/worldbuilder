// RelationKind.cs
//
// WHAT: one KIND of relation between states (format 1.19, the project
// owner's characters-and-states spec 2.5), such as "Alliance", "War" or
// "Personal union". The user creates the kinds (there are no presets,
// like the kinds of link between states); each has a name and a colour.
// Both the relations between two states (StateRelation.cs) and the leagues
// (League.cs) name their kind by ID.
//
// WHY A COLOUR ON THE KIND: the spec's map mode colours a chosen state's
// partners "by relation kind": every ally in the alliance colour, every
// enemy in the war colour.
//
// It is a "record": two kinds with the same content count as equal.

using System;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Characters;

/// <summary>
/// A kind of relation between states (see the file header).
/// Example: <c>new RelationKind("rk-1", "Alliance", new MapColour(30, 136, 229))</c>.
/// </summary>
public sealed record RelationKind
{
    /// <summary>Creates a kind.</summary>
    /// <param name="id">A unique ID, for example from StableIds.NewRelationKindId ("rk-...").</param>
    /// <param name="name">Its name, such as "Alliance" (may be empty; lists then show "(no name)").</param>
    /// <param name="colour">Its colour on the relations map mode.</param>
    /// <exception cref="ArgumentException">When the ID is empty.</exception>
    public RelationKind(string id, string name, MapColour colour)
    {
        ArgumentException.ThrowIfNullOrEmpty(id);
        ArgumentNullException.ThrowIfNull(name);
        Id = id;
        Name = name;
        Colour = colour;
    }

    /// <summary>The kind's unique ID ("rk-...").</summary>
    public string Id { get; }

    /// <summary>Its name, such as "Alliance".</summary>
    public string Name { get; init; }

    /// <summary>Its colour on the relations map mode.</summary>
    public MapColour Colour { get; init; }

    /// <summary>Fields written by a newer app version, kept unchanged.</summary>
    public ExtraFields Extras { get; init; } = ExtraFields.None;

    /// <summary>The name for lists: the name, or "(no name)" when it is empty.</summary>
    public string ShownName
    {
        get { return Name.Length > 0 ? Name : "(no name)"; }
    }
}
