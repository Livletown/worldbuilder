// ThroneEvent.cs
//
// WHAT: something unusual that happens to a throne in a given year. Every
// event answers the same three questions, so that all of them are made by the
// same code (EventMaker.cs):
//   1. what becomes of the ruler: they die that year, or live on without the throne;
//   2. who takes the throne (ThroneTaker), at once or some years later;
//   3. what the lawful line does, when somebody else took it (LawfulFate).
//
// THE KINDS, by what breaks the calm (exclusive, because each one is named
// after the first thing that goes wrong):
//   - the HEIR is unusual: a child, a daughter, contested, or missing;
//   - the RULE ends unusually: overthrown, given up, a sudden death;
//   - the THRONE itself: empty for some years, given by an election, or gone
//     because the state is occupied or has become a republic.
//
// NO THRONE is the one event after which nobody takes the throne: there is no ruler
// for some years, or for good (NoThroneReason says why). The family that ruled last claims the
// throne all that time. In the year EmptyUntil it takes it back, or another line does.
//
// SEVERAL LINES CAN CLAIM THE THRONE AT ONCE (0.102.0): every event that takes it from a family
// may leave one. Later, an event can give the throne to one of them (ThroneTaker.ClaimantLine):
// TakerLineId then holds the Id of the event in which that line lost it (ClaimantLines.cs).

using System.Collections.Generic;

namespace Worldbuilder.Model.ThroneHistories;

/// <summary>What happens.</summary>
public enum ThroneEventKind
{
    /// <summary>The ruler dies and leaves a child as heir.</summary>
    ChildRuler,

    /// <summary>The ruler dies without a child of the sex the law prefers: usually a daughter inherits.</summary>
    DaughterInherits,

    /// <summary>The ruler dies, and a relative takes the throne in place of the lawful heir.</summary>
    DisputedSuccession,

    /// <summary>The ruler dies, and nobody of the dynasty is left.</summary>
    DynastyEnds,

    /// <summary>The ruler is overthrown.</summary>
    Coup,

    /// <summary>The ruler gives the throne to the lawful heir.</summary>
    Abdication,

    /// <summary>The ruler dies in this very year (murder, war, illness); the lawful heir inherits.</summary>
    SuddenDeath,

    /// <summary>The ruler dies, and nobody rules for some years.</summary>
    Interregnum,

    /// <summary>The state is occupied, or becomes a republic: the ruler loses the throne, and nobody rules until the lawful line comes back, or ever.</summary>
    NoThrone,

    /// <summary>The ruler dies, and the next one is elected.</summary>
    Election,
}

/// <summary>Why there is no ruler any more, for the event NoThrone. It changes the words, not what happens.</summary>
public enum NoThroneReason
{
    /// <summary>The state is occupied, and does not exist for a time.</summary>
    Occupation,

    /// <summary>The state becomes a republic.</summary>
    Republic,

    /// <summary>Another reason, that the user names: a regency council, an empire's province...</summary>
    Other,
}

/// <summary>Who takes the throne.</summary>
public enum ThroneTaker
{
    /// <summary>The first in line.</summary>
    LawfulHeir,

    /// <summary>Someone else of the ruler's family.</summary>
    Relative,

    /// <summary>The founder of a new dynasty.</summary>
    NewDynasty,

    /// <summary>A member of a dynasty that is on the map.</summary>
    DynastyOfMap,

    /// <summary>A given person of the map.</summary>
    PersonOfMap,

    /// <summary>For Election: whoever stands for the party that wins a vote of the election simulator (ThroneVote.cs).</summary>
    ElectionWinner,

    /// <summary>The head of a line that lost the throne in an earlier event and claims it since.</summary>
    ClaimantLine,
}

/// <summary>What the lawful line does when somebody else rules.</summary>
public enum LawfulFate
{
    /// <summary>It accepts it: nobody claims the throne.</summary>
    Accepts,

    /// <summary>It claims the throne until its last member dies.</summary>
    DiesOut,

    /// <summary>It claims the throne until a given year, then gives up.</summary>
    GivesUp,

    /// <summary>It claims the throne and takes it back in a given year.</summary>
    Returns,

    /// <summary>It still claims the throne in the last year, unless a later event gives it the throne.</summary>
    GoesOn,
}

/// <summary>
/// One event (see the file header).
/// Example: <c>ThroneEvent.Of(ThroneEventKind.Coup, 1120) with { Fate = LawfulFate.Returns, FateYear = 1160 }</c>.
/// </summary>
/// <param name="Kind">What happens.</param>
/// <param name="Year">When, exactly.</param>
public sealed record ThroneEvent(ThroneEventKind Kind, double Year)
{
    /// <summary>What other events call this one (TakerLineId); "" when none can.</summary>
    public string Id { get; init; } = "";

    /// <summary>Who takes the throne. For NoThrone: who rules when it ends, the family that ruled last (LawfulHeir) or another line.</summary>
    public ThroneTaker Taker { get; init; }

    /// <summary>For ClaimantLine: the Id of the event in which this line lost the throne.</summary>
    public string? TakerLineId { get; init; }

    /// <summary>For DynastyOfMap: the dynasty's ID.</summary>
    public string? TakerDynastyId { get; init; }

    /// <summary>For PersonOfMap: the person's ID.</summary>
    public string? TakerPersonId { get; init; }

    /// <summary>For NewDynasty: its name, or "" to take one from the name lists.</summary>
    public string NewDynastyName { get; init; } = "";

    /// <summary>For ElectionWinner: which vote, and who stands for each party.</summary>
    public ThroneVote? Vote { get; init; }

    /// <summary>For ChildRuler: the child's age.</summary>
    public int HeirAge { get; init; } = 6;

