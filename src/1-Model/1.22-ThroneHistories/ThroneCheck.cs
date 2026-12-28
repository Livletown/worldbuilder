// ThroneCheck.cs
//
// WHAT: says beforehand what is impossible in a plan, in plain sentences: for the
// whole plan (an office somebody already holds in these years), and for
// each event (a child ruler where the law elects the rulers). The window shows the
// second kind beside the event itself.
//
// WHAT CANNOT BE KNOWN BEFOREHAND (nobody of a dynasty of the map is
// alive that year, a ruler of the map who will not die) is said afterwards, in
// the outcome of the event (ThroneHistory.cs).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.MainLines;

namespace Worldbuilder.Model.ThroneHistories;

/// <summary>Finds what is impossible (see the file header).</summary>
public static class ThroneCheck
{
    /// <summary>The longest history made at once, in years (inferred: some hundred rulers).</summary>
    public const int MostYears = 3000;

    /// <summary>Why the whole plan is impossible, events left out.</summary>
    /// <param name="request">The request.</param>
    /// <returns>A sentence, or null when it can be made.</returns>
    public static string? Problem(ThroneRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ThronePlan plan = request.Plan;
        StateFunction? office = plan.NewOffice ?? request.Book.FindFunction(plan.OfficeId);
        if (office == null)
        {
            return "Choose an office first.";
        }

        if (plan.Until - plan.From < 1)
        {
            return "The last year must come after the first one.";
        }

        if (plan.Until - plan.From > MostYears)
        {
            return "This is more than " + MostYears + " years: make them in several parts.";
        }

        if (office.Seats > 1)
        {
            return office.ShownName + " has " + office.Seats + " seats. A throne has one: change the seats in the Offices window.";
        }

        return HolderInTheWay(request.Book, plan) ?? FirstRulerProblem(request);
    }

