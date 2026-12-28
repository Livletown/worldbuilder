// EventSuggester.cs
//
// WHAT: draws events for a throne ("Suggest events", the project owner's wish:
// the list of events is written by hand OR generated, and stays editable). It
// draws kinds the law allows and years with room between them.
//
// HOW MANY: one for each lifetime or so by default (inferred), so that most
// successions stay calm. The kinds have weights: a sudden death is common, a
// dynasty that dies out is rare (inferred, not measured on any real kingdom).
//
// THE EVENTS ALREADY IN THE LIST STAY: new ones keep away from them.

using System;
using System.Collections.Generic;
using System.Globalization;
using Worldbuilder.Model.Generators;

namespace Worldbuilder.Model.ThroneHistories;

/// <summary>Draws events (see the file header).</summary>
public static class EventSuggester
{
    // Each kind as many times as it should come out of fourteen draws.
    private static readonly ThroneEventKind[] Bag =
    {
        ThroneEventKind.SuddenDeath, ThroneEventKind.ChildRuler, ThroneEventKind.ChildRuler, ThroneEventKind.DaughterInherits,
        ThroneEventKind.DaughterInherits, ThroneEventKind.DisputedSuccession, ThroneEventKind.DisputedSuccession, ThroneEventKind.Coup,
        ThroneEventKind.Coup, ThroneEventKind.DynastyEnds, ThroneEventKind.Abdication, ThroneEventKind.Interregnum, ThroneEventKind.Election,
        ThroneEventKind.NoThrone,
    };

    /// <summary>How many events suit the length of a history.</summary>
    /// <param name="request">The request.</param>
    /// <returns>1 or more.</returns>
    public static int UsualCount(ThroneRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        double years = request.Plan.Until - request.Plan.From;
        return Math.Max(1, (int)Math.Round(years / request.Settings.Numbers.LifespanMax));
    }

    /// <summary>Draws events that can be added to the plan.</summary>
    /// <param name="request">The request, with the events already in the list.</param>
    /// <param name="count">How many to draw.</param>
    /// <param name="random">The random numbers.</param>
    /// <returns>The new events, by year; fewer than asked when there is no room left.</returns>
    public static List<ThroneEvent> Suggest(ThroneRequest request, int count, SeededRandom random)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(random);
        ThronePlan plan = request.Plan;
        List<ThroneEvent> added = new List<ThroneEvent>();
        List<ThroneEventKind> bag = BagWithout(plan.Events);
        int apart = Math.Max(1, request.Settings.Numbers.LifespanMin / 2);
        for (int draw = 0; draw < count * 50 && added.Count < count; draw++)
        {
            int first = (int)Math.Ceiling(plan.From) + apart;
            int last = (int)Math.Floor(plan.Until) - (apart / 2);
            if (first > last)
            {
                break;
            }

            int year = random.Between(first, last);
            ThroneEvent one = Dressed(ThroneEvent.Of(bag[random.NextBelow(bag.Count)], year), request, random) with
            {
                Id = "ev-" + random.NextBelow(int.MaxValue).ToString(CultureInfo.InvariantCulture),  // so that a later event can bring its line back
            };
            one = WithClaimants(one, request with { Plan = plan }, random);
            if (plan.Events.Count > 0 && new List<ThroneEvent>(plan.Events).Exists(other => TooNear(other, one, apart)))
            {
                continue;
            }

            ThroneRequest with = request with { Plan = plan with { Events = new List<ThroneEvent>(plan.Events) { one } } };
            if (ThroneCheck.Problem(with, one) == null && OthersStillHappen(request with { Plan = plan }, with))
            {
                added.Add(one);
                plan = with.Plan;
                bag = BagWithout(plan.Events);
            }
        }

