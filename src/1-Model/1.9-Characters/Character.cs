// Character.cs
//
// WHAT: one person of the world (spec 1.1): the fixed fields only. No
// attributes yet (a later part adds dated attributes such as religion).
//   - Id: "ch-..." (StableIds), never changes;
//   - Name, Sex, Birth, Death, Notes;
//   - FatherId, MotherId: at most one of each (null for none);
//   - AdoptiveParentIds: any number, drawn with a dashed line in the tree;
//   - OutOfWedlock: the "born out of wedlock" mark, shown in the tree;
//   - LineageId: the dynasty or house the person belongs to (format 1.14,
//     Lineage.cs), or null for none. One lineage at most: a person who
//     founds a new house LEAVES the old one; the old one stays visible as
//     the new house's older lineage, in the house view.
// Spouses are NOT here: each marriage is its own object (Marriage.cs), so
// the two spouses can never disagree about it.
//
// WHY A RECORD WITH "init" PROPERTIES: a character is never changed in
// place (undo keeps the old one). To change a field, make a copy with a
// "with" expression: <c>character with { Name = "Robert" }</c>. The rules
// that involve other characters (parents must exist, nobody is their own
// ancestor) are checked by the book (CharacterRules.cs), which sees them all.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Characters;

/// <summary>
/// One person (see the file header).
/// Example: <c>new Character("ch-1", "Robert") { Sex = Sex.Male, Birth = new CharacterDate(1032, "") }</c>.
/// </summary>
public sealed record Character
{
    private readonly string name = "";
    private readonly IReadOnlyList<string> adoptiveParentIds = new List<string>();

    /// <summary>Creates a character with only an ID and a name; set the other fields with an initializer.</summary>
    /// <param name="id">A unique ID, for example from StableIds.NewCharacterId ("ch-...").</param>
    /// <param name="name">The name; may be empty while the author has not chosen one.</param>
    /// <exception cref="ArgumentException">When the ID is empty.</exception>
    public Character(string id, string name)
    {
        ArgumentException.ThrowIfNullOrEmpty(id);
        Id = id;
        Name = name;
    }

    /// <summary>The character's unique ID ("ch-...").</summary>
    public string Id { get; }

    /// <summary>The name, for example "Robert the Wise" ("" when none was given).</summary>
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

    /// <summary>The sex (unknown when not given).</summary>
    public Sex Sex { get; init; } = Sex.Unknown;

    /// <summary>The birth (unknown when not given).</summary>
    public CharacterDate Birth { get; init; } = CharacterDate.Unknown;

    /// <summary>The death (unknown when not given, for example a living character).</summary>
    public CharacterDate Death { get; init; } = CharacterDate.Unknown;

    /// <summary>The father's character ID, or null for none.</summary>
    public string? FatherId { get; init; }

    /// <summary>The mother's character ID, or null for none.</summary>
    public string? MotherId { get; init; }

    /// <summary>The adoptive parents' character IDs, in the order given (a copy is kept).</summary>
    public IReadOnlyList<string> AdoptiveParentIds
    {
        get
        {
            return adoptiveParentIds;
        }

        init
        {
            ArgumentNullException.ThrowIfNull(value);
            adoptiveParentIds = new List<string>(value);
        }
    }

    /// <summary>True when the character was born out of wedlock (a mark shown in the tree).</summary>
    public bool OutOfWedlock { get; init; }

    /// <summary>The lineage (dynasty or house) the character belongs to, or null for none (format 1.14).</summary>
    public string? LineageId { get; init; }

    /// <summary>Free notes about the character ("" for none).</summary>
    public string Notes { get; init; } = "";

    /// <summary>Fields written by a newer app version, kept unchanged.</summary>
    public ExtraFields Extras { get; init; } = ExtraFields.None;

    /// <summary>The name to show: the name, or "(no name)".</summary>
    public string ShownName
    {
        get { return Name.Length > 0 ? Name : "(no name)"; }
    }

    /// <summary>
    /// Birth and death in words, for lists and tree boxes.
    /// Example: "1032 – 1080", "c. 1032 –", "– 1080", or "" when both are unknown.
    /// </summary>
    public string YearsText
    {
        get
        {
            if (Birth.IsUnknown && Death.IsUnknown)
            {
                return "";
            }

            string born = Birth.IsUnknown ? "" : Birth.Shown + " ";
            string died = Death.IsUnknown ? "" : " " + Death.Shown;
            return (born + "–" + died).Trim();
        }
    }

    /// <summary>Every parent's ID: father, mother, then adoptive parents (birth parents first).</summary>
    /// <returns>A new list (empty when the character has no parent).</returns>
    public List<string> AllParentIds()
    {
        List<string> parents = new List<string>();
        if (FatherId != null)
        {
            parents.Add(FatherId);
        }

        if (MotherId != null)
        {
            parents.Add(MotherId);
        }

        parents.AddRange(AdoptiveParentIds);
        return parents;
    }
}