    /// <summary>Why one event is impossible.</summary>
    /// <param name="request">The request; the event must be in its plan.</param>
    /// <param name="one">The event.</param>
    /// <returns>A sentence, or null when it can be tried.</returns>
    public static string? Problem(ThroneRequest request, ThroneEvent one)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(one);
        return YearProblem(request.Plan, one) ?? KindProblem(request.Settings, one) ?? VoteProblem(request, one) ?? FateProblem(request.Plan, one);
    }

    private static string? YearProblem(ThronePlan plan, ThroneEvent one)
    {
        if (one.Year <= plan.From || one.Year >= plan.Until)
        {
            return "The year must be between " + Year(plan.From) + " and " + Year(plan.Until) + ".";
        }

        if (one.Kind == ThroneEventKind.Interregnum && !(one.EmptyUntil > one.Year && one.EmptyUntil < plan.Until))  // also true for a year that is missing or not a number
        {
            return "The interregnum must end after " + Year(one.Year) + " and before " + Year(plan.Until) + ".";
        }

        if (one.Kind == ThroneEventKind.NoThrone && one.EmptyUntil != null && !(one.EmptyUntil > one.Year && one.EmptyUntil < plan.Until))
        {
            return "The heir must return after " + Year(one.Year) + " and before " + Year(plan.Until) + ". Leave this year empty if it never happens.";
        }

        foreach (ThroneEvent other in plan.Events)
        {
            bool isOther = !ReferenceEquals(other, one);
            if (isOther && other.Year == one.Year)
            {
                return "Two events happen in " + Year(one.Year) + ": give them different years.";
            }

            if (isOther && one.Year > other.Year && one.Year <= other.TakenFrom)
            {
                return double.IsInfinity(other.TakenFrom)
                    ? "There is no ruler after " + Year(other.Year) + ": " + EventWords.InsteadOfThrone(other) + " has no end."
                    : "Nobody rules from " + Year(other.Year) + " to " + Year(other.TakenFrom) + ".";
            }
        }

        return null;
    }

    private static string? KindProblem(LineSettings settings, ThroneEvent one)
    {
        SuccessionLaw law = settings.Law;
        bool aboutTheHeir = one.Kind is ThroneEventKind.ChildRuler or ThroneEventKind.DaughterInherits or ThroneEventKind.DisputedSuccession;
        if (aboutTheHeir && !law.NamesAnHeir)
        {
            return "The law names no heir beforehand: this needs a law that does, such as the eldest child.";
        }

        if (one.Kind == ThroneEventKind.DynastyEnds && !law.FollowsBlood && !law.FollowsDynasty)
        {
            return "With this law the throne does not stay in a dynasty, so its end changes nothing.";
        }

        if (one.Kind == ThroneEventKind.ChildRuler && one.HeirAge < law.YoungestAge)
        {
            return "The law asks for an age of at least " + law.YoungestAge + ".";
        }

        if (one.Kind == ThroneEventKind.ChildRuler && (one.HeirAge < 0 || one.HeirAge >= settings.GrownUpAge))
        {
            return "The child's age must be from 0 to " + (settings.GrownUpAge - 1) + ".";
        }

        if (one.Taker == ThroneTaker.PersonOfMap && one.TakerPersonId == null)
        {
            return "Choose who takes the throne.";
        }

        return one.Taker == ThroneTaker.DynastyOfMap && one.TakerDynastyId == null ? "Choose which dynasty takes the throne." : null;
    }

    // The vote cannot be held, or a party has nobody to stand for it.
    private static string? VoteProblem(ThroneRequest request, ThroneEvent one)
    {
        if (one.Taker != ThroneTaker.ElectionWinner)
        {
            return null;
        }

        string? problem = request.Votes.Problem(one.Vote, one.Year);
        if (problem != null)
        {
            return problem;
        }

        foreach (Party party in request.Votes.PartiesAt(one.Vote, one.Year))
        {
            VoteCamp camp = request.Votes.CampOf(one.Vote!, one.Year, party.Id);
            if ((camp.Taker == ThroneTaker.PersonOfMap && camp.PersonId == null) || (camp.Taker == ThroneTaker.DynastyOfMap && camp.DynastyId == null))
            {
                return "Choose who stands for " + party.Name + ".";
            }
        }

        return null;
    }

    private static string? FateProblem(ThronePlan plan, ThroneEvent one)
    {
        if (!one.MayLeaveClaims || one.Fate is LawfulFate.Accepts or LawfulFate.GoesOn || (one.Fate == LawfulFate.DiesOut && one.FateYear == null))
        {
            return null;
        }

        double claimedFrom = one.Kind == ThroneEventKind.NoThrone ? one.Year : one.TakenFrom;
        if (!(one.FateYear > claimedFrom && one.FateYear < plan.Until))  // also true for a year that is missing or not a number
        {
            string what = one.Fate switch
            {
                LawfulFate.Returns => "The lawful line returns",
                LawfulFate.GivesUp => "The lawful line gives up",
                _ => "The lawful line dies out",
            };
            return what + " in a year after " + Year(claimedFrom) + " and before " + Year(plan.Until) + ".";
        }

        foreach (ThroneEvent other in plan.Events)
        {
            bool isOther = !ReferenceEquals(other, one);
            if (one.Fate == LawfulFate.Returns && isOther && one.FateYear >= other.Year && one.FateYear <= other.TakenFrom)
            {
                string why = one.FateYear == other.Year ? "Another event happens in " : "The throne is empty in ";
                return why + Year(one.FateYear!.Value) + ": the return needs another year.";
            }

            if (one.Fate == LawfulFate.Returns && isOther && other.Fate == LawfulFate.Returns && other.MayLeaveClaims && other.FateYear == one.FateYear)
            {
                return "Two lines return in " + Year(one.FateYear!.Value) + ": give them different years.";
            }
        }

        return null;
    }

    // Somebody who already holds the office in these years.
    private static string? HolderInTheWay(CharacterBook book, ThronePlan plan)
    {
        foreach (Holding holding in book.HoldingsInOrder(plan.OfficeId))
        {
            Character? holder = book.Find(holding.CharacterId);
            if (holder == null)
            {
                continue;
            }

            double start = holding.Start ?? holder.Birth.Number ?? double.NegativeInfinity;
            double? last = holding.LastNumber(holder);
            if (start >= plan.Until || (last != null && last <= plan.From))
            {
                continue;
            }

            return last == null
                ? book.ShortNameOf(holder) + " is still in office: give them a last year, or a year of death, first."
                : book.ShortNameOf(holder) + " holds this office from " + holding.NumbersInWords.Replace("from ", "", StringComparison.Ordinal)
                    + ": choose years when it is free.";
        }

        return null;
    }

    private static string? FirstRulerProblem(ThroneRequest request)
    {
        ThronePlan plan = request.Plan;
        if (plan.First == FirstRuler.HeirOfTheLast)
        {
            Vacancy? vacancy = LastBefore(request.Book, plan);
            return vacancy == null ? "Nobody held this office before " + Year(plan.From) + ": choose a new dynasty or a person of the map." : null;
        }

        if (plan.First != FirstRuler.PersonOfMap)
        {
            return null;
        }

        Character? person = request.Book.Find(plan.FirstPersonId);
        if (person == null)
        {
            return "Choose who rules first.";
        }

        if (person.Birth.Number == null)
        {
            return request.Book.ShortNameOf(person) + " has no year of birth: give them one first.";
        }

        return LifeSpan.IsAliveAt(person, plan.From) ? null : request.Book.ShortNameOf(person) + " is not alive in " + Year(plan.From) + ".";
    }

    /// <summary>The last holder before the first year, as someone to succeed.</summary>
    /// <param name="book">The characters.</param>
    /// <param name="plan">The plan.</param>
    /// <returns>The vacancy, or null when nobody held the office before.</returns>
    internal static Vacancy? LastBefore(CharacterBook book, ThronePlan plan)
    {
        Vacancy? latest = null;
        double latestEnd = double.NegativeInfinity;
        foreach (Holding holding in book.HoldingsInOrder(plan.OfficeId))
        {
            Character? holder = book.Find(holding.CharacterId);
            double? last = holder == null ? null : holding.LastNumber(holder);
            if (last != null && last <= plan.From && last >= latestEnd)
            {
                latestEnd = last.Value;
                latest = new Vacancy(plan.OfficeId, holder!, plan.From);
            }
        }

        return latest;
    }

    private static string Year(double number)
    {
        return CharacterDate.NumberText(number);
    }
}
