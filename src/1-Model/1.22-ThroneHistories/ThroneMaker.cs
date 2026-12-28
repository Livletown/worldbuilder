// ThroneMaker.cs
//
// WHAT: makes the whole history of a throne (ThronePlan.cs): the first ruler,
// then one stretch after the other up to each event, or to a return of the lawful
// line, and the last stretch to the last year.
//
// ATTEMPTS (see also the README and Attempts.cs): each stretch is made several times from the same
// beginning, with other random numbers, until one has no fault; else the one
// with the fewest faults is kept. The first ruler belongs to the first stretch, so
// that a founder too young for the first event is drawn again too.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.MainLines;

namespace Worldbuilder.Model.ThroneHistories;

/// <summary>Makes the history of a throne (see the file header).</summary>
public static class ThroneMaker
{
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

        DecidedEvents decided = new DecidedEvents(request, stop);
        ThroneHistory history = Make(request with { Plan = request.Plan with { Events = decided.Events } }, decided.Events, stop);
        return history with { Outcomes = decided.AsAsked(new List<EventOutcome>(history.Outcomes)) };
    }

    // The history with these events, by year: all of them can happen.
    private static ThroneHistory Make(ThroneRequest request, IReadOnlyList<ThroneEvent> events, CancellationToken stop)
    {
        ThronePlan plan = request.Plan;
        List<ThroneEvent> waiting = new List<ThroneEvent>(events);
        LineSettings settings = request.Settings with { Numbers = request.Settings.Numbers.Checked() };
        CharacterBook book = StartBook(request);
        ThroneState state = new ThroneState(new LineWorld(request.Book, book, settings, new SeededRandom(request.Seed))
        {
            LastYear = plan.Until,
            Stop = stop,
            Reserved = ReservedPeople(plan),
        });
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
        return Attempts.Best(request.Seed, stretch, seed =>
        {
            ThroneState state = from.CopyFor(seed);
            if (state.HeadId.Length == 0)
            {
                string first = FirstRulerOf(state.World, request);
                DecideChildren(state.World, first, request.Plan.ChildlessFirstId == first);
                state.Crown(first, request.Plan.From, new List<string>(), first);
            }

            make(state);
            return state;
        }, state => state.World.Faults, stop);
    }

    // A first ruler of the map without children gets some, unless the user wants none.
    private static void DecideChildren(LineWorld world, string first, bool staysChildless)
    {
        bool hasChildren = world.Book.ChildrenOf(first, adoptive: false).Count > 0 || world.Book.ChildrenOf(first, adoptive: true).Count > 0;
        if (world.MayChange(first) || hasChildren)
        {
            return;
        }

        world.NeedsChildren = staysChildless ? null : first;
        world.StaysChildless = staysChildless ? first : null;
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

    // A line that lost the throne takes it back.
    private static void ComeBack(ThroneState state, ThronePlan plan, ComingBack back)
    {
        if (state.ThroneIsGone)
        {
            // Nobody has to leave the throne: it is empty.
            state.Returns.Remove(back);
            state.Crown(back.PersonId, back.Year, state.RivalsOf(back.FounderId, back.LeftOut), back.FounderId);
            return;
        }

        LineWorld world = state.World;
        WalkOrder order = new WalkOrder(state.HeadId, state.HeadFrom, back.Year, back.After.RulersFate == LawfulFate.Accepts ? LineAim.Anything : LineAim.GrownUpHeir)
        {
            LastHeadDies = world.Random.Chance(60),
            OfficeId = plan.OfficeId,
            HoldOffice = true,
            LeftOut = state.LeftOut,
            FounderId = state.FounderId,
        };
        LineSpan last = EventMaker.AddReigns(state, LineWalker.Walk(world, order));
        List<string> leftOut = new List<string>(back.LeftOut) { last.PersonId };
        state.Returns.Remove(back);
        ClaimMaker.AfterReturn(state, plan, back, last, order);
        state.Crown(back.PersonId, back.Year, state.RivalsOf(back.FounderId, leftOut), back.FounderId);
    }

    private static void LastStretch(ThroneState state, ThronePlan plan)
    {
        if (state.ThroneIsGone)
        {
            return;  // the throne never comes back: nobody rules any more
        }

        WalkOrder order = new WalkOrder(state.HeadId, state.HeadFrom, plan.Until, LineAim.GrownUpHeir)
        {
            LastHeadDies = !plan.LastStillRules,
            KeepsOffice = plan.LastStillRules,
            OfficeId = plan.OfficeId,
            HoldOffice = true,
            LeftOut = state.LeftOut,
            FounderId = state.FounderId,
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

        // A name typed may be that of a dynasty of the map, whose members are then in line too (ThroneTakers.Founder).
        AddMembers(request.Book, people, plan.FirstDynastyName, plan.From);
        foreach (ThroneEvent one in plan.Events)
        {
            AddMembers(request.Book, people, one.NewDynastyName, one.TakenFrom);
        }

        if (request.Settings.Law.Rule == SuccessionRule.ElectedFromEveryone)
        {
            people.AddRange(request.Book.Characters.Select(person => person.Id));
        }

        return SmallBook.Of(request.Book, people, office);
    }

    private static void AddMembers(CharacterBook book, List<string> people, string dynastyName, double year)
    {
        Lineage? known = NewDynasty.WithName(book, dynastyName, year);
        if (known != null)
        {
            book.MembersOf(known.Id).ForEach(member => people.Add(member.Id));
        }
    }

    // Those who take the throne in an event: a ruler must not marry them before.
    private static List<string> ReservedPeople(ThronePlan plan)
    {
        List<string> reserved = plan.Events.Where(one => one.TakerPersonId != null).Select(one => one.TakerPersonId!).ToList();
        if (plan.FirstPersonId != null)
        {
            reserved.Add(plan.FirstPersonId);
        }

        return reserved;
    }

    private static ThroneHistory Finish(ThroneRequest request, ThroneState state)
    {
        ThronePlan plan = request.Plan;
        CharacterBook book = state.World.Book;
        List<Holding> holdings = book.HoldingsInOrder(plan.OfficeId).FindAll(holding => request.Book.FindHolding(holding.Id) == null);
        BookAdditions additions = state.World.AdditionsTo(request.Book) with
        {
            Offices = plan.NewOffice == null ? new List<StateFunction>() : new List<StateFunction> { plan.NewOffice },
            Holdings = holdings,
            Claims = state.Claims,
            Laws = plan.SaveLaw ? new List<OfficeLaw> { new OfficeLaw(plan.OfficeId, request.Settings.Law) } : new List<OfficeLaw>(),
        };
        List<ThroneSpan> spans = new List<ThroneSpan>(state.Spans);
        spans.Sort((a, b) => a.From != b.From ? a.From.CompareTo(b.From) : b.Rules.CompareTo(a.Rules));
        CharacterBook preview = additions.AddTo(request.Book);
        List<EventOutcome> outcomes = state.Outcomes.ConvertAll(outcome => outcome with { Words = EventStory.WithNames(outcome.Words, preview, plan.OfficeId) });
        return new ThroneHistory(request.Seed, additions, preview, spans, outcomes, state.World.Notes)
        {
            FirstWithoutChildren = state.World.NeedsChildren ?? state.World.StaysChildless,
        };
    }
}
