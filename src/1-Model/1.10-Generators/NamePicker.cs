// NamePicker.cs
//
// WHAT: picks a name at random from a name list (spec 5.1), and, for a
// child, sometimes gives a parent's or a grandparent's first name instead
// (at the two shares the user set, e.g. 10 % and 20 %).
//
// WHICH ANCESTORS (inferred): the father, the mother and the four
// grandparents, of the SAME SEX as the child (a son is named after his
// father or a grandfather), as was usual in many European dynasties. A
// child whose sex is unknown may get any of them. The whole name of the
// ancestor is taken (characters have one name box). When a parent's name is
// drawn but no parent can give one (unknown, or only of the other sex), the
// name comes from the list, NOT from a grandparent: each share then keeps
// the size the user typed.
//
// "AVOID": pressing Generate again should give ANOTHER name, so the name
// in the box is avoided while the list has a different one.
//
// FIRST NAMES BY SEX: a man gets a male first name, a woman a female one,
// a person of unknown sex any of the two parts.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Model.Generators;

/// <summary>A name made by the generator, and where it comes from in words.</summary>
/// <param name="Name">The name, or null when there was none to pick (the reason says why).</param>
/// <param name="Reason">For example "from Culture: Runian" or "after his grandfather Aldric".</param>
public sealed record GeneratedName(string? Name, string Reason);

/// <summary>Picks names (see the file header).</summary>
public static class NamePicker
{
    // How many times a name equal to the one to avoid is drawn again
    // before giving up (a list of one name can only give that name).
    private const int TriesToAvoid = 20;

    /// <summary>Picks one name of one part of a list.</summary>
    /// <param name="list">The list.</param>
    /// <param name="kind">Which part (for first names of unknown sex, call FirstName instead).</param>
    /// <param name="random">The random numbers to use.</param>
    /// <param name="avoid">A name not to give when another is possible (the name now in the box), or "".</param>
    /// <returns>The name, or null when that part of the list is empty.</returns>
    public static string? Pick(NameList list, NameKind kind, SeededRandom random, string avoid = "")
    {
        ArgumentNullException.ThrowIfNull(list);
        return PickFrom(list.Names(kind), random, avoid);
    }

    /// <summary>Picks a name of one kind from the chosen list (for lineages, states and provinces).</summary>
    /// <param name="pick">The list chosen by NameListChoice, with its reason.</param>
    /// <param name="kind">Which part of the list.</param>
    /// <param name="random">The random numbers to use.</param>
    /// <param name="avoid">The name now in the box, or "".</param>
    /// <returns>The name and where it comes from (Name null with the reason when there is none).</returns>
    public static GeneratedName Name(NameListPick pick, NameKind kind, SeededRandom random, string avoid = "")
    {
        ArgumentNullException.ThrowIfNull(pick);
        if (pick.List == null)
        {
            return new GeneratedName(null, pick.Reason);
        }

        string? name = Pick(pick.List, kind, random, avoid);
        if (name == null)
        {
            return new GeneratedName(null, "The list '" + pick.List.Name + "' has no " + PartWords(kind) + " yet (" + pick.Reason + ").");
        }

        return new GeneratedName(name, "'" + pick.List.Name + "', " + pick.Reason);
    }

    /// <summary>A first name for a character: sometimes an ancestor's, else one from the chosen list.</summary>
    /// <param name="library">The lists and the shares of children named after a parent or a grandparent.</param>
    /// <param name="book">The map's characters.</param>
    /// <param name="person">The character to name.</param>
    /// <param name="shownNumber">The number of the date shown (see NameListChoice.ForCharacter).</param>
    /// <param name="random">The random numbers to use.</param>
    /// <param name="avoid">The name now in the box, or "".</param>
    /// <param name="pickedList">The list the user picked by hand, or null to let NameListChoice decide.</param>
    /// <returns>The name and where it comes from (Name null with the reason when there is none).</returns>
    public static GeneratedName FirstName(NameLibrary library, CharacterBook book, Character person, double shownNumber, SeededRandom random,
        string avoid = "", NameList? pickedList = null)
    {
        ArgumentNullException.ThrowIfNull(library);
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(person);
        ArgumentNullException.ThrowIfNull(random);

        // The draw for "named after an ancestor" is made even when there is
        // no ancestor, so that the numbers drawn afterwards do not depend
        // on the family: the lineage generator (LineageGenerator.cs)
        // must remake the same family from the same seed.
        //
        // One draw decides: with shares of 10 and 20, the numbers 0 to 9 mean
        // a parent, 10 to 29 a grandparent, 30 to 99 the list.
        int draw = random.NextBelow(100);
        bool afterParent = draw < library.ParentSharePercent;
        bool afterGrandparent = !afterParent && draw < library.ParentSharePercent + library.GrandparentSharePercent;
        List<Namesake> namesakes = new List<Namesake>();
        if (afterParent || afterGrandparent)
        {
            namesakes = Namesakes(book, person, avoid);
            namesakes.RemoveAll(namesake => namesake.IsParent != afterParent);  // keep only the generation drawn
        }

        if (namesakes.Count > 0)
        {
            Namesake chosen = namesakes[random.NextBelow(namesakes.Count)];
            return new GeneratedName(chosen.Name, "after " + chosen.Relation + " " + chosen.Name);
        }

        NameListPick pick = pickedList != null
            ? NameListChoice.PickedByHand(pickedList)
            : NameListChoice.ForCharacter(library, book, person, shownNumber);
        if (pick.List == null)
        {
            return new GeneratedName(null, pick.Reason);
        }

        List<string> names = FirstNamesFor(pick.List, person.Sex);
        string? name = PickFrom(names, random, avoid);
        if (name == null)
        {
            return new GeneratedName(null, "The list '" + pick.List.Name + "' has no " + FirstNameWords(person.Sex) + " yet (" + pick.Reason + ").");
        }

        return new GeneratedName(name, "'" + pick.List.Name + "', " + pick.Reason);
    }

