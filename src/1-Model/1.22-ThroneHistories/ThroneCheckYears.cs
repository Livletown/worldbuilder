// ThroneCheckYears.cs
//
// WHAT: another part of the ThroneCheck class ("partial class"): the YEARS of an
// event. First alone (inside the history, an end after the beginning), then with
// the other events (two in one year, one in a time without a ruler).
//
// WHICH EVENTS STAND IN THE WAY: only those that can happen themselves. A republic
// with a wrong year is refused, so its years without a ruler do not count: "the
// others still happen" is what the wiki promises.

using System;
using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.MainLines;

namespace Worldbuilder.Model.ThroneHistories;

/// <summary>Checks the years of the events (see the file header).</summary>
public static partial class ThroneCheck
{
    /// <summary>As <see cref="OwnProblem"/>, without looking at the line that takes the throne.</summary>
    /// <param name="request">The request.</param>
    /// <param name="one">The event.</param>
    /// <returns>A sentence, or null.</returns>
    internal static string? ProblemWithoutLines(ThroneRequest request, ThroneEvent one)
    {
        return OwnYearProblem(request.Plan, one) ?? KindProblem(request.Settings, one) ?? OwnFateProblem(request, one);
    }

    /// <summary>True when no other event is written for the same year.</summary>
    /// <param name="request">The request.</param>
    /// <param name="one">The event, which is in the plan.</param>
    /// <returns>True or false.</returns>
    internal static bool IsAloneInItsYear(ThroneRequest request, ThroneEvent one)
    {
        return request.Plan.Events.Count(other => other.Year == one.Year) == 1;
    }

    /// <summary>Why an event is impossible by itself: whatever happens in the same years, votes aside.</summary>
    /// <param name="request">The request.</param>
    /// <param name="one">The event.</param>
    /// <returns>A sentence, or null.</returns>
    internal static string? OwnProblem(ThroneRequest request, ThroneEvent one)
    {
        return ProblemWithoutLines(request, one) ?? ClaimantLines.Problem(request, one);
    }

    private static string? OwnYearProblem(ThronePlan plan, ThroneEvent one)
    {
        if (!(one.Year > plan.From && one.Year < plan.Until))
        {
            return "The year must be between " + Year(plan.From) + " and " + Year(plan.Until) + ".";
        }

        bool endsInside = one.EmptyUntil > one.Year && one.EmptyUntil < plan.Until;  // false for a year that is missing or not a number
        if (one.Kind == ThroneEventKind.Interregnum && !endsInside)
        {
            return "The interregnum must end after " + Year(one.Year) + " and before " + Year(plan.Until) + ".";
        }

        if (one.Kind == ThroneEventKind.NoThrone && one.EmptyUntil != null && !endsInside)
        {
            return "The throne must come back after " + Year(one.Year) + " and before " + Year(plan.Until) + ". Leave this year empty if it never happens.";
        }

        return null;
    }

    private static string? OwnFateProblem(ThroneRequest request, ThroneEvent one)
    {
        bool nobodyClaims = one.Kind == ThroneEventKind.NoThrone && !request.Settings.Law.StaysInFamily;
        bool needsNoYear = one.Fate is LawfulFate.Accepts or LawfulFate.GoesOn || (one.Fate == LawfulFate.DiesOut && one.FateYear == null);
        if (!one.MayLeaveClaims || nobodyClaims || needsNoYear)
        {
            return null;
        }

        double claimedFrom = one.Kind == ThroneEventKind.NoThrone ? one.Year : one.TakenFrom;
        if (one.FateYear > claimedFrom && one.FateYear < request.Plan.Until)
        {
            return null;
        }

        // Also for a year that is missing or not a number.
        string what = one.Fate switch
        {
            LawfulFate.Returns => "The line that loses the throne returns",
            LawfulFate.GivesUp => "The line that loses the throne gives up",
            _ => "The line that loses the throne dies out",
        };
        return what + " in a year after " + Year(claimedFrom) + " and before " + Year(request.Plan.Until) + ".";
    }

    private static string? ProblemWithOthers(ThroneRequest request, ThroneEvent one)
    {
        List<ThroneEvent> others = request.Plan.Events.Where(other => !ReferenceEquals(other, one)).ToList();
        if (others.Exists(other => other.Year == one.Year))
        {
            return "Two events happen in " + Year(one.Year) + ": give them different years.";
        }

        List<ThroneEvent> withoutRuler = TimesWithoutRuler(request);
        ThroneEvent? before = withoutRuler.Find(other => one.Year > other.Year && one.Year <= other.TakenFrom);
        if (before != null)
        {
            return double.IsInfinity(before.TakenFrom)
                ? "There is no ruler after " + Year(before.Year) + ": " + EventWords.InsteadOfThrone(before) + " has no end."
                : "Nobody rules from " + Year(before.Year) + " to " + Year(before.TakenFrom) + ".";
        }

        if (one.Fate != LawfulFate.Returns || !one.MayLeaveClaims)
        {
            return null;
        }

        // The return of the lawful line is one more thing that happens to the throne.
        double back = one.FateYear!.Value;
        if (others.Exists(other => other.Year == back))
        {
            return "Another event happens in " + Year(back) + ": the return needs another year.";
        }

        if (withoutRuler.Exists(other => !ReferenceEquals(other, one) && back > other.Year && back <= other.TakenFrom))
        {
            return "The throne is empty in " + Year(back) + ": the return needs another year.";
        }

        return others.Exists(other => other.Fate == LawfulFate.Returns && other.MayLeaveClaims && other.FateYear == back)
            ? "Two lines return in " + Year(back) + ": give them different years."
            : null;
    }

    // The events that leave the throne empty for some time, by year; only those that can happen (see the file header).
    private static List<ThroneEvent> TimesWithoutRuler(ThroneRequest request)
    {
        List<ThroneEvent> found = new List<ThroneEvent>();
        double emptyUntil = double.NegativeInfinity;
        foreach (ThroneEvent one in request.Plan.Events.Where(one => one.TakenFrom > one.Year).OrderBy(one => one.Year))
        {
            if (IsAloneInItsYear(request, one) && one.Year > emptyUntil && OwnProblem(request, one) == null && ClaimantLines.MayHaveLostIt(request, one))
            {
                found.Add(one);
                emptyUntil = one.TakenFrom;
            }
        }

        return found;
    }
}
