// ThroneMaker.cs
//
// WHAT: makes the whole history of a throne (ThronePlan.cs): the first ruler,
// then one stretch after the other up to each event, or to a return of the lawful
// line, and the last stretch to the last year.
//
// ATTEMPTS (see also the README): each stretch is made several times from the same
// beginning, with other random numbers, until one has no fault; else the one
// with the fewest faults is kept. The first ruler belongs to the first stretch, so
// that a founder too young for the first event is drawn again too.

using System;
using System.Collections.Generic;
using System.Threading;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.MainLines;

namespace Worldbuilder.Model.ThroneHistories;

/// <summary>Makes the history of a throne (see the file header).</summary>
public static class ThroneMaker
{
    /// <summary>How many times a stretch is tried at most.</summary>
    public const int MostAttempts = 40;

    /// <summary>Makes the history.</summary>
    /// <param name="request">What is asked for; ThroneCheck must have found no problem. Impossible events are left out.</param>
    /// <param name="stop">Stops the work when the user changes the plan meanwhile.</param>
    /// <returns>The history.</returns>
    /// <exception cref="ArgumentException">When the whole plan is impossible.</exception>
    /// <exception cref="OperationCanceledException">When stopped.</exception>
    public static ThroneHistory Make(ThroneRequest request, CancellationToken stop = default)
    {
        string? problem = ThroneCheck.Problem(request);
        if (problem != null)
        {
            throw new ArgumentException(problem);
        }

        ThronePlan plan = request.Plan;
        List<ThroneEvent> waiting = new List<ThroneEvent>(plan.Events);
        waiting.RemoveAll(one => ThroneCheck.Problem(request, one) != null);
        waiting.Sort((a, b) => a.Year.CompareTo(b.Year));
        LineSettings settings = request.Settings with { Numbers = request.Settings.Numbers.Checked() };
        CharacterBook book = StartBook(request);
        ThroneState state = new ThroneState(new LineWorld(book, settings, new SeededRandom(request.Seed)));
        int stretch = 0;
        while (true)
        {
            ThroneEvent? next = waiting.Count > 0 ? waiting[0] : null;
            ComingBack? back = FirstReturn(state);
            if (back != null && (next == null || back.Year < next.Year))
            {
                state = Best(request, state, stretch, attempt => ComeBack(attempt, plan, back), stop);
            }
            else if (next != null)
            {
                waiting.RemoveAt(0);
                state = Best(request, state, stretch, attempt => new EventMaker(attempt, plan, next).Make(), stop);
            }
            else
            {
                state = Best(request, state, stretch, attempt => LastStretch(attempt, plan), stop);
                return Finish(request, state);
            }

            stretch++;
        }
    }

    private static ThroneState Best(ThroneRequest request, ThroneState from, int stretch, Action<ThroneState> make, CancellationToken stop)
    {
        ThroneState? best = null;
        for (int attempt = 0; attempt < MostAttempts && (best == null || best.World.Faults > 0); attempt++)
        {
            stop.ThrowIfCancellationRequested();

            // Any formula does, as long as each attempt gets its own seed. "unchecked": large numbers may wrap around.
            long seed = unchecked((((request.Seed * 1000003) + stretch) * 1009) + attempt);
            ThroneState state = from.CopyFor(seed);
            if (state.HeadId.Length == 0)
            {
                state.Crown(FirstRulerOf(state.World, request), request.Plan.From, new List<string>());
            }

            make(state);
            if (best == null || state.World.Faults < best.World.Faults)
            {
                best = state;
            }
        }

        return best!;
    }

    private static string FirstRulerOf(LineWorld world, ThroneRequest request)
    {
        ThronePlan plan = request.Plan;
        switch (plan.First)
        {
            case FirstRuler.PersonOfMap:
                return plan.FirstPersonId!;
            case FirstRuler.HeirOfTheLast:
                string before = ThroneCheck.LastBefore(world.Book, plan)!.Before.Id;
                WalkOrder order = new WalkOrder(before, plan.From, plan.From, LineAim.Anything) { OfficeId = plan.OfficeId };
                return LineHeirs.Heir(world, before, plan.From, order)?.Id ?? LineWalker.Invented(world, before, plan.From, order);
            default:
                return ThroneTakers.Founder(world, plan.From, plan.FirstDynastyName, null);
        }
    }

