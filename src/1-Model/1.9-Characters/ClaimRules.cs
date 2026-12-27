// ClaimRules.cs
//
// WHAT: the rules the claims of a book must follow (format 1.38): every ID is
// unique, and a claim does not end before it starts. Called by the book's
// constructor and by the file reader (subset 2.1), like FunctionRules.cs.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Characters;

/// <summary>The rules of the claims (see the file header).</summary>
public static class ClaimRules
{
    /// <summary>Adds a plain sentence for every rule broken.</summary>
    /// <param name="claims">The claims.</param>
    /// <param name="problems">Where the sentences are added.</param>
    public static void AddProblems(IReadOnlyList<Claim> claims, List<string> problems)
    {
        ArgumentNullException.ThrowIfNull(claims);
        ArgumentNullException.ThrowIfNull(problems);
        HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (Claim claim in claims)
        {
            if (!ids.Add(claim.Id))
            {
                problems.Add("Two claims have the same ID '" + claim.Id + "'.");
            }

            if (claim.Start != null && claim.End != null && claim.End.Value < claim.Start.Value)
            {
                problems.Add("A claim ends (" + CharacterDate.NumberText(claim.End.Value) + ") before it starts ("
                    + CharacterDate.NumberText(claim.Start.Value) + ").");
            }
        }
    }
}
