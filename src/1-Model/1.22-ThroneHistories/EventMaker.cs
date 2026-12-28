// EventMaker.cs
//
// WHAT: makes one event happen: walks calmly to its year (LineWalker.cs), then
// answers the three questions of ThroneEvent.cs: what becomes of the ruler, who
// takes the throne, what the lawful line does.
//
// THE LAWFUL LINE IS MADE AT ONCE, to its end, before the history of the throne goes on:
// its heads are the heirs under the same law, from the ruler who was driven
// away, or from the heir who was passed over. They hold claims (Claim.cs, subset
// 1.9) instead of reigns. Someone who returns waits in ThroneState.Returns.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MainLines;

namespace Worldbuilder.Model.ThroneHistories;

/// <summary>Makes one event happen (see the file header).</summary>
internal sealed partial class EventMaker
{
    private const string NotAllowed = "People of the map, or the years left, did not allow all of this.";

    private readonly ThroneState state;
    private readonly LineWorld world;
    private readonly ThronePlan plan;
    private readonly ThroneEvent happens;
    private readonly WalkOrder order;
    private string? problem;

    /// <summary>Prepares an event.</summary>
    /// <param name="state">The history so far; it is changed.</param>
    /// <param name="plan">The plan.</param>
    /// <param name="happens">The event.</param>
    public EventMaker(ThroneState state, ThronePlan plan, ThroneEvent happens)
    {
        this.state = state;
        this.plan = plan;
        this.happens = happens;
        world = state.World;
        order = new WalkOrder(state.HeadId, state.HeadFrom, happens.Year, AimOf(happens.Kind))
        {
            HeirAge = happens.HeirAge,
            LastHeadDies = happens.Kind != ThroneEventKind.Abdication && !(happens.Kind is ThroneEventKind.Coup or ThroneEventKind.NoThrone && happens.RulerLives),
            OfficeId = plan.OfficeId,
            HoldOffice = true,
            LeftOut = state.LeftOut,
        };
    }

    /// <summary>Makes it happen.</summary>
    public void Make()
    {
        int faultsBefore = world.Faults;
        LineSpan last = AddReigns(state, LineWalker.Walk(world, order));
        if (world.Faults - faultsBefore >= HeirMaking.Missed)
        {
            problem = NotAllowed;
        }

        if (happens.Kind == ThroneEventKind.NoThrone)
        {
            EndTheThrone(last);  // EventMakerNoThrone.cs
            return;
        }

        string ruler = last.PersonId;
        double year = happens.Year;
        double taken = happens.TakenFrom;
        bool abdicates = happens.Kind == ThroneEventKind.Abdication;
        Character? lawful = LineHeirs.Heir(world, ruler, happens.Taker == ThroneTaker.LawfulHeir ? taken : year, order);
        if (lawful != null)
        {
            world.BecomesHead(lawful.Id);
        }

        string taker = FindTaker(ruler, taken, lawful);
        string? claimant = ClaimantAfter(ruler, taker, last, lawful, out bool isLawful);
        string claims = "";
        List<string> rivals = lawful != null && lawful.Id != taker ? new List<string> { lawful.Id } : new List<string>();
        if (claimant != null)
        {
            rivals = new List<string> { claimant };
            world.BecomesHead(taker);
            claims = MakeClaims(claimant, new List<string> { taker }, isLawful, happens.Fate, happens.FateYear);
        }

        if (abdicates)
        {
            rivals = new List<string>();
        }

        state.Crown(taker, taken, rivals);
        string words = EventStory.Tell(world, happens, last, taker, lawful, plan) + claims + (problem == null ? "" : " " + problem);
        state.Outcomes.Add(new EventOutcome(happens, problem == null, words));
    }

    /// <summary>Notes the reigns of a walk.</summary>
    /// <param name="state">The history.</param>
    /// <param name="spans">The heads of the walk.</param>
    /// <returns>The last one.</returns>
    public static LineSpan AddReigns(ThroneState state, List<LineSpan> spans)
    {
        foreach (LineSpan span in spans)
        {
            state.Spans.Add(new ThroneSpan(span.PersonId, span.From, span.Until, true, true));
        }

        return spans[spans.Count - 1];
    }

    private static LineAim AimOf(ThroneEventKind kind)
    {
        return kind switch
        {
            ThroneEventKind.ChildRuler => LineAim.ChildHeir,
            ThroneEventKind.DaughterInherits => LineAim.HeirOfOtherSex,
            ThroneEventKind.DynastyEnds => LineAim.NobodyLeft,
            _ => LineAim.GrownUpHeir,
        };
    }

    private string FindTaker(string ruler, double at, Character? lawful)
    {
        if (happens.Kind == ThroneEventKind.DaughterInherits)
        {
            Character? child = ChildOfOtherSex(ruler);
            if (child != null)
            {
                return child.Id;
            }
        }

        switch (happens.Taker)
        {
            case ThroneTaker.LawfulHeir:
                return lawful?.Id ?? LineWalker.Invented(world, ruler, at, order);
            case ThroneTaker.Relative:
                return ThroneTakers.Relative(world, ruler, at, order);
            case ThroneTaker.DynastyOfMap:
                return OfTheMap(ThroneTakers.MemberOf(world, happens.TakerDynastyId ?? "", at, ruler), "Nobody of this dynasty is alive and grown-up then", at, ruler);
            case ThroneTaker.PersonOfMap:
                string? whyNot = WhyNot(world.Book.Find(happens.TakerPersonId), ruler, at);
                return OfTheMap(whyNot == null ? happens.TakerPersonId : null, whyNot ?? "", at, ruler);
            default:
                return Newcomers.Founder(world, at, happens.NewDynastyName, ruler);
        }
    }

