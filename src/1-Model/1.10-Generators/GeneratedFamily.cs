// GeneratedFamily.cs
//
// WHAT: what the lineage generator made (spec 5.2), shown in the preview
// before anything is added to the map: the new people, their marriages,
// the seed that made them, and a "slot" for each person.
//
// SLOTS: a slot says WHERE in the family a person stands, the same way on
// every try, so that "Try again" can keep the people the user locked:
//   - "S" is the founder's spouse, when the generator made one;
//   - "1", "2", ... are the couple's 1st, 2nd... child;
//   - "2.1" is the 1st child of the 2nd child; "2.1.3" goes one level deeper;
//   - "2s" is the spouse of the 2nd child (and the other parent of "2.1").
// The founder (an existing character) has no slot: they are never made.
// A spouse chosen among the map's own characters (0.77.0) has a slot like
// any spouse, but is listed in Joined, not in People: "Keep" adds only
// their marriage.
//
// LOCKING (spec 5.2 "Lock people"): a locked person is kept by "Try
// again". A person cannot be kept without the family that leads to them,
// so locking someone also locks their parents' slots up to the founder,
// and their parents' spouses (see Expand).
//
// A family is never changed after it is made.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Model.Generators;

/// <summary>The people made by one run of the lineage generator (see the file header).</summary>
public sealed class GeneratedFamily
{
    /// <summary>The slot of the founder's spouse, when the generator made one.</summary>
    public const string FounderSpouseSlot = "S";

    private readonly Dictionary<string, Character> bySlot;
    private readonly Dictionary<string, string> slotById;
    private readonly Dictionary<string, Marriage> marriageBySlot;

    /// <summary>Gathers the result of a run (called by LineageGenerator).</summary>
    /// <param name="seed">The seed used.</param>
    /// <param name="settings">The numbers used (checked).</param>
    /// <param name="founderId">The founder's ID (an existing character).</param>
    /// <param name="people">The new people with their slots, parents before children.</param>
    /// <param name="joined">The map's own characters who marry into the family, with their slots.</param>
    /// <param name="marriages">The new marriages with the slot of the descendant who married ("" for the founder).</param>
    /// <param name="lineages">The new lineages of some of the spouses.</param>
    /// <param name="preview">The map's characters with the new people and marriages added, for the preview.</param>
    /// <param name="note">A remark for the user, or "" (for example "Stopped at 5,000 people").</param>
    public GeneratedFamily(long seed, LineageSettings settings, string founderId,
        IReadOnlyList<(string Slot, Character Person)> people, IReadOnlyList<(string Slot, Character Person)> joined,
        IReadOnlyList<(string Slot, Marriage Marriage)> marriages, IReadOnlyList<Lineage> lineages,
        CharacterBook preview, string note)
    {
        ArgumentNullException.ThrowIfNull(people);
        ArgumentNullException.ThrowIfNull(joined);
        ArgumentNullException.ThrowIfNull(marriages);
        Lineages = lineages ?? throw new ArgumentNullException(nameof(lineages));
        Seed = seed;
        Settings = settings ?? throw new ArgumentNullException(nameof(settings));
        FounderId = founderId ?? throw new ArgumentNullException(nameof(founderId));
        Preview = preview ?? throw new ArgumentNullException(nameof(preview));
        Note = note ?? "";
        bySlot = new Dictionary<string, Character>();
        slotById = new Dictionary<string, string>();
        List<Character> list = new List<Character>();
        foreach ((string slot, Character person) in people)
        {
            bySlot[slot] = person;
            slotById[person.Id] = slot;
            list.Add(person);
        }

        List<Character> joinedList = new List<Character>();
        foreach ((string slot, Character person) in joined)
        {
            bySlot[slot] = person;
            slotById[person.Id] = slot;
            joinedList.Add(person);
        }

        marriageBySlot = new Dictionary<string, Marriage>();
        List<Marriage> marriageList = new List<Marriage>();
        foreach ((string slot, Marriage marriage) in marriages)
        {
            marriageBySlot[slot] = marriage;
            marriageList.Add(marriage);
        }

        People = list;
        Joined = joinedList;
        Marriages = marriageList;
    }

    /// <summary>The seed that made this family (the same seed and numbers make it again).</summary>
    public long Seed { get; }

    /// <summary>The numbers used.</summary>
    public LineageSettings Settings { get; }

    /// <summary>The founder's ID.</summary>
    public string FounderId { get; }

    /// <summary>The new people, parents before children (the order "Keep" adds them in).</summary>
    public IReadOnlyList<Character> People { get; }

    /// <summary>The map's own characters who marry into the family (already in the map, so "Keep" does not add them).</summary>
    public IReadOnlyList<Character> Joined { get; }

    /// <summary>The new marriages.</summary>
    public IReadOnlyList<Marriage> Marriages { get; }

    /// <summary>The new lineages that some of the spouses come from.</summary>
    public IReadOnlyList<Lineage> Lineages { get; }

    /// <summary>The map's characters with the new ones added: what the preview shows.</summary>
    public CharacterBook Preview { get; }

    /// <summary>A remark for the user, or "".</summary>
    public string Note { get; }

    /// <summary>The person in a slot.</summary>
    /// <param name="slot">The slot, for example "2.1".</param>
    /// <returns>The person, or null when this try has nobody there.</returns>
    public Character? InSlot(string slot)
    {
        return bySlot.TryGetValue(slot, out Character? person) ? person : null;
    }

    /// <summary>The slot of a new person, or of someone in Joined.</summary>
    /// <param name="characterId">The person's ID.</param>
    /// <returns>The slot, or null for someone who has no place in this run.</returns>
    public string? SlotOf(string characterId)
    {
        return slotById.TryGetValue(characterId, out string? slot) ? slot : null;
    }

    /// <summary>The new marriage of the descendant in a slot ("" for the founder's).</summary>
    /// <param name="slot">The descendant's slot.</param>
    /// <returns>The marriage, or null.</returns>
    public Marriage? MarriageOf(string slot)
    {
        return marriageBySlot.TryGetValue(slot, out Marriage? marriage) ? marriage : null;
    }

    /// <summary>
    /// The slots to keep when some people are locked: the locked ones, every
    /// slot from them up to the founder, and the spouse of each of those
    /// (the other parent of the next one down). See the file header.
    /// </summary>
    /// <param name="locked">The slots the user locked.</param>
    /// <returns>All the slots to keep. Example: {"2.1"} gives {"2.1", "2", "2s", "S"}.</returns>
    public static HashSet<string> Expand(IEnumerable<string> locked)
    {
        ArgumentNullException.ThrowIfNull(locked);
        HashSet<string> kept = new HashSet<string>();
        foreach (string slot in locked)
        {
            kept.Add(slot);
            if (slot == FounderSpouseSlot)
            {
                continue;
            }

            // A spouse "2.1s" leads to the descendant "2.1".
            string descendant = slot.EndsWith('s') ? slot.Substring(0, slot.Length - 1) : slot;
            kept.Add(descendant);
            kept.Add(FounderSpouseSlot);  // the other parent of the couple's children
            int dot = descendant.LastIndexOf('.');
            while (dot > 0)
            {
                descendant = descendant.Substring(0, dot);
                kept.Add(descendant);
                kept.Add(descendant + "s");
                dot = descendant.LastIndexOf('.');
            }
        }

        return kept;
    }
}
