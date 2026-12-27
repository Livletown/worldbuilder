// StateFunction.cs
//
// WHAT: one function of a state (spec section 3, format 1.15): "King of
// Runios", "Hand of the King", "Chancellor". Functions tie the two
// engines together: a character HOLDS a function of a state between two
// numbers (Holding.cs).
//   - Id: "fn-..." (StableIds), never changes;
//   - StateId: the state it belongs to (an ID of subset 1.3's states);
//   - Name: what the user calls it;
//   - Seats: how many people may hold it at the same time (1 for a king,
//     2 for co-rulers, 12 for a council). The commands check it (SeatCheck.cs);
//   - IsHeadOfState: the function that rules the state (the owner's
//     choice A5b: one function per state is marked "head of state"). The
//     "Rulers" map modes show its holders;
//   - Parliament: how its parliament view looks (format 1.24,
//     ParliamentLook.cs), useful for a function of several seats;
//   - Law: its law of succession (format 1.36, SuccessionLaw.cs), or none.
//     "Next holder" starts from it, and "Succession risks" judges by it;
//   - NumbersNames: whether holders of the same name are numbered, Harold I
//     and Harold II (format 1.38, RegnalNumbers.cs). NumbersNamesChoice is
//     what the user decided, null for the usual: rulers are, others are not.
//
// WHY EACH STATE HAS ITS OWN FUNCTIONS (the project owner's choice A5):
// there is no shared list; "Hand of the King" of Runios and "Hand of the
// King" of Asa are two functions. The map mode "holders of a function"
// matches them by name (spec 3.1, inferred).
//
// WHY IT LIVES WITH THE CHARACTERS (subset 1.9) AND NOT WITH THE STATES
// (subset 1.3): what matters about a function is who holds it, and the
// holders are characters. Keeping functions in the book of characters
// makes undo free (the whole book is kept, CharacterBook.cs) and lets the
// lineage rule "the higher-ranked parent" see who holds what. The state is
// named by its ID only, like a character's lineage.
//
// A function whose state no longer exists (removed by an older app that
// kept this list unchanged) is kept as it is and simply not used.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Characters;

/// <summary>
/// A function of a state (see the file header).
/// Example: <c>new StateFunction("fn-1", "st-runios", "King of Runios") { IsHeadOfState = true }</c>.
/// </summary>
public sealed record StateFunction
{
    // The field's name in map files (SuccessionJson.cs): a law that this app cannot read is kept under it in Extras.
    private const string LawField = "succession";

    // With more seats a head of state is an assembly, whose members nobody numbers; two seats are co-rulers.
    private const int MostSeatsOfRulers = 2;

    private readonly string name = "";
    private readonly int seats = 1;
    private readonly ParliamentLook parliament = ParliamentLook.Default;

    /// <summary>Creates a function with one seat; set the other fields with an initializer.</summary>
    /// <param name="id">A unique ID, for example from StableIds.NewFunctionId ("fn-...").</param>
    /// <param name="stateId">The ID of the state it belongs to.</param>
    /// <param name="name">The name, for example "King of Runios"; may be empty.</param>
    /// <exception cref="ArgumentException">When an ID is empty.</exception>
    public StateFunction(string id, string stateId, string name)
    {
        ArgumentException.ThrowIfNullOrEmpty(id);
        ArgumentException.ThrowIfNullOrEmpty(stateId);
        Id = id;
        StateId = stateId;
        Name = name;
    }

    /// <summary>The function's unique ID ("fn-...").</summary>
    public string Id { get; }

    /// <summary>The ID of the state it belongs to.</summary>
    public string StateId { get; }

    /// <summary>The name, for example "King of Runios" ("" when none was given).</summary>
    public string Name
    {
        get
        {
            return name;
        }

        init
        {
            ArgumentNullException.ThrowIfNull(value);
            name = value.Trim();
        }
    }

    /// <summary>How many people may hold it at the same time: 1 or more.</summary>
    /// <exception cref="ArgumentOutOfRangeException">When set below 1.</exception>
    public int Seats
    {
        get
        {
            return seats;
        }

        init
        {
            if (value < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(value), "An office has at least one seat.");
            }

            seats = value;
        }
    }

    /// <summary>True for the function that rules the state (at most one per state).</summary>
    public bool IsHeadOfState { get; init; }

    /// <summary>
    /// How its parliament view looks (format 1.24, ParliamentLook.cs): the
    /// layout of its seats and what colours them. Every function has one,
    /// <see cref="ParliamentLook.Default"/> until the user changes it.
    /// </summary>
    /// <exception cref="ArgumentNullException">When set to null.</exception>
    public ParliamentLook Parliament
    {
        get
        {
            return parliament;
        }

        init
        {
            ArgumentNullException.ThrowIfNull(value);
            parliament = value;
        }
    }

    /// <summary>
    /// Its law of succession (format 1.36), the same for all of history; null
    /// until the user chooses one.
    /// </summary>
    public SuccessionLaw? Law { get; init; }

    /// <summary>
    /// The user's own choice to number holders of the same name or not
    /// (format 1.38); null for the usual (see <see cref="NumbersNamesUsually"/>).
    /// </summary>
    public bool? NumbersNamesChoice { get; init; }

    /// <summary>Whether holders are numbered while the user has not chosen: true for a head of state of one or two seats.</summary>
    public bool NumbersNamesUsually
    {
        get { return IsHeadOfState && Seats <= MostSeatsOfRulers; }
    }

    /// <summary>Whether holders of the same name are numbered: Harold I, Harold II (RegnalNumbers.cs).</summary>
    public bool NumbersNames
    {
        get { return NumbersNamesChoice ?? NumbersNamesUsually; }
    }

    /// <summary>Fields written by a newer app version, kept unchanged.</summary>
    public ExtraFields Extras { get; init; } = ExtraFields.None;

    /// <summary>True when the file holds a law that only a newer version of the app knows (it is kept, not followed).</summary>
    public bool HasNewerLaw
    {
        get { return Law == null && Extras.TryGet(LawField, out _); }
    }

    /// <summary>A copy with another law, which also replaces the law of a newer version of the app.</summary>
    /// <param name="law">The law, or null for none.</param>
    /// <returns>The copy.</returns>
    public StateFunction WithLaw(SuccessionLaw? law)
    {
        List<KeyValuePair<string, string>> kept = new List<KeyValuePair<string, string>>(Extras.All);
        kept.RemoveAll(field => field.Key == LawField);
        return this with { Law = law, Extras = kept.Count == Extras.Count ? Extras : new ExtraFields(kept) };
    }

    /// <summary>The name to show: the name, or "(no name)".</summary>
    public string ShownName
    {
        get { return Name.Length > 0 ? Name : "(no name)"; }
    }
}
