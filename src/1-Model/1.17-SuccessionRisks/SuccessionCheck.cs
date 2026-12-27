// SuccessionCheck.cs
//
// WHAT: "Succession risks" (0.85.0, the project owner's request): goes through
// the offices of the map and finds foreign inheritances and succession crises.
//   - InYear: what if everyone in office that year left it at once?
//   - InHistory: each time somebody left an office, from the first to the last.
//
// THE YEAR KNOWS NOTHING OF WHAT COMES LATER, except who is alive: a king who is
// known to reign ten more years is looked at as if he left that year.
//
// "HEIR OF TWO REALMS" is looked for only in one year. In history, the same case
// shows at the second inheritance, where the heir already rules the first
// realm; written twice, it would hide the others.
//
// LEFT OUT: an office whose state is no longer on the map; a reign without an
// end (nobody succeeds yet); a reign of 0 years; someone who goes on in the
// same office at once with another holding.
//
// CO-RULERS: when one of two kings dies, the other may be his heir, and then nothing
// is in danger. In a council, whoever already has a seat cannot take a second one.

using System;
using System.Collections.Generic;
using System.Threading;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Model.SuccessionRisks;

/// <summary>Finds the successions of a map and what may go wrong in them (see the file header).</summary>
public sealed class SuccessionCheck
{
    private readonly CharacterBook book;
    private readonly Realms realms;
    private readonly CheckChoices choices;

    private SuccessionCheck(CharacterBook book, TimedAttributes timed, CheckChoices choices)
    {
        this.book = book;
        this.choices = choices;
        realms = new Realms(timed);
    }

    /// <summary>
    /// The successions that would follow if everyone in office left it in one year.
    /// Example: <c>SuccessionCheck.InYear(editor.Characters, editor.Timed, CheckChoices.Usual, 1066)</c>.
    /// </summary>
    /// <param name="book">The characters, offices and holdings.</param>
    /// <param name="timed">The states and the dates.</param>
    /// <param name="choices">The law, the age of majority and which offices.</param>
    /// <param name="year">The number, on the history's scale.</param>
    /// <param name="stop">Stops the work when its result is no longer wanted.</param>
    /// <returns>Every succession, those without a warning included, in the order of the offices.</returns>
    /// <exception cref="OperationCanceledException">When it was stopped.</exception>
    public static List<Succession> InYear(CharacterBook book, TimedAttributes timed, CheckChoices choices, double year, CancellationToken stop = default)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(timed);
        ArgumentNullException.ThrowIfNull(choices);
        SuccessionCheck check = new SuccessionCheck(book, timed, choices);
        List<Succession> found = new List<Succession>();
        foreach (StateFunction office in check.OfficesToLookAt())
        {
            foreach (Character holder in book.HoldersAt(office.Id, year))
            {
                stop.ThrowIfCancellationRequested();
                found.Add(check.Judge(office, new Vacancy(office.Id, holder, year), inHistory: false));
            }
        }

