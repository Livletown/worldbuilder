// ClaimCommands.cs (subset 1.5 MapDocument)
//
// WHAT: the commands on claims (Claim.cs, subset 1.9: who says an office is theirs
// without holding it): add several, change one, remove one.
//
// WHY: a claim is seldom typed by hand (the generator of rulers makes them), but what the
// app makes, the user must be able to correct.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Model.MapDocument;

/// <summary>Adds claims, in one step. Example: <c>new AddClaimsCommand(new[] { new Claim(StableIds.NewClaimId(), "ch-1", "fn-1") })</c>.</summary>
public sealed class AddClaimsCommand : ICharacterCommand
{
    private readonly List<Claim> claims;

    /// <summary>Creates the command.</summary>
    /// <param name="claims">The new claims (the list is copied).</param>
    public AddClaimsCommand(IEnumerable<Claim> claims)
    {
        ArgumentNullException.ThrowIfNull(claims);
        this.claims = new List<Claim>(claims);
    }

    /// <inheritdoc />
    public string Name
    {
        get { return claims.Count == 1 ? "Add claimant" : "Add claimants"; }
    }

    /// <inheritdoc />
    public CharacterEdit Apply(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        if (claims.Exists(claim => book.Find(claim.CharacterId) == null || book.FindFunction(claim.FunctionId) == null))
        {
            return CharacterEdit.Refused("This person or this office no longer exists.");
        }

        return CharacterEdit.Try(() => book.WithClaims(claims));
    }
}

/// <summary>Changes one claim. Example: <c>new ChangeClaimCommand(claim with { End = 1071 })</c>.</summary>
public sealed class ChangeClaimCommand : ICharacterCommand
{
    private readonly Claim claim;

    /// <summary>Creates the command.</summary>
    /// <param name="claim">The changed claim, with its ID.</param>
    public ChangeClaimCommand(Claim claim)
    {
        this.claim = claim ?? throw new ArgumentNullException(nameof(claim));
    }

    /// <inheritdoc />
    public string Name
    {
        get { return "Change claimant"; }
    }

    /// <inheritdoc />
    public CharacterEdit Apply(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        foreach (Claim known in book.Claims)
        {
            if (known.Id == claim.Id)
            {
                return known == claim ? CharacterEdit.Done(book) : CharacterEdit.Try(() => book.WithClaimChanged(claim));
            }
        }

        return CharacterEdit.Refused("This claim no longer exists.");
    }
}

/// <summary>Removes one claim; the person stays. Example: <c>new RemoveClaimCommand("cl-1")</c>.</summary>
public sealed class RemoveClaimCommand : ICharacterCommand
{
    private readonly string claimId;

    /// <summary>Creates the command.</summary>
    /// <param name="claimId">The claim's ID.</param>
    public RemoveClaimCommand(string claimId)
    {
        ArgumentException.ThrowIfNullOrEmpty(claimId);
        this.claimId = claimId;
    }

    /// <inheritdoc />
    public string Name
    {
        get { return "Remove claimant"; }
    }

    /// <inheritdoc />
    public CharacterEdit Apply(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        return CharacterEdit.Done(book.WithoutClaim(claimId));
    }
}
