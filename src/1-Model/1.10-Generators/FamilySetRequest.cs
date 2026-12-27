// FamilySetRequest.cs
//
// WHAT: what the generator of several families (FamilySetGenerator.cs)
// needs: the numbers shared with the lineage generator (LineageSettings:
// children, lifespans, marriage ages...), and the choices of its own: how
// many families, when they begin, how tangled they become, and which
// marriages between relatives are avoided.
//
// WHY THE OWN CHOICES ARE NOT IN LineageSettings: those numbers are saved
// as presets ("Medieval", "Elves"), which describe a kind of people; the
// number of families describes one map.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Model.Generators;

/// <summary>A value given to the new families, such as "Culture: Runian".</summary>
/// <param name="AttributeId">The character attribute's ID (a category).</param>
/// <param name="ChoiceId">The choice's ID, or null to draw one at random for each family.</param>
public sealed record FamilySetValue(string AttributeId, string? ChoiceId);

/// <summary>What the generator of several families needs (see the file header).</summary>
public sealed record FamilySetRequest
{
    /// <summary>The most families one run makes, those of the ancestors included.</summary>
    public const int MostFamilies = 50;

    /// <summary>Creates a request.</summary>
    /// <param name="book">The map's characters (the new families are added beside them).</param>
    /// <param name="settings">The numbers (checked by the generator).</param>
    /// <param name="seed">The seed: the same seed and choices remake the same families.</param>
    /// <param name="names">The name lists of this computer.</param>
    public FamilySetRequest(CharacterBook book, LineageSettings settings, long seed, NameLibrary names)
    {
        Book = book ?? throw new ArgumentNullException(nameof(book));
        Settings = settings ?? throw new ArgumentNullException(nameof(settings));
        Seed = seed;
        Names = names ?? throw new ArgumentNullException(nameof(names));
    }

    /// <summary>The map's characters.</summary>
    public CharacterBook Book { get; private init; }

    /// <summary>The same request on another book, for example one in which the ancestors founded their dynasties (AncestorCouples.cs).</summary>
    /// <param name="book">The characters.</param>
    /// <returns>The copy.</returns>
    public FamilySetRequest On(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        return this with { Book = book };
    }

    /// <summary>The numbers.</summary>
    public LineageSettings Settings { get; init; }

    /// <summary>The seed.</summary>
    public long Seed { get; }

    /// <summary>The name lists.</summary>
    public NameLibrary Names { get; }

    /// <summary>The people of the map who each begin a family (none by default); see FamilySetAncestors.cs.</summary>
    public IReadOnlyList<string> AncestorIds { get; init; } = new List<string>();

    /// <summary>The birth number of the ancestors who have none.</summary>
    public double AncestorBirthIfUnknown { get; init; }

    /// <summary>True to prefer spouses who bring other founding couples, so that the last generation shares as many as possible.</summary>
    public bool MixAncestors { get; init; }

    /// <summary>The lineage IDs of the families of the map whose unmarried members may be chosen as spouses (MapSpouses.cs).</summary>
    public IReadOnlyCollection<string> MapFamilyIds { get; init; } = new List<string>();

    /// <summary>Of the people who do not marry between the families of the set, how many look in MapFamilyIds, in %.</summary>
    public int MapFamiliesPercent { get; init; } = 50;

    /// <summary>Whether new spouses come from a dynasty, and which one (MarryPeopleOfTheMap is not used: MapFamilyIds says whom to marry on the map).</summary>
    public SpouseChoices Spouses { get; init; } = SpouseChoices.WithoutDynasty;

    /// <summary>How many new families, beside those of the ancestors (0 to MostFamilies).</summary>
    public int Families { get; init; } = 4;

    /// <summary>The number (year) of the founding weddings; each family begins at it or later, by at most half the span of the marriage ages.</summary>
    public double Start { get; init; }

    /// <summary>
    /// How many of the people who marry look for a spouse in ANOTHER of the
    /// families, in % (0 to 100): 0 keeps the families apart, 100 tangles
    /// them as much as ages and kinship allow.
    /// </summary>
    public int BetweenFamiliesPercent { get; init; } = 50;

    /// <summary>
    /// The kinship avoided between spouses, in generations up to a shared
    /// ancestor (Kinship.cs): 1 forbids only brother and sister, 2 also
    /// first cousins, 3 also second cousins... It is never below 1.
    /// </summary>
    public int AvoidedKinship { get; init; } = 1;

    /// <summary>Which parent's family a child joins, the rule given to each new lineage (when that parent comes from outside, the other parent's family).</summary>
    public LineageRule Rule { get; init; } = LineageRule.Father;

    /// <summary>The word in front of each family's name, for example "House" ("" for none).</summary>
    public string Label { get; init; } = "House";

    /// <summary>The character values given to each family (none by default).</summary>
    public IReadOnlyList<FamilySetValue> Values { get; init; } = new List<FamilySetValue>();

    /// <summary>The colours of the new lineages, taken in turn; when empty, colours worked out from their order.</summary>
    public IReadOnlyList<MapColour> Colours { get; init; } = new List<MapColour>();

    /// <summary>The name list picked by hand for everyone made, or null to choose it for each person (NameListChoice).</summary>
    public NameList? PickedList { get; init; }
}
