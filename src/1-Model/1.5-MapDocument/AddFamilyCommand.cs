// AddFamilyCommand.cs
//
// WHAT: adds a whole family made by the lineage generator (spec 5.2,
// "Keep"): many new characters and their marriages, as ONE undo step, so
// one Ctrl+Z takes the whole family away again. The generator of several
// families also gives the new lineages its people belong to, and the dynasties that
// chosen ancestors found.
//
// WHY A COMMAND OF ITS OWN: adding the people one by one would make
// hundreds of undo steps, and would check the book's rules hundreds of
// times (CharacterBook.WithMany checks them once).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Model.MapDocument;

/// <summary>
/// Adds many characters and marriages at once (see the file header).
/// Example: <c>new AddFamilyCommand(family.People, family.Marriages)</c>.
/// </summary>
public sealed class AddFamilyCommand : ICharacterCommand
{
    private readonly List<Character> people;
    private readonly List<Marriage> marriages;
    private readonly List<Lineage> lineages;
    private readonly List<FoundedDynasty> founded;

    /// <summary>Creates the command.</summary>
    /// <param name="people">The new characters, parents before children (the list is copied).</param>
    /// <param name="marriages">The new marriages (the list is copied).</param>
    /// <param name="name">The step's name, "Generate families" unless given.</param>
    /// <param name="lineages">The new lineages of these people (the list is copied), or null for none.</param>
    /// <param name="founded">The dynasties founded by characters already in the map, who then belong to them with their descendants (the list is copied), or null for none.</param>
    public AddFamilyCommand(IEnumerable<Character> people, IEnumerable<Marriage> marriages, string name = "Generate families",
        IEnumerable<Lineage>? lineages = null, IEnumerable<FoundedDynasty>? founded = null)
    {
        ArgumentNullException.ThrowIfNull(people);
        ArgumentNullException.ThrowIfNull(marriages);
        ArgumentNullException.ThrowIfNull(name);
        this.people = new List<Character>(people);
        this.marriages = new List<Marriage>(marriages);
        this.lineages = new List<Lineage>(lineages ?? new List<Lineage>());
        this.founded = new List<FoundedDynasty>(founded ?? new List<FoundedDynasty>());
        Name = name;
    }

    /// <inheritdoc />
    public string Name { get; }

    /// <inheritdoc />
    public CharacterEdit Apply(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        if (people.Count == 0 && marriages.Count == 0 && lineages.Count == 0)
        {
            return CharacterEdit.Refused("There is nobody to add.");
        }

        foreach (Character person in people)
        {
            if (book.Find(person.Id) != null)
            {
                return CharacterEdit.Refused("A character with the ID '" + person.Id + "' already exists.");
            }
        }

        foreach (Marriage marriage in marriages)
        {
            if (book.FindMarriage(marriage.Id) != null)
            {
                return CharacterEdit.Refused("A marriage with the ID '" + marriage.Id + "' already exists.");
            }
        }

        foreach (Lineage lineage in lineages)
        {
            if (book.FindLineage(lineage.Id) != null)
            {
                return CharacterEdit.Refused("A dynasty with the ID '" + lineage.Id + "' already exists.");
            }
        }

        return CharacterEdit.Try(() => FoundedDynasty.AddTo(book, founded).WithMany(people, marriages, lineages));
    }
}
