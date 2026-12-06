// FunctionRanks.cs
//
// WHAT: how high a character ranks, from the functions they hold (format
// 1.15). Used by the lineage rule "the higher-ranked parent's lineage"
// (LineageInheritance.cs, spec 1.4: "the parent who holds the higher
// function, else the father").
//
// THE RANKS (inferred: the spec leaves "higher function" open):
//   - holding no function: 0;
//   - holding a function that is not head of state: 1;
//   - head of state: 1000 minus the state's level, so a top state's ruler
//     (level 0: 1000) ranks above the ruler of a state under it (level 1:
//     999), which ranks above any minister (1).
// The best of the person's functions counts. The functions held at the
// child's birth count when that number is known; otherwise every
// function the person ever held.
//
// WHY THE LEVELS COME AS A FUNCTION: a state's level belongs to subset 1.3
// (the states and their links); the caller says how to find it
// (StateLevelsOf below), so this file stays small and easy to test.

using System;
using Worldbuilder.Model.Attributes;

namespace Worldbuilder.Model.Characters;

/// <summary>A character's rank from their functions (see the file header).</summary>
public static class FunctionRanks
{
    /// <summary>The rank of a head of state of a top state; one less per level down.</summary>
    public const int TopRulerRank = 1000;

    /// <summary>The rank of the holder of any function that is not head of state.</summary>
    public const int MinisterRank = 1;

    /// <summary>
    /// The rank of a character (see the file header).
    /// Example: the king of a top state ranks 1000, a duke under him 999, his chancellor 1.
    /// </summary>
    /// <param name="book">The characters and functions.</param>
    /// <param name="characterId">The character's ID, or null (rank 0).</param>
    /// <param name="at">The number to look at, or null for every function ever held.</param>
    /// <param name="stateLevel">Gives a state's level (0 = top) from its ID, or -1 when it does not exist; null counts every state as a top state.</param>
    /// <returns>The rank, 0 or more.</returns>
    public static int RankOf(CharacterBook book, string? characterId, double? at, Func<string, int>? stateLevel)
    {
        ArgumentNullException.ThrowIfNull(book);
        if (characterId == null)
        {
            return 0;
        }

        int best = 0;
        foreach (Holding holding in book.HoldingsOfCharacter(characterId))
        {
            StateFunction? function = book.FindFunction(holding.FunctionId);
            if (function == null || (at != null && !book.HoldsAt(holding, at.Value)))
            {
                continue;
            }

            int level = stateLevel == null ? 0 : stateLevel(function.StateId);
            if (level < 0)
            {
                continue;  // the state no longer exists: the function is not used
            }

            int rank = function.IsHeadOfState ? TopRulerRank - Math.Min(level, TopRulerRank - MinisterRank - 1) : MinisterRank;
            best = Math.Max(best, rank);
        }

        return best;
    }

    /// <summary>
    /// How to find a state's level in an attribute book: the level in the
    /// States attribute that has the state (at the date of the book).
    /// </summary>
    /// <param name="attributes">The attribute book (for example the one at the date shown).</param>
    /// <returns>A function giving a state's level, or -1 when no States attribute has it.</returns>
    public static Func<string, int> StateLevelsOf(AttributeBook attributes)
    {
        ArgumentNullException.ThrowIfNull(attributes);
        return stateId =>
        {
            foreach (AttributeDefinition attribute in attributes.Attributes)
            {
                if (attribute.Kind == AttributeKind.States && attribute.FindState(stateId) != null)
                {
                    return attribute.StateLevel(stateId);
                }
            }

            return -1;
        };
    }
}
