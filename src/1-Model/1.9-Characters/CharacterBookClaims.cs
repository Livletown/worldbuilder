// CharacterBookClaims.cs
//
// WHAT: another part of the CharacterBook class ("partial class"): who claims
// which office without holding it (format 1.38, Claim.cs).
//   - questions: Claims (all), ClaimsOn (one office, by time);
//   - changes, each giving a NEW book: WithClaims (add several),
//     WithClaimChanged, WithoutClaim.
// Removing a person or an office removes their claims too
// (WithoutClaimsWhere, called by CharacterBook.cs and CharacterBookFunctions.cs).

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Characters;

/// <summary>The claims part of the book (see the file header).</summary>
public sealed partial class CharacterBook
{
    private readonly List<Claim> claims;

    /// <summary>Every claim on every office, in the order they were made in.</summary>
    public IReadOnlyList<Claim> Claims
    {
        get { return claims; }
    }

    /// <summary>The claims on one office by people of the book, earliest start first.</summary>
    /// <param name="functionId">The office's ID.</param>
    /// <returns>A new list (empty when none).</returns>
    public List<Claim> ClaimsOn(string functionId)
    {
        List<Claim> sorted = new List<Claim>();
        foreach (Claim claim in claims)
        {
            if (claim.FunctionId != functionId || Find(claim.CharacterId) == null)
            {
                continue;
            }

            // An insertion sort: equal starts keep the order of making.
            int place = sorted.Count;
            while (place > 0 && StartOf(claim) < StartOf(sorted[place - 1]))
            {
                place--;
            }

            sorted.Insert(place, claim);
        }

        return sorted;
    }

    /// <summary>A copy with more claims.</summary>
    /// <param name="added">The new claims (their IDs must be new).</param>
    /// <returns>The new book (this book for an empty list).</returns>
    /// <exception cref="ArgumentException">When the result would break a rule (ClaimRules).</exception>
    public CharacterBook WithClaims(IReadOnlyCollection<Claim> added)
    {
        ArgumentNullException.ThrowIfNull(added);
        List<Claim> all = new List<Claim>(claims);
        all.AddRange(added);
        return added.Count == 0 ? this : WithClaimList(all);
    }

    /// <summary>A copy where one claim is replaced by a changed version (same ID).</summary>
    /// <param name="claim">The changed claim.</param>
    /// <returns>The new book.</returns>
    /// <exception cref="ArgumentException">When no claim has this ID, or the result would break a rule.</exception>
    public CharacterBook WithClaimChanged(Claim claim)
    {
        ArgumentNullException.ThrowIfNull(claim);
        int index = claims.FindIndex(known => known.Id == claim.Id);
        if (index < 0)
        {
            throw new ArgumentException("No claim has the ID '" + claim.Id + "'.", nameof(claim));
        }

        List<Claim> all = new List<Claim>(claims);
        all[index] = claim;
        return WithClaimList(all);
    }

    /// <summary>A copy without one claim.</summary>
    /// <param name="claimId">The claim's ID.</param>
    /// <returns>The new book (this book when there is no such claim).</returns>
    public CharacterBook WithoutClaim(string claimId)
    {
        return WithoutClaimsWhere(claim => claim.Id == claimId);
    }

    /// <summary>A copy without the claims of people or on offices that are not in the book (for an export).</summary>
    /// <returns>The new book (this book when there is none).</returns>
    public CharacterBook WithoutLooseClaims()
    {
        return WithoutClaimsWhere(claim => Find(claim.CharacterId) == null || FindFunction(claim.FunctionId) == null);
    }

    private CharacterBook WithoutClaimsWhere(Predicate<Claim> isGone)
    {
        List<Claim> kept = claims.FindAll(claim => !isGone(claim));
        return kept.Count == claims.Count ? this : WithClaimList(kept);
    }

    private static double StartOf(Claim claim)
    {
        return claim.Start ?? double.NegativeInfinity;
    }

    // A new book with another list of claims and everything else of this book.
    private CharacterBook WithClaimList(IEnumerable<Claim> claimList)
    {
        return new CharacterBook(characters, marriages, lineages, functions, holdings, characterAttributes, stateAttributes, stateValues,
            relationKinds, relations, leagues, flags, claimList);
    }
}
