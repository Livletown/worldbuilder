// SuccessionCheck.cs
//
// WHAT: "Succession risks" (0.85.0, the project owner's request): goes through
// the successions that are on the map (Handovers.cs), and says which ones were a
// foreign inheritance or a succession crisis, and who already held an office in
// another state (SecondOffices.cs).
//
// WHO IS JUDGED: whoever really took the office. The law says who should have
// taken it: the law saved with the office, or else the usual one chosen by the
// user (CheckChoices).
//
// NOT "WHAT IF" (0.87.0): until 0.86.0 this also asked who would inherit if every
// ruler left office in one year. The project owner took it out for now; its code
// is in the history of the repository (InYear, commit 76ea4d8).
//
// AN EMPTY THRONE: the heir is the one of the day it became free. When somebody else
// was the heir on the day it was taken (the first one had died, a son was born after
// his father's death), they are lawful too.
//
// WHO IS NO LONGER IN LINE: whoever has already left the office alive. They gave it up
// or lost it. When they take it again all the same, they came back, and inherited
// nothing: only an empty throne is told.
//
// LEFT OUT: an office whose state is no longer on the map, and a council (several
// seats, not the head of state): nothing says which newcomer took whose seat.

using System;
using System.Collections.Generic;
using System.Threading;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Model.SuccessionRisks;

/// <summary>Judges the successions of a map (see the file header).</summary>
public sealed class SuccessionCheck
{
    /// <summary>A gap of one year or less may only come from dates written as whole years.</summary>
    internal const double LongestUsualGap = 1;

    private readonly CharacterBook book;
    private readonly Realms realms;
    private readonly CheckChoices choices;

    /// <summary>Prepares it for one book.</summary>
    /// <param name="book">The characters, offices and holdings.</param>
    /// <param name="timed">The states and the dates.</param>
    /// <param name="choices">How to judge.</param>
    internal SuccessionCheck(CharacterBook book, TimedAttributes timed, CheckChoices choices)
    {
        this.book = book;
        this.choices = choices;
        realms = new Realms(timed);
    }

    /// <summary>
    /// Every succession of the map, in the order of time.
    /// Example: <c>SuccessionCheck.Of(editor.Characters, editor.Timed, CheckChoices.Usual)</c>.
    /// </summary>
    /// <param name="book">The characters, offices and holdings.</param>
    /// <param name="timed">The states and the dates.</param>
    /// <param name="choices">The usual law, the age of majority and which offices.</param>
    /// <param name="stop">Stops the work when its result is no longer wanted: a long history may take seconds.</param>
    /// <returns>Every succession, those without a warning included.</returns>
    /// <exception cref="OperationCanceledException">When it was stopped.</exception>
    public static List<Succession> Of(CharacterBook book, TimedAttributes timed, CheckChoices choices, CancellationToken stop = default)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(timed);
        ArgumentNullException.ThrowIfNull(choices);
        SuccessionCheck check = new SuccessionCheck(book, timed, choices);
        List<Succession> found = new List<Succession>();
        foreach (StateFunction office in check.OfficesToLookAt())
        {
            foreach (Handover handover in Handovers.Of(book, office))
            {
                stop.ThrowIfCancellationRequested();
                found.Add(check.Judge(office, handover));
            }
        }

