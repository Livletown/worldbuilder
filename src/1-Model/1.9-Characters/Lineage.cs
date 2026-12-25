// Lineage.cs
//
// WHAT: one lineage (spec 1.4): a dynasty or a house. The app has ONE kind
// of object for both; the user writes the word they want in Label
// ("Dynasty", "House", "Clan"...), and the app treats them all the same.
//   - Id: "ln-..." (StableIds), never changes;
//   - Name ("Capet"), Label ("Dynasty"), Colour (for the house view now,
//     for map modes such as "ruler's lineage" later), Founded (a number on
//     the history's scale plus an optional text, like a birth), Notes;
//   - FirstParentId, SecondParentId: the OLDER lineages it comes from.
//     None = a founding lineage; one = a branch ("House of Valois, branch
//     of the Capetians"); two = a house born of two lineages ("a dynasty
//     of dynasties"). Any depth: a branch may have branches of its own;
//   - Rule: which parent's lineage a newborn joins (LineageRule.cs);
//   - NameList (format 1.17): the name of a list of names in the app's
//     settings, used by the Generate buttons for its members (subset 1.10).
//   - Tags (format 1.30): short words, such as "extinct", as groups have.
//
// WHY THE PARENTS ARE TWO FIELDS, NOT A LIST: the project owner's design
// allows at most two older lineages; two fields make a third impossible.
// When there is only one, it is always in FirstParentId (the book's rules
// check this), so code never has to look at the second field first.
//
// WHY A RECORD WITH "init" PROPERTIES: like Character, a lineage is never
// changed in place (undo keeps the old one); "with" makes a changed copy.
//
// NOT HERE (inferred, easy to add): a coat of arms image. The spec marks
// it as optional; it will come with the states' flags, which need the
// same "image beside the map file" handling.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Characters;

/// <summary>
/// A dynasty or a house (see the file header).
/// Example: <c>new Lineage("ln-1", "Valois", new MapColour(30, 60, 160)) { Label = "House", FirstParentId = "ln-0" }</c>.
/// </summary>
public sealed record Lineage
{
    private readonly string name = "";
    private readonly string label = "";
    private readonly string nameList = "";
    private readonly IReadOnlyList<string> tags = TagList.None;

    /// <summary>Creates a lineage with an ID, a name and a colour; set the other fields with an initializer.</summary>
    /// <param name="id">A unique ID, for example from StableIds.NewLineageId ("ln-...").</param>
    /// <param name="name">The name, for example "Capet"; may be empty while none was chosen.</param>
    /// <param name="colour">The colour shown for the lineage.</param>
    /// <exception cref="ArgumentException">When the ID is empty.</exception>
    public Lineage(string id, string name, MapColour colour)
    {
        ArgumentException.ThrowIfNullOrEmpty(id);
        Id = id;
        Name = name;
        Colour = colour;
    }

    /// <summary>The lineage's unique ID ("ln-...").</summary>
    public string Id { get; }

    /// <summary>The name, for example "Capet" ("" when none was given).</summary>
    public string Name
    {
        get
        {
            return name;
        }

        init
        {
            ArgumentNullException.ThrowIfNull(value);
            name = value.Trim();
        }
    }

    /// <summary>The word the user calls it by, for example "Dynasty" or "House" ("" when none).</summary>
    public string Label
    {
        get
        {
            return label;
        }

        init
        {
            ArgumentNullException.ThrowIfNull(value);
            label = value.Trim();
        }
    }

    /// <summary>The colour shown for the lineage (house view; map modes later).</summary>
    public MapColour Colour { get; init; }

    /// <summary>When the lineage was founded (unknown when not given).</summary>
    public CharacterDate Founded { get; init; } = CharacterDate.Unknown;

    /// <summary>The first older lineage it comes from, or null for a founding lineage.</summary>
    public string? FirstParentId { get; init; }

    /// <summary>The second older lineage (a house born of two lineages), or null. Only set when FirstParentId is set.</summary>
    public string? SecondParentId { get; init; }

    /// <summary>Which parent's lineage a newborn joins (the father's unless chosen).</summary>
    public LineageRule Rule { get; init; } = LineageRule.Father;

    /// <summary>The name of the list of names for its members (format 1.17), or "" for none.</summary>
    public string NameList
    {
        get
        {
            return nameList;
        }

        init
        {
            ArgumentNullException.ThrowIfNull(value);
            nameList = value.Trim();
        }
    }

    /// <summary>The tags (format 1.30), to find, filter and group lineages in the lists; cleaned by <see cref="TagList"/>.</summary>
    public IReadOnlyList<string> Tags
    {
        get
        {
            return tags;
        }

        init
        {
            tags = TagList.Clean(value);
        }
    }

    /// <summary>Free notes about the lineage ("" for none).</summary>
    public string Notes { get; init; } = "";

    /// <summary>Fields written by a newer app version, kept unchanged.</summary>
    public ExtraFields Extras { get; init; } = ExtraFields.None;

    /// <summary>The name to show: the name, or "(no name)".</summary>
    public string ShownName
    {
        get { return Name.Length > 0 ? Name : "(no name)"; }
    }

    /// <summary>
    /// The label and the name together, for lists and boxes.
    /// Example: "House Valois", or "Valois" when there is no label.
    /// </summary>
    public string FullName
    {
        get { return Label.Length > 0 ? Label + " " + ShownName : ShownName; }
    }

    /// <summary>The older lineages it comes from: none, one or two IDs (first parent first).</summary>
    /// <returns>A new list.</returns>
    public List<string> ParentIds()
    {
        List<string> parents = new List<string>();
        if (FirstParentId != null)
        {
            parents.Add(FirstParentId);
        }

        if (SecondParentId != null)
        {
            parents.Add(SecondParentId);
        }

        return parents;
    }
}
