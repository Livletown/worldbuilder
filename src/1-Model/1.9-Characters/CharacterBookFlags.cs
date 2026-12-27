// CharacterBookFlags.cs
//
// WHAT: another part of the CharacterBook class ("partial class"): the
// FLAGS of states (format 1.20, spec 2.6), each a picture used by one state
// from a number on (StateFlag.cs):
//   - questions: Flags (every entry), FlagsOf (one state's entries,
//     earliest first), FlagAt (the flag in use at a number);
//   - changes, each giving a NEW book: WithFlag (set, replace or clear one
//     state's flag from one start), WithoutFlagsOfStates (when states are
//     removed).
//
// WHY IN THIS BOOK (and not on the states themselves, subset 1.3): like a
// state value (CharacterBookStates.cs), a flag names its state by ID and is
// dated by a plain number, not by the history's date list ("a new flag
// from a date on", spec 2.6). The book already gives undo and is read at
// a number by everything that shows states at the date shown.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Characters;

/// <summary>The flags part of the book (see the file header).</summary>
public sealed partial class CharacterBook
{
    private readonly List<StateFlag> flags;

    /// <summary>Every flag of every state, in the order they were set in.</summary>
    public IReadOnlyList<StateFlag> Flags
    {
        get { return flags; }
    }

    /// <summary>One state's flags, earliest first ("from the start" before any number).</summary>
    /// <param name="stateId">The state's ID.</param>
    /// <returns>A new list (empty when the state has no flag).</returns>
    public List<StateFlag> FlagsOf(string stateId)
    {
        ArgumentNullException.ThrowIfNull(stateId);
        List<StateFlag> found = flags.FindAll(flag => flag.StateId == stateId);
        found.Sort((a, b) => (a.From ?? double.NegativeInfinity).CompareTo(b.From ?? double.NegativeInfinity));
        return found;
    }

    /// <summary>
    /// The flag a state uses at a number: the entry with the latest start at
    /// or before it ("from the start" counts as the earliest). Example: a
    /// flag from the start and another from 1300 give the first at 1250 and
    /// the second at 1300.
    /// </summary>
    /// <param name="stateId">The state's ID.</param>
    /// <param name="at">The number looked at (minus infinity: only "from the start" counts).</param>
    /// <returns>The flag, or null when the state has none then.</returns>
    public StateFlag? FlagAt(string stateId, double at)
    {
        ArgumentNullException.ThrowIfNull(stateId);

        // A plain walk over every flag: a map has a few hundred flags at
        // most, and the screen asks only for the states it shows.
        StateFlag? best = null;
        foreach (StateFlag flag in flags)
        {
            if (flag.StateId != stateId || !flag.HasBegunAt(at))
            {
                continue;
            }

            // A later start wins; "from the start" (null) is the earliest of all.
            if (best == null || (flag.From != null && (best.From == null || flag.From.Value > best.From.Value)))
            {
                best = flag;
            }
        }

        return best;
    }

    /// <summary>
    /// A copy where one state's flag starting at one number is set
    /// (replacing an entry with the same start) or cleared.
    /// </summary>
    /// <param name="stateId">The state's ID.</param>
    /// <param name="from">The start (null for "from the start").</param>
    /// <param name="fileName">The picture's plain file name, or null to remove the entry with this start.</param>
    /// <returns>The new book.</returns>
    /// <exception cref="ArgumentException">When the name is not a plain flag file name, or the number is not finite.</exception>
    public CharacterBook WithFlag(string stateId, double? from, string? fileName)
    {
        ArgumentException.ThrowIfNullOrEmpty(stateId);
        List<StateFlag> entries = new List<StateFlag>();
        bool placed = false;
        foreach (StateFlag flag in flags)
        {
            if (flag.Matches(stateId, from))
            {
                if (fileName != null)
                {
                    entries.Add(new StateFlag(stateId, from, fileName) { Extras = flag.Extras });  // keeps its place in the list
                }

                placed = true;
                continue;
            }

            entries.Add(flag);
        }

        if (!placed && fileName != null)
        {
            entries.Add(new StateFlag(stateId, from, fileName));
        }

        return WithFlagList(entries);
    }

    /// <summary>
    /// A copy without the flags of the given states (they were removed, in
    /// the same undo step). Flags of states that were already missing (kept
    /// from a file) are not touched.
    /// </summary>
    /// <param name="stateIds">The IDs of the removed states.</param>
    /// <returns>The new book (this book when none of these states has a flag).</returns>
    public CharacterBook WithoutFlagsOfStates(ICollection<string> stateIds)
    {
        ArgumentNullException.ThrowIfNull(stateIds);
        List<StateFlag> kept = flags.FindAll(flag => !stateIds.Contains(flag.StateId));
        return kept.Count == flags.Count ? this : WithFlagList(kept);
    }

    // A new book with another flag list and everything else of this book.
    private CharacterBook WithFlagList(IEnumerable<StateFlag> flagList)
    {
        return new CharacterBook(characters, marriages, lineages, functions, holdings, characterAttributes, stateAttributes, stateValues,
            relationKinds, relations, leagues, flagList, claims);
    }
}
