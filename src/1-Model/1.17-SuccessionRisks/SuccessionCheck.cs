// SuccessionCheck.cs
//
// WHAT: "Succession risks" (0.85.0, the project owner's request): goes through
// the successions that are on the map (Handovers.cs), and says which ones were a
// foreign inheritance or a succession crisis.
//
// WHO IS JUDGED: whoever really took the office. The law says who should have
// taken it: the law saved with the office, or else the usual one chosen by the
// user (CheckChoices).
//
// NOT "WHAT IF" (0.87.0): until 0.86.0 this also asked who would inherit if every
// ruler left office in one year. The project owner took it out for now; its code
// is in the history of the repository (InYear, commit 76ea4d8).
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

    private List<StateFunction> OfficesToLookAt()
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

    // Works out the line of one succession and all its warnings.
    private Succession Judge(StateFunction office, Handover handover)
    {
        Vacancy seat = handover.Seat;
        SuccessionLaw law = office.Law ?? choices.UsualLaw;
        HashSet<string> leftOut = CoRulers(office, seat);
        List<Character> line = NextHolder.LineOf(book, seat, law, new SeededRandom(1), leftOut);
        Succession succession = new Succession(realms.Find(office.StateId)!, office, seat, handover.Taker, handover.At, law, line);

        List<SuccessionWarning> warnings = new List<SuccessionWarning>();
        bool cameBack = handover.Taker.Id == seat.Before.Id;  // the same ruler, restored: nobody inherited
        if (!cameBack)
        {
            CrisisSigns signs = new CrisisSigns(book, succession, choices.AgeOfMajority, leftOut);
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

        return succession with { Warnings = warnings };
    }

    // Those who rule beside the one who leaves, and stay: they need no second seat.
    private HashSet<string> CoRulers(StateFunction office, Vacancy seat)
    {
        HashSet<string> others = new HashSet<string>(StringComparer.Ordinal);
        if (office.Seats == 1)
        {
            return others;  // when dates overlap by mistake, the other one is who took it, and must stay in the line
        }

        foreach (Holding holding in book.HoldingsOf(office.Id))
        {
            Character? holder = book.Find(holding.CharacterId);
            if (holder != null && Handovers.ComesAt(book, holding) < seat.At && (holding.LastNumber(holder) ?? double.PositiveInfinity) > seat.At)
            {
                others.Add(holder.Id);
            }
        }

        return others;
    }

    // "Empty throne": nobody held the office for more than a year.
    private SuccessionWarning? EmptyThrone(Succession succession)
    {
        const double LongestUsualGap = 1;  // a gap of one year or less may only come from dates written as whole years
        double from = succession.Seat.At;
        if (succession.TakenAt - from <= LongestUsualGap || book.HoldersAt(succession.Office.Id, from).Count > 0)
        {
            return null;
        }

        return new SuccessionWarning(WarningKind.EmptyThrone,
            "Nobody held the office from " + CharacterDate.NumberText(from) + " to " + CharacterDate.NumberText(succession.TakenAt) + ".");
    }
}
