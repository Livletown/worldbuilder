// BookAdditions.cs
//
// WHAT: everything one use of "Generate people" adds to the map: dynasties,
// people, marriages, new parents of people already there, an office, who held
// it, who claimed it, and the law saved with it.
//
// WHY IT IS HERE AND NOT WITH THE GENERATORS: the preview and the command of
// "Keep" must add exactly the same things. Both may use 1.9, but the commands
// (1.5) may not use the generators (1.10, 1.21 to 1.23), as for FoundedDynasty.cs.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Characters;

/// <summary>New parents of someone already in the book, who had none.</summary>
/// <param name="ChildId">The person who gets parents.</param>
/// <param name="FatherId">The father, or null to leave the father as he is.</param>
/// <param name="MotherId">The mother, or null to leave the mother as she is.</param>
public sealed record ParentLink(string ChildId, string? FatherId, string? MotherId);

/// <summary>A new adoptive parent of someone already in the book.</summary>
/// <param name="ChildId">The person who is adopted.</param>
/// <param name="ParentId">Who adopts them.</param>
public sealed record AdoptionLink(string ChildId, string ParentId);

/// <summary>The law of succession to save with an office.</summary>
/// <param name="FunctionId">The office.</param>
/// <param name="Law">Its law.</param>
public sealed record OfficeLaw(string FunctionId, SuccessionLaw Law);

/// <summary>What a generator adds to the book, in one step (see the file header).</summary>
public sealed record BookAdditions
{
    /// <summary>The new dynasties.</summary>
    public IReadOnlyList<Lineage> Lineages { get; init; } = new List<Lineage>();

    /// <summary>The dynasties founded by people already in the book, who then belong to them with their descendants.</summary>
    public IReadOnlyList<FoundedDynasty> Founded { get; init; } = new List<FoundedDynasty>();

    /// <summary>The new people.</summary>
    public IReadOnlyList<Character> People { get; init; } = new List<Character>();

    /// <summary>The new marriages, between new people or people of the book.</summary>
    public IReadOnlyList<Marriage> Marriages { get; init; } = new List<Marriage>();

    /// <summary>The new parents of people of the book.</summary>
    public IReadOnlyList<ParentLink> Parents { get; init; } = new List<ParentLink>();

    /// <summary>The new adoptive parents of people of the book.</summary>
    public IReadOnlyList<AdoptionLink> Adoptions { get; init; } = new List<AdoptionLink>();

    /// <summary>The new offices.</summary>
    public IReadOnlyList<StateFunction> Offices { get; init; } = new List<StateFunction>();

    /// <summary>Who holds an office, and when.</summary>
    public IReadOnlyList<Holding> Holdings { get; init; } = new List<Holding>();

    /// <summary>Who claims an office without holding it, and when.</summary>
    public IReadOnlyList<Claim> Claims { get; init; } = new List<Claim>();

    /// <summary>The laws to save with offices.</summary>
    public IReadOnlyList<OfficeLaw> Laws { get; init; } = new List<OfficeLaw>();

    /// <summary>True when there is nobody and nothing to add.</summary>
    public bool IsEmpty
    {
        get
        {
            return People.Count == 0 && Marriages.Count == 0 && Lineages.Count == 0 && Holdings.Count == 0 && Claims.Count == 0
                && Parents.Count == 0 && Adoptions.Count == 0;
        }
    }

    /// <summary>The book with all of this added.</summary>
    /// <param name="book">The book.</param>
    /// <returns>The new book.</returns>
    /// <exception cref="ArgumentException">When something no longer fits: a person or office that is gone, a parent already known.</exception>
    public CharacterBook AddTo(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        CharacterBook after = FoundedDynasty.AddTo(book, Founded);
        after = after.WithMany(People, Marriages, Lineages);
        foreach (ParentLink link in Parents)
        {
            after = after.WithChanged(WithParents(after, link));
        }

        foreach (AdoptionLink link in Adoptions)
        {
            after = after.WithAdoption(link);
        }

        after = after.WithFunctionsAdded(Offices);
        foreach (Holding holding in Holdings)
        {
            RequireLinks(after, holding.CharacterId, holding.FunctionId);
            after = after.WithHolding(holding);
        }

        foreach (Claim claim in Claims)
        {
            RequireLinks(after, claim.CharacterId, claim.FunctionId);
        }

        after = after.WithClaims(Claims);
        foreach (OfficeLaw law in Laws)
        {
            StateFunction office = after.FindFunction(law.FunctionId) ?? throw new ArgumentException("This office no longer exists.");
            after = after.WithFunctionChanged(office.WithLaw(law.Law));
        }

        return after;
    }

    private static Character WithParents(CharacterBook book, ParentLink link)
    {
        Character child = book.Find(link.ChildId) ?? throw new ArgumentException("This person is no longer on the map.");
        if ((link.FatherId != null && child.FatherId != null) || (link.MotherId != null && child.MotherId != null))
        {
            throw new ArgumentException(child.ShownName + " already has this parent.");
        }

        return child with { FatherId = link.FatherId ?? child.FatherId, MotherId = link.MotherId ?? child.MotherId };
    }

    private static void RequireLinks(CharacterBook book, string characterId, string functionId)
    {
        if (book.Find(characterId) == null)
        {
            throw new ArgumentException("This person is no longer on the map.");
        }

        if (book.FindFunction(functionId) == null)
        {
            throw new ArgumentException("This office no longer exists.");
        }
    }
}