        return BloodLine.StableSort(found, (a, b) => a.TakenAt.CompareTo(b.TakenAt));
    }

    /// <summary>The offices whose successions are judged.</summary>
    /// <returns>A new list.</returns>
    internal List<StateFunction> OfficesToLookAt()
    {
        List<StateFunction> offices = new List<StateFunction>();
        foreach (StateFunction office in book.Functions)
        {
            bool wanted = office.IsHeadOfState || (!choices.RulersOnly && office.Seats == 1);
            if (wanted && realms.Find(office.StateId) != null)
            {
                offices.Add(office);
            }
        }

        return offices;
    }

    /// <summary>The line of one succession, without its warnings.</summary>
    /// <param name="office">The office, whose state is on the map.</param>
    /// <param name="handover">Who left it and who took it.</param>
    /// <returns>The succession.</returns>
    internal Succession WithoutWarnings(StateFunction office, Handover handover)
    {
        Vacancy seat = handover.Seat;
        SuccessionLaw law = office.Law ?? choices.UsualLaw;
        HashSet<string> leftOut = LeftOut(office, seat);
        List<Character> line = NextHolder.LineOf(book, seat, law, new SeededRandom(1), leftOut);
        Succession succession = new Succession(realms.Find(office.StateId)!, office, seat, handover.Taker, handover.At, law, line, seat.At);
        if (!IsLawful(succession) && handover.At > seat.At)
        {
            List<Character> later = NextHolder.LineOf(book, seat with { At = handover.At }, law, new SeededRandom(1), leftOut);
            Succession whenTaken = succession with { Line = later, LineAt = handover.At };
            succession = IsLawful(whenTaken) ? whenTaken : succession;
        }

        return succession;
    }

    /// <summary>The first in line for a succession at a chosen date.</summary>
    /// <param name="succession">A succession, judged perhaps with other people.</param>
    /// <param name="office">Its office.</param>
    /// <returns>The person, or null when nobody is, or when the law names no heir.</returns>
    internal Character? HeirAtTheSameDate(Succession succession, StateFunction office)
    {
        List<Character> line = NextHolder.LineOf(book, succession.SeatOfLine, succession.Law, new SeededRandom(1), LeftOut(office, succession.Seat));
        return succession.Law.NamesAnHeir && line.Count > 0 ? line[0] : null;
    }

    // Co-rulers and former holders: they are not in line.
    private HashSet<string> LeftOut(StateFunction office, Vacancy seat)
    {
        HashSet<string> leftOut = CoRulers(office, seat);
        leftOut.UnionWith(FormerHolders(office, seat));
        return leftOut;
    }

    // Works out the line of one succession and all its warnings.
    private Succession Judge(StateFunction office, Handover handover)
    {
        Vacancy seat = handover.Seat;
        Succession succession = WithoutWarnings(office, handover);
        List<SuccessionWarning> warnings = new List<SuccessionWarning>();
        List<SuccessionWarning> secondOffices = new List<SuccessionWarning>();
        bool cameBack = handover.Taker.Id == seat.Before.Id || FormerHolders(office, seat).Contains(handover.Taker.Id);
        if (!cameBack)
        {
            secondOffices = SecondOffices.Of(book, realms, succession);
            CrisisSigns signs = new CrisisSigns(book, succession, choices.AgeOfMajority, LeftOut(office, seat));
            List<(Character Person, string Claim)> rivals = signs.Rivals();
            warnings.AddRange(ForeignTies.Of(book, realms, succession));
            warnings.AddRange(ForeignTies.OfRivals(book, realms, succession, rivals.ConvertAll(rival => rival.Person)));
            warnings.AddRange(signs.All(rivals));
        }

        SuccessionWarning? empty = EmptyThrone(succession);
        if (empty != null)
        {
            warnings.Add(empty);
        }

        return succession with { Warnings = warnings, SecondOffices = secondOffices };
    }

    /// <summary>Whether the one who took it is the heir, or one of those who could be elected.</summary>
    /// <param name="one">The succession.</param>
    /// <returns>True or false.</returns>
    internal static bool IsLawful(Succession one)
    {
        return one.Law.NamesAnHeir ? one.Heir?.Id == one.Taker.Id : new List<Character>(one.Line).Exists(person => person.Id == one.Taker.Id);
    }

    // Those who rule beside the one who leaves, and stay: they need no second seat.
    private HashSet<string> CoRulers(StateFunction office, Vacancy seat)
    {
        HashSet<string> others = new HashSet<string>(StringComparer.Ordinal);
        if (office.Seats == 1)
        {
            return others;  // when dates overlap by mistake, the other one is who took it, and must stay in the line
        }

        foreach (Handovers.Reign reign in Handovers.ReignsOf(book, office.Id))
        {
            if (reign.Comes < seat.At && reign.Leaves > seat.At)
            {
                others.Add(reign.Holder.Id);
            }
        }

        return others;
    }

    // Those who had left the office before (see the file header).
    private HashSet<string> FormerHolders(StateFunction office, Vacancy seat)
    {
        HashSet<string> former = new HashSet<string>(StringComparer.Ordinal);
        foreach (Handovers.Reign reign in Handovers.ReignsOf(book, office.Id))
        {
            if (reign.Leaves <= seat.At && reign.Holder.Id != seat.Before.Id)
            {
                former.Add(reign.Holder.Id);
            }
        }

        return former;
    }

    // "Empty throne": nobody held the office for more than a year.
    private SuccessionWarning? EmptyThrone(Succession succession)
    {
        double from = succession.Seat.At;
        if (succession.TakenAt - from <= LongestUsualGap || book.HoldersAt(succession.Office.Id, from).Count > 0)
        {
            return null;
        }

        return new SuccessionWarning(WarningKind.EmptyThrone,
            "Nobody held the office from " + CharacterDate.NumberText(from) + " to " + CharacterDate.NumberText(succession.TakenAt) + ".");
    }
}