    /// <summary>The parents and grandparents whose name a child may get (see the file header).</summary>
    /// <param name="book">The map's characters.</param>
    /// <param name="person">The child.</param>
    /// <param name="avoid">A name to leave out (the name now in the box), or "".</param>
    /// <returns>Each ancestor with a word for how they are related, nearest first.</returns>
    public static List<Namesake> Namesakes(CharacterBook book, Character person, string avoid = "")
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(person);
        List<Namesake> found = new List<Namesake>();
        Character? father = book.Find(person.FatherId);
        Character? mother = book.Find(person.MotherId);
        AddNamesake(book, found, person, father, "father", isParent: true, avoid);
        AddNamesake(book, found, person, mother, "mother", isParent: true, avoid);
        foreach (Character? parent in new[] { father, mother })
        {
            if (parent != null)
            {
                AddNamesake(book, found, person, book.Find(parent.FatherId), "grandfather", isParent: false, avoid);
                AddNamesake(book, found, person, book.Find(parent.MotherId), "grandmother", isParent: false, avoid);
            }
        }

        return found;
    }

    // The first names that fit a sex: male, female, or both parts for an unknown sex.
    private static List<string> FirstNamesFor(NameList list, Sex sex)
    {
        List<string> names = new List<string>();
        if (sex != Sex.Female)
        {
            names.AddRange(list.Names(NameKind.MaleFirstName));
        }

        if (sex != Sex.Male)
        {
            names.AddRange(list.Names(NameKind.FemaleFirstName));
        }

        return names;
    }

    private static void AddNamesake(CharacterBook book, List<Namesake> found, Character child, Character? ancestor, string relation, bool isParent, string avoid)
    {
        if (ancestor == null)
        {
            return;
        }

        // A child named after "Harold II" is a Harold, not another Harold II.
        string dynasty = book.FindLineage(ancestor.LineageId)?.Name ?? "";
        NumberedName parts = NumberedName.Of(ancestor.Name, dynasty);
        string name = parts.TypedNumber == null ? ancestor.Name : parts.With("");
        if (name.Length == 0 || name == avoid.Trim())
        {
            return;
        }

        // Same sex as the child; a child of unknown sex may take anyone's name.
        if (child.Sex != Sex.Unknown && ancestor.Sex != child.Sex)
        {
            return;
        }

        string whose = child.Sex == Sex.Male ? "his " : child.Sex == Sex.Female ? "her " : "their ";
        found.Add(new Namesake(ancestor, name, whose + relation, isParent));
    }

    private static string? PickFrom(IReadOnlyList<string> names, SeededRandom random, string avoid)
    {
        ArgumentNullException.ThrowIfNull(random);
        if (names.Count == 0)
        {
            return null;
        }

        string trimmedAvoid = (avoid ?? "").Trim();
        string name = names[random.NextBelow(names.Count)];
        for (int tries = 0; tries < TriesToAvoid && name == trimmedAvoid; tries++)
        {
            name = names[random.NextBelow(names.Count)];
        }

        return name;
    }

    private static string PartWords(NameKind kind)
    {
        switch (kind)
        {
            case NameKind.MaleFirstName:
                return "male first names";
            case NameKind.FemaleFirstName:
                return "female first names";
            case NameKind.LineageName:
                return "dynasty names";
            case NameKind.StateName:
                return "state names";
            default:
                return "province names";
        }
    }

    private static string FirstNameWords(Sex sex)
    {
        return sex == Sex.Male ? "male first names" : sex == Sex.Female ? "female first names" : "first names";
    }
}

/// <summary>An ancestor whose name a child may be given.</summary>
/// <param name="Person">The ancestor.</param>
/// <param name="Name">The name given to the child: the ancestor's, without a ruler's number.</param>
/// <param name="Relation">How they are related, for example "his grandfather".</param>
/// <param name="IsParent">True for a father or a mother, false for a grandparent.</param>
public sealed record Namesake(Character Person, string Name, string Relation, bool IsParent);