    // The lawful line takes the throne back.
    private static void ComeBack(ThroneState state, ThronePlan plan, ComingBack back)
    {
        LineWorld world = state.World;
        WalkOrder order = new WalkOrder(state.HeadId, state.HeadFrom, back.Year, LineAim.Anything)
        {
            LastHeadDies = world.Random.Chance(60),
            OfficeId = plan.OfficeId,
            HoldOffice = true,
            LeftOut = state.LeftOut,
        };
        LineSpan last = EventMaker.AddReigns(state, LineWalker.Walk(world, order));
        List<string> leftOut = new List<string>(back.LeftOut) { last.PersonId };
        leftOut.Remove(back.PersonId);
        state.Returns.Remove(back);
        state.Crown(back.PersonId, back.Year, leftOut);
    }

    private static void LastStretch(ThroneState state, ThronePlan plan)
    {
        WalkOrder order = new WalkOrder(state.HeadId, state.HeadFrom, plan.Until, LineAim.GrownUpHeir)
        {
            LastHeadDies = !plan.LastStillRules,
            KeepsOffice = plan.LastStillRules,
            OfficeId = plan.OfficeId,
            HoldOffice = true,
            LeftOut = state.LeftOut,
        };
        EventMaker.AddReigns(state, LineWalker.Walk(state.World, order));
    }

    private static ComingBack? FirstReturn(ThroneState state)
    {
        ComingBack? first = null;
        foreach (ComingBack back in state.Returns)
        {
            first = first == null || back.Year < first.Year ? back : first;
        }

        return first;
    }

    private static CharacterBook StartBook(ThroneRequest request)
    {
        ThronePlan plan = request.Plan;
        StateFunction office = plan.NewOffice ?? request.Book.FindFunction(plan.OfficeId)!;
        List<string> people = new List<string>();
        if (plan.FirstPersonId != null)
        {
            people.Add(plan.FirstPersonId);
        }

        request.Book.HoldingsOf(plan.OfficeId).ForEach(holding => people.Add(holding.CharacterId));
        foreach (ThroneEvent one in plan.Events)
        {
            if (one.TakerPersonId != null)
            {
                people.Add(one.TakerPersonId);
            }

            if (one.TakerDynastyId != null)
            {
                request.Book.MembersOf(one.TakerDynastyId).ForEach(member => people.Add(member.Id));
            }
        }

        if (request.Settings.Law.Rule == SuccessionRule.ElectedFromEveryone)
        {
            people.AddRange(System.Linq.Enumerable.Select(request.Book.Characters, person => person.Id));
        }

        return SmallBook.Of(request.Book, people, office);
    }

    private static ThroneHistory Finish(ThroneRequest request, ThroneState state)
    {
        ThronePlan plan = request.Plan;
        CharacterBook book = state.World.Book;
        List<Holding> holdings = book.HoldingsInOrder(plan.OfficeId).FindAll(holding => request.Book.FindHolding(holding.Id) == null);
        BookAdditions additions = new BookAdditions
        {
            Lineages = new List<Lineage>(book.Lineages).FindAll(lineage => request.Book.FindLineage(lineage.Id) == null),
            People = state.World.MadePeople(),
            Marriages = new List<Marriage>(book.Marriages).FindAll(marriage => request.Book.FindMarriage(marriage.Id) == null),
            Offices = plan.NewOffice == null ? new List<StateFunction>() : new List<StateFunction> { plan.NewOffice },
            Holdings = holdings,
            Claims = state.Claims,
            Laws = plan.SaveLaw ? new List<OfficeLaw> { new OfficeLaw(plan.OfficeId, request.Settings.Law) } : new List<OfficeLaw>(),
        };
        List<ThroneSpan> spans = new List<ThroneSpan>(state.Spans);
        spans.Sort((a, b) => a.From != b.From ? a.From.CompareTo(b.From) : b.Rules.CompareTo(a.Rules));
        return new ThroneHistory(request.Seed, additions, additions.AddTo(request.Book), spans, state.Outcomes, state.World.Notes);
    }
}
