// EventMaker.cs
//
// WHAT: makes one event happen: walks calmly to its year (LineWalker.cs), then
// answers the three questions of ThroneEvent.cs: what becomes of the ruler, who
// takes the throne, what the lawful line does.
//
// THE LINE THAT LOSES THE THRONE is made at once, to its end (ClaimMaker.cs), from the
// ruler who was driven away, or from the heir who was passed over. The lines that claimed the
// throne before go on beside it: they were made in their own events.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MainLines;

namespace Worldbuilder.Model.ThroneHistories;

/// <summary>Makes one event happen (see the file header).</summary>
internal sealed partial class EventMaker
{
    /// <summary>What is said when something could not be as asked.</summary>
    public const string NotAllowed = "People of the map, or the years left, did not allow all of this.";

    private const string NobodyOfTheLine = "This line does not claim the throne then";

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
            FounderId = state.FounderId,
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
        Character? lawful = LineHeirs.Heir(world, ruler, happens.Taker == ThroneTaker.LawfulHeir ? taken : year, order);
        if (lawful != null)
        {
            world.BecomesHead(lawful.Id);
        }

        string taker = FindTaker(ruler, taken, lawful);
        string? claimant = ClaimantAfter(ruler, taker, last, lawful, out bool isLawful);
        string claims = "";
        if (claimant != null)
        {
            world.BecomesHead(taker);
            claims = MakeClaims(new ClaimOrder(claimant, year, happens.Fate, happens.FateYear)
            {
                LineId = happens.Id,
                LeftOut = new List<string> { taker },
                IsLawful = isLawful && !state.IsClaimedByLaw(year),
                After = happens,
            });
        }

        CrownTaker(taker, taken, claimant ?? lawful?.Id);
        string words = EventStory.Tell(world, happens, last, taker, lawful, plan) + claims + (problem == null ? "" : " " + problem);
        state.Outcomes.Add(new EventOutcome(happens, problem == null, words));
    }

    // The new ruler: of the family that ruled when they inherit, of a line that claimed the throne, or of a family of their own.
    private void CrownTaker(string taker, double from, string? rival)
    {
        string founder = happens.Taker == ThroneTaker.LawfulHeir ? state.FounderId : taker;
        List<string> rivals = new List<string>();
        if (rival != null && rival != taker && happens.Kind != ThroneEventKind.Abdication)
        {
            rivals.Add(rival);
        }

        if (happens.GoesToClaimants && state.Lines.TryGetValue(happens.TakerLineId ?? "", out ComingBack? line))
        {
            founder = line.FounderId;
            rivals.AddRange(line.LeftOut);
        }

        state.Crown(taker, from, state.RivalsOf(founder, rivals), founder);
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

    // The line that claims the throne from now on, and a sentence about it.
    private string MakeClaims(ClaimOrder claimed)
    {
        (string words, bool missed) = ClaimMaker.Make(state, plan, claimed);
        if (missed)
        {
            problem ??= NotAllowed;  // for example a line that should die out, with people of the map who live on
        }

        return words;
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
            case ThroneTaker.ClaimantLine:
                return OfTheMap(state.Lines.GetValueOrDefault(happens.TakerLineId ?? "")?.PersonId, NobodyOfTheLine, at, ruler);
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
    // The sister of a ruler who died too young to have a daughter (HeirMaking.cs).
    private Character? ChildOfOtherSex(string ruler)
    {
        Sex other = world.Settings.PreferredSex == Sex.Female ? Sex.Male : Sex.Female;
        List<Character> children = AliveThen(world.Book.ChildrenOf(ruler, adoptive: false), other);
        string? parent = world.Person(ruler).FatherId ?? world.Person(ruler).MotherId;
        if (children.Count == 0 && parent != null)
        {
            children = AliveThen(world.Book.ChildrenOf(parent, adoptive: false), other);
            children.RemoveAll(sister => sister.Id == ruler || world.HadTheirTurn(sister.Id));
        }

        return children.Find(child => LifeSpan.AgeAt(child, happens.Year) >= world.Settings.GrownUpAge) ?? (children.Count > 0 ? children[0] : null);
    }

    private List<Character> AliveThen(List<Character> people, Sex sex)
    {
        return people.FindAll(person => person.Sex == sex && !person.OutOfWedlock && person.Birth.Number != null && LifeSpan.IsAliveAt(person, happens.Year));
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

        // Where the law always brings a stranger, no family stands behind the ruler: only a return that was asked for needs one.
        bool returns = happens.Fate == LawfulFate.Returns || ClaimantLines.TakenBy(plan.Events, happens.Id) != null;
        if (world.Settings.Law.Rule == SuccessionRule.Stranger && !returns)
        {
            return null;
        }

        // The law is on the side of whoever took the throne: a relative claims it all the same. When a brother
        // had to be made for that, the law may be on his side after all: where only men inherit, he comes before a daughter.
        string rival = RivalMaker.Rival(world, ruler, happens.Year, order, taker);
        List<Character> line = LineHeirs.InLine(world, ruler, happens.Year, order);
        isLawful = world.Settings.Law.NamesAnHeir && line.Count > 0 && line[0].Id == rival;
        return rival;
    }
}