        added.Sort((a, b) => a.Year.CompareTo(b.Year));
        return added;
    }

    // Now and then a line that lost the throne before takes it back.
    private static ThroneEvent WithClaimants(ThroneEvent one, ThroneRequest request, SeededRandom random)
    {
        if (!random.Chance(50))
        {
            return one;
        }

        if (one.Kind != ThroneEventKind.Coup)
        {
            return ClaimantLines.WithUsualReturn(request, one);
        }

        List<ClaimantLine> lines = ClaimantLines.For(request, one);
        return lines.Count == 0 ? one : one with { Taker = ThroneTaker.ClaimantLine, TakerLineId = lines[random.NextBelow(lines.Count)].Id };
    }

    // A long time without a ruler must not swallow an event that could happen before.
    private static bool OthersStillHappen(ThroneRequest before, ThroneRequest with)
    {
        foreach (ThroneEvent other in before.Plan.Events)
        {
            if (ThroneCheck.Problem(before, other) == null && ThroneCheck.Problem(with, other) != null)
            {
                return false;
            }
        }

        return true;
    }

    // The kinds not in the list yet, so that a history is not three coups; all of them once each was used.
    private static List<ThroneEventKind> BagWithout(IReadOnlyList<ThroneEvent> used)
    {
        List<ThroneEventKind> bag = new List<ThroneEventKind>(Bag);
        foreach (ThroneEvent one in used)
        {
            bag.RemoveAll(kind => kind == one.Kind);
        }

        return bag.Count == 0 ? new List<ThroneEventKind>(Bag) : bag;
    }

    // The answers that are not the usual ones, now and then.
    private static ThroneEvent Dressed(ThroneEvent one, ThroneRequest request, SeededRandom random)
    {
        int youngest = Math.Max(0, request.Settings.Law.YoungestAge);
        int oldest = Math.Max(youngest, request.Settings.GrownUpAge - 2);
        int life = request.Settings.Numbers.LifespanMin;
        ThroneEvent dressed = one with
        {
            HeirAge = random.Between(Math.Min(youngest + 1, oldest), oldest),
            EmptyUntil = one.Kind switch
            {
                ThroneEventKind.Interregnum => one.Year + random.Between(1, Math.Max(2, request.Settings.FewYears * 3)),
                ThroneEventKind.NoThrone => one.Year + random.Between(Math.Max(1, life / 4), life * 3 / 2),
                _ => null,
            },
            Reason = one.Kind == ThroneEventKind.NoThrone && random.Chance(50) ? NoThroneReason.Republic : NoThroneReason.Occupation,
            RulerLives = random.Chance(40),
        };
        if (one.Kind is not (ThroneEventKind.Coup or ThroneEventKind.DisputedSuccession))
        {
            return dressed;
        }

        dressed = dressed with { Taker = random.Chance(50) ? ThroneTaker.Relative : ThroneTaker.NewDynasty };
        int fate = random.NextBelow(5);
        double later = one.Year + random.Between(life / 4, life * 3 / 2);
        return fate switch
        {
            0 => dressed with { Fate = LawfulFate.Accepts },
            1 when later < request.Plan.Until => dressed with { Fate = LawfulFate.Returns, FateYear = later },
            2 when later < request.Plan.Until => dressed with { Fate = LawfulFate.GivesUp, FateYear = later },
            3 => dressed with { Fate = LawfulFate.GoesOn },
            _ => dressed with { Fate = LawfulFate.DiesOut },
        };
    }

    private static bool TooNear(ThroneEvent one, ThroneEvent other, int apart)
    {
        bool returnsNear = (one.Fate == LawfulFate.Returns && Near(one.FateYear, other.Year, apart / 4))
            || (other.Fate == LawfulFate.Returns && Near(other.FateYear, one.Year, apart / 4));
        return Near(one.Year, other.Year, apart) || Near(one.TakenFrom, other.Year, apart) || Near(other.TakenFrom, one.Year, apart) || returnsNear;
    }

    private static bool Near(double? one, double other, int apart)
    {
        return one != null && Math.Abs(one.Value - other) < apart;
    }
}