    // Why the person chosen cannot take the throne, or null when they can.
    private string? WhyNot(Character? person, string ruler, double at)
    {
        if (person == null)
        {
            return "This person is no longer on the map";
        }

        string name = EventStory.NameLater(person.Id);
        if (person.Birth.Number == null)
        {
            return name + " has no year of birth";
        }

        if (!world.MayBeAlive(person, at))
        {
            return name + " is not alive then";
        }

        if (person.Id == ruler)
        {
            return name + " already rules";
        }

        return state.Claims.Exists(claim => claim.CharacterId == person.Id && (claim.End ?? person.Death.Number) > at) ? name + " already claims the throne" : null;
    }

    // Someone of the map, or a new dynasty when there is nobody, so that the history goes on.
    private string OfTheMap(string? found, string why, double at, string ruler)
    {
        if (found != null)
        {
            return found;
        }

        problem = why + ", so a new dynasty took the throne.";
        world.AddFault(HeirMaking.Missed);
        return Newcomers.Founder(world, at, "", ruler);
    }

    // The daughter (or the son, where women come first) who inherits: the eldest who is grown-up.
    private Character? ChildOfOtherSex(string ruler)
    {
        Sex other = world.Settings.PreferredSex == Sex.Female ? Sex.Male : Sex.Female;
        List<Character> children = world.Book.ChildrenOf(ruler, adoptive: false).FindAll(child =>
            child.Sex == other && !child.OutOfWedlock && child.Birth.Number != null && LifeSpan.IsAliveAt(child, happens.Year));
        return children.Find(child => LifeSpan.AgeAt(child, happens.Year) >= world.Settings.GrownUpAge) ?? (children.Count > 0 ? children[0] : null);
    }

    // Who claims the throne after the event, or null.
    private string? ClaimantAfter(string ruler, string taker, LineSpan last, Character? lawful, out bool isLawful)
    {
        isLawful = true;
        if (!happens.MayLeaveClaims || happens.Fate == LawfulFate.Accepts)
        {
            return null;
        }

        if (happens.Kind == ThroneEventKind.Coup && !last.DiesThen)
        {
            return ruler;
        }

        if (lawful != null && lawful.Id != taker)
        {
            return lawful.Id;
        }

        // The law is on the side of whoever took the throne: a relative may claim it all the same.
        isLawful = false;
        string? relative = ThroneTakers.OtherGrownUp(world, ruler, happens.Year, order, taker)?.Id;

        // Where the law always brings a stranger, no family stands behind the ruler: only a return that was asked for is missed.
        if (relative == null && (world.Settings.Law.Rule != SuccessionRule.Stranger || happens.Fate == LawfulFate.Returns))
        {
            problem = "Nobody was left to claim the throne.";
        }

        return relative;
    }

    // The claimants, one after the other, and a sentence about them.
    private string MakeClaims(string claimant, IReadOnlyList<string> leftOut, bool isLawful, LawfulFate fate, double? fateYear)
    {
        LineSettings settings = world.Settings;
        double from = happens.Year;
        double until = fateYear ?? Math.Min(plan.Until, from + world.Random.Between(settings.Numbers.LifespanMin / 3, settings.Numbers.LifespanMax));
        WalkOrder claimed = new WalkOrder(claimant, from, until, AimOf(fate))
        {
            LastHeadDies = fate == LawfulFate.DiesOut,
            OfficeId = plan.OfficeId,
            LeftOut = leftOut,
        };
        int faultsBefore = world.Faults;
        List<LineSpan> spans = LineWalker.Walk(world, claimed);
        if (world.Faults - faultsBefore >= HeirMaking.Missed)
        {
            problem ??= NotAllowed;  // for example a line that should die out, with people of the map who live on
        }

        foreach (LineSpan span in spans)
        {
            // Nobody types the end of a claim that ends with a death, or that has not ended.
            bool open = span.DiesThen || (fate == LawfulFate.GoesOn && ReferenceEquals(span, spans[spans.Count - 1]));
            state.Spans.Add(new ThroneSpan(span.PersonId, span.From, span.Until, false, isLawful));
            state.Claims.Add(new Claim(StableIds.NewClaimId(), span.PersonId, plan.OfficeId)
            {
                Start = span.From,
                End = open ? null : span.Until,
                IsLawful = isLawful,
            });
        }

        LineSpan last = spans[spans.Count - 1];
        if (fate == LawfulFate.Returns)
        {
            state.Returns.Add(new ComingBack(until, last.PersonId, leftOut));
        }

        return EventStory.TellClaims(world, fate, spans, until);
    }

    private static LineAim AimOf(LawfulFate fate)
    {
        return fate switch
        {
            LawfulFate.DiesOut => LineAim.NobodyLeft,
            LawfulFate.Returns => LineAim.HeadGoesOn,
            _ => LineAim.Anything,
        };
    }
}