        return check.WithHeirsOfTwoRealms(found);
    }

    /// <summary>Every succession of history, in the order of time.</summary>
    /// <param name="book">The characters, offices and holdings.</param>
    /// <param name="timed">The states and the dates.</param>
    /// <param name="choices">The law, the age of majority and which offices.</param>
    /// <param name="stop">Stops the work when its result is no longer wanted: a long history may take seconds.</param>
    /// <returns>Every succession, those without a warning included.</returns>
    /// <exception cref="OperationCanceledException">When it was stopped.</exception>
    public static List<Succession> InHistory(CharacterBook book, TimedAttributes timed, CheckChoices choices, CancellationToken stop = default)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(timed);
        ArgumentNullException.ThrowIfNull(choices);
        SuccessionCheck check = new SuccessionCheck(book, timed, choices);
        List<Succession> found = new List<Succession>();
        foreach (StateFunction office in check.OfficesToLookAt())
        {
            HashSet<(string HolderId, double Last)> seen = new HashSet<(string HolderId, double Last)>();  // two holdings of one person may end together
            foreach (Holding holding in book.HoldingsInOrder(office.Id))
            {
                stop.ThrowIfCancellationRequested();
                Character? holder = book.Find(holding.CharacterId);
                double? last = holder == null ? null : holding.LastNumber(holder);
                bool goesOn = last != null && book.HoldersAt(office.Id, last.Value).Exists(person => person.Id == holder!.Id);
                if (holder != null && last != null && (holding.Start ?? double.NegativeInfinity) < last.Value && !goesOn && seen.Add((holder.Id, last.Value)))
                {
                    found.Add(check.Judge(office, new Vacancy(office.Id, holder, last.Value), inHistory: true));
                }
            }
        }

        return BloodLine.StableSort(found, (a, b) => a.Seat.At.CompareTo(b.Seat.At));
    }

    // The offices of states that are still on the map.
    private List<StateFunction> OfficesToLookAt()
    {
        List<StateFunction> offices = new List<StateFunction>();
        foreach (StateFunction office in book.Functions)
        {
            if ((office.IsHeadOfState || !choices.RulersOnly) && realms.Find(office.StateId) != null)
            {
                offices.Add(office);
            }
        }

        return offices;
    }

    // Works out the line of one succession and all its warnings but "heir of two realms".
    private Succession Judge(StateFunction office, Vacancy seat, bool inHistory)
    {
        HashSet<string> leftOut = OthersInOffice(office, seat);
        List<Character> line = NextHolder.LineOf(book, seat, choices.Law, new SeededRandom(1), leftOut);
        Holding? next = inHistory && office.Seats == 1 ? Aftermath.Next(book, seat) : null;
        Succession succession = new Succession(realms.Find(office.StateId)!, office, seat, line, book.Find(next?.CharacterId));

        List<SuccessionWarning> foreign = new List<SuccessionWarning>();
        List<SuccessionWarning> crisis = new List<SuccessionWarning>();
        Character? taker = succession.Taker;
        double takenAt = next == null ? seat.At : Math.Max(seat.At, Aftermath.ComesAt(book, next));
        if (succession.Heir != null)
        {
            foreign.AddRange(ForeignTies.Of(book, realms, succession, succession.Heir, succession.Heir.Id == taker?.Id ? takenAt : seat.At));
        }

        if (taker != null && taker.Id != succession.Heir?.Id && taker.Id != seat.Before.Id)
        {
            foreign.AddRange(ForeignTies.Of(book, realms, succession, taker, takenAt));
        }

        CrisisSigns signs = new CrisisSigns(book, succession, choices, leftOut);
        crisis.AddRange(signs.OfHeir());
        foreach ((Character rival, string claim) in signs.Rivals())
        {
            crisis.Add(new SuccessionWarning(WarningKind.RivalClaim,
                KinWords.Describe(book, rival, seat.Before, seat.At) + ", would inherit " + claim + "."));
            foreach (StateFunction abroad in ForeignTies.OfficesAbroad(book, realms, succession, rival, seat.At))
            {
                if (abroad.IsHeadOfState)
                {
                    foreign.Add(new SuccessionWarning(WarningKind.ForeignClaim,
                        book.WholeNameOf(rival) + ", who has a rival claim, rules " + realms.Find(abroad.StateId)!.Name + "."));
                }
            }
        }

        if (inHistory)
        {
            foreach (SuccessionWarning? warning in new[] { Aftermath.PassedOver(book, succession), Aftermath.Empty(book, seat) })
            {
                if (warning != null)
                {
                    crisis.Add(warning);
                }
            }
        }

        foreign.AddRange(crisis);
        return succession with { Warnings = foreign };
    }

    // In a council, those who keep their seat. A co-ruler stays in the line (see
    // the file header). In an office of one seat nobody else should be there; when dates overlap by mistake, the
    // other one is who took it, and must stay in the line.
    private HashSet<string> OthersInOffice(StateFunction office, Vacancy seat)
    {
        HashSet<string> others = new HashSet<string>(StringComparer.Ordinal);
        if (office.Seats == 1 || office.IsHeadOfState)
        {
            return others;
        }

        foreach (Holding holding in book.HoldingsOf(office.Id))
        {
            Character? holder = book.Find(holding.CharacterId);
            bool started = holding.Start == null || holding.Start.Value < seat.At;
            if (holder != null && started && (holding.LastNumber(holder) ?? double.PositiveInfinity) > seat.At)
            {
                others.Add(holder.Id);
            }
        }

        return others;
    }

    // Adds a warning to each heir of a ruler who is the heir of another realm's ruler as well.
    private List<Succession> WithHeirsOfTwoRealms(List<Succession> successions)
    {
        List<Succession> marked = new List<Succession>();
        foreach (Succession one in successions)
        {
            List<SuccessionWarning> warnings = new List<SuccessionWarning>();
            foreach (Succession other in successions)
            {
                bool sameHeir = one.Heir != null && one.Heir.Id == other.Heir?.Id && one.Office.IsHeadOfState && other.Office.IsHeadOfState;
                bool sameRuler = one.Seat.Before.Id == other.Seat.Before.Id;  // both states have one ruler already
                if (sameHeir && !sameRuler && realms.AreForeign(one.State.Id, other.State.Id, one.Seat.At))
                {
                    warnings.Add(new SuccessionWarning(WarningKind.HeirOfTwoRealms,
                        book.WholeNameOf(one.Heir!) + " is also the heir of " + other.State.Name + "."));
                }
            }

            warnings.AddRange(one.Warnings);
            marked.Add(one with { Warnings = warnings });
        }

        return marked;
    }
}
