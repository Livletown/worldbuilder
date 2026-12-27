// Character.cs
//
// WHAT: one person of the world (spec 1.1): the fixed fields, and the
// dated values of the character attributes (format 1.16).
//   - Id: "ch-..." (StableIds), never changes;
//   - Name, Sex, Birth, Death, Notes;
//   - Nickname (format 1.35): "The Bold", written between quotation marks
//     after the name (CharacterNames.cs);
//   - FatherId, MotherId: at most one of each (null for none);
//   - AdoptiveParentIds: any number, drawn with a dashed line in the tree;
//   - OutOfWedlock: the "born out of wedlock" mark, shown in the tree;
//   - LineageId: the dynasty or house the person belongs to (format 1.14,
//     Lineage.cs), or null for none. One lineage at most: a person who
//     founds a new house LEAVES the old one; the old one stays visible as
//     the new house's older lineage, in the house view.
//   - Values: the character attributes' dated values (format 1.16,
//     CharacterValue.cs), such as "Religion: Catholic from 1080";
//   - PortraitFileName: the file name of a picture of the person (format
//     1.29, CharacterPortrait.cs), or null for none;
//   - Tags (format 1.30): short words, such as "exiled", as groups have.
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
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Characters;

/// <summary>
/// One person (see the file header).
/// Example: <c>new Character("ch-1", "Robert") { Sex = Sex.Male, Birth = new CharacterDate(1032, "") }</c>.
/// </summary>
public sealed record Character
{
    private readonly string name = "";
    private readonly string nickname = "";
    private readonly IReadOnlyList<string> adoptiveParentIds = new List<string>();
    private readonly List<CharacterValue> values = new List<CharacterValue>();
    private readonly IReadOnlyList<string> tags = TagList.None;
    private readonly string? portraitFileName;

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

    /// <summary>The name, for example "Robert" ("" when none was given).</summary>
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

    /// <summary>
    /// The nickname, without quotation marks, for example "The Bold" ("" for
    /// none; format 1.35). Marks typed around it are taken off.
    /// </summary>
    public string Nickname
    {
        get
        {
            return nickname;
        }

        init
        {
            nickname = CharacterNames.CleanNickname(value);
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

    /// <summary>
    /// The dated values of character attributes (format 1.16), in the order
    /// given (a copy is kept). The book checks them (CharacterAttributeRules.cs).
    /// </summary>
    public IReadOnlyList<CharacterValue> Values
    {
        get
        {
            return values;
        }

        init
        {
            ArgumentNullException.ThrowIfNull(value);
            values = new List<CharacterValue>(value);
        }
    }

    /// <summary>The tags (format 1.30), to find, filter and group people in the lists; cleaned by <see cref="TagList"/>.</summary>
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

    /// <summary>
    /// The file name of the character's portrait, in the map file's own
    /// folder, or null for none (format 1.29).
    /// Example: "portrait-3f9a0c1d2e4b.png".
    /// </summary>
    /// <exception cref="ArgumentException">When set to a name that is not a plain .png or .jpg file name.</exception>
    public string? PortraitFileName
    {
        get
        {
            return portraitFileName;
        }

        init
        {
            if (value != null && !CharacterPortrait.IsPortraitFileName(value))
            {
                throw new ArgumentException("A portrait must be a plain .png or .jpg file name: '" + value + "'.", nameof(value));
            }

            portraitFileName = value;
        }
    }

    /// <summary>Free notes about the character ("" for none).</summary>
    public string Notes { get; init; } = "";

    /// <summary>Fields written by a newer app version, kept unchanged.</summary>
    public ExtraFields Extras { get; init; } = ExtraFields.None;

    /// <summary>
    /// The short name to show: the name and the nickname, or "(no name)".
    /// Example: <c>Charles “The Bold”</c>. With the dynasty and a ruler's number, wherever the
    /// book is at hand: CharacterBook.WholeNameOf and CharacterBook.ShortNameOf.
    /// </summary>
    public string ShownName
    {
        get { return CharacterNames.Write(Name, Nickname, ""); }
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

    /// <summary>
    /// The value of one attribute at a number: the entry with the latest
    /// start at or before it ("from the start" counts as the earliest).
    /// Example: Catholic from 1080, Pagan from the start: at 1066 Pagan, at 1100 Catholic.
    /// </summary>
    /// <param name="attributeId">The character attribute's ID.</param>
    /// <param name="at">The number looked at (minus infinity for the starting values: only "from the start" counts).</param>
    /// <returns>The value, or null when none has begun.</returns>
    public AttributeValue? ValueAt(string attributeId, double at)
    {
        CharacterValue? best = null;
        foreach (CharacterValue entry in values)
        {
            if (entry.AttributeId != attributeId || !entry.HasBegunAt(at))
            {
                continue;
            }

            // A later start wins; "from the start" (null) is the earliest of all.
            if (best == null || (entry.From != null && (best.From == null || entry.From.Value > best.From.Value)))
            {
                best = entry;
            }
        }

        return best?.Value;
    }

    /// <summary>The entries of one attribute, earliest first ("from the start" before any number).</summary>
    /// <param name="attributeId">The character attribute's ID.</param>
    /// <returns>A new list (empty when the person has no value for it).</returns>
    public List<CharacterValue> ValuesOf(string attributeId)
    {
        List<CharacterValue> found = values.FindAll(entry => entry.AttributeId == attributeId);
        found.Sort((a, b) => (a.From ?? double.NegativeInfinity).CompareTo(b.From ?? double.NegativeInfinity));
        return found;
    }
}