    /// <summary>For Interregnum and NoThrone: the year in which somebody rules again. For NoThrone, null when nobody ever does.</summary>
    public double? EmptyUntil { get; init; }

    /// <summary>For NoThrone: why.</summary>
    public NoThroneReason Reason { get; init; }

    /// <summary>For the reason Other: its name, or "".</summary>
    public string ReasonName { get; init; } = "";

    /// <summary>For Coup and NoThrone: true when the ruler survives it.</summary>
    public bool RulerLives { get; init; }

    /// <summary>What the lawful line does.</summary>
    public LawfulFate Fate { get; init; }

    /// <summary>For GivesUp and Returns: when. For DiesOut: when the last one dies, or null to let the app choose.</summary>
    public double? FateYear { get; init; }

    /// <summary>For the fate Returns: what the family that rules then does. Accepts, GoesOn or DiesOut (in a year that the app chooses).</summary>
    public LawfulFate RulersFate { get; init; }

    /// <summary>An event with the usual answers for its kind.</summary>
    /// <param name="kind">The kind.</param>
    /// <param name="year">When.</param>
    /// <returns>The event.</returns>
    public static ThroneEvent Of(ThroneEventKind kind, double year)
    {
        ThroneEvent made = new ThroneEvent(kind, year) { Taker = TakersOf(kind)[0] };
        return kind switch
        {
            ThroneEventKind.Coup or ThroneEventKind.DisputedSuccession => made with { Fate = LawfulFate.DiesOut },
            ThroneEventKind.Interregnum => made with { EmptyUntil = year + 5 },
            ThroneEventKind.NoThrone => made with { EmptyUntil = year + 20, RulerLives = true, Fate = LawfulFate.GoesOn },
            _ => made,
        };
    }

    /// <summary>Who may take the throne in an event of this kind, the usual one first.</summary>
    /// <param name="kind">The kind.</param>
    /// <returns>At least one answer; with exactly one there is nothing to ask the user.</returns>
    public static IReadOnlyList<ThroneTaker> TakersOf(ThroneEventKind kind)
    {
        return kind switch
        {
            ThroneEventKind.DisputedSuccession => new[] { ThroneTaker.Relative, ThroneTaker.NewDynasty, ThroneTaker.DynastyOfMap, ThroneTaker.PersonOfMap, ThroneTaker.ClaimantLine },
            ThroneEventKind.Election => new[] { ThroneTaker.Relative, ThroneTaker.NewDynasty, ThroneTaker.DynastyOfMap, ThroneTaker.PersonOfMap, ThroneTaker.ClaimantLine, ThroneTaker.ElectionWinner },
            ThroneEventKind.DynastyEnds => new[] { ThroneTaker.NewDynasty, ThroneTaker.DynastyOfMap, ThroneTaker.PersonOfMap, ThroneTaker.ClaimantLine },
            ThroneEventKind.Coup => new[] { ThroneTaker.NewDynasty, ThroneTaker.Relative, ThroneTaker.DynastyOfMap, ThroneTaker.PersonOfMap, ThroneTaker.ClaimantLine },
            ThroneEventKind.Interregnum => new[] { ThroneTaker.LawfulHeir, ThroneTaker.Relative, ThroneTaker.NewDynasty, ThroneTaker.DynastyOfMap, ThroneTaker.PersonOfMap, ThroneTaker.ClaimantLine },
            ThroneEventKind.NoThrone => new[] { ThroneTaker.LawfulHeir, ThroneTaker.ClaimantLine },
            _ => new[] { ThroneTaker.LawfulHeir },
        };
    }

    /// <summary>What the lawful line may do after an event of this kind.</summary>
    /// <param name="kind">The kind.</param>
    /// <returns>The answers, in the order to show them.</returns>
    public static IReadOnlyList<LawfulFate> FatesOf(ThroneEventKind kind)
    {
        // For NoThrone the return is asked by EmptyUntil, not here.
        return kind == ThroneEventKind.NoThrone
            ? new[] { LawfulFate.GoesOn, LawfulFate.DiesOut, LawfulFate.GivesUp, LawfulFate.Accepts }
            : new[] { LawfulFate.Accepts, LawfulFate.GoesOn, LawfulFate.DiesOut, LawfulFate.GivesUp, LawfulFate.Returns };
    }

    /// <summary>What the family that rules may do when another line returns (RulersFate).</summary>
    public static IReadOnlyList<LawfulFate> FatesOfRulers { get; } = new[] { LawfulFate.Accepts, LawfulFate.GoesOn, LawfulFate.DiesOut };

    /// <summary>True when the throne goes to a line that claims it. Not for a throne that never comes back, whatever Taker says.</summary>
    public bool GoesToClaimants
    {
        get { return Taker == ThroneTaker.ClaimantLine && !double.IsInfinity(TakenFrom); }
    }

    /// <summary>
    /// True when another line may claim the throne after this event, so that its fate must be asked.
    /// Not when there is no throne for some years only and the family that ruled last comes back.
    /// </summary>
    public bool MayLeaveClaims
    {
        get
        {
            return Kind == ThroneEventKind.NoThrone ? EmptyUntil == null || Taker == ThroneTaker.ClaimantLine
                : Kind == ThroneEventKind.DaughterInherits || (Taker != ThroneTaker.LawfulHeir && Kind != ThroneEventKind.DynastyEnds);
        }
    }

    /// <summary>The year from which somebody rules again; infinity when nobody ever does.</summary>
    public double TakenFrom
    {
        get
        {
            return Kind switch
            {
                ThroneEventKind.Interregnum => EmptyUntil ?? Year,
                ThroneEventKind.NoThrone => EmptyUntil ?? double.PositiveInfinity,
                _ => Year,
            };
        }
    }
}
