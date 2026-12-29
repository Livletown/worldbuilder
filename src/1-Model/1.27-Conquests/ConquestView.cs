// ConquestView.cs
//
// WHAT: everything the Conquests view shows, worked out once from the map:
// the provinces that changed between two dates, the balance of each state, and
// the fronts with their arrows. ConquestPalette.cs gives its colours and its
// legend.
//
// WHY ONE OBJECT: the window, the map on the screen and an exported picture
// all read the same one, so they cannot disagree. It is never changed: after
// any change of the map or of the choices, a new one is made.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Model.Conquests;

/// <summary>What changed hands between two dates (see the file header).</summary>
public sealed class ConquestView
{
    private readonly Dictionary<string, LandChange> changeOf = new Dictionary<string, LandChange>(StringComparer.Ordinal);
    private readonly Dictionary<string, int> placeOfDate = new Dictionary<string, int>(StringComparer.Ordinal);

    private ConquestView(ConquestChoices choices, Timeline timeline, string? toDateId, LandAtDate after)
    {
        Choices = choices;
        Timeline = timeline;
        ToDateId = toDateId;
        After = after;
    }

    /// <summary>What the user asked for.</summary>
    public ConquestChoices Choices { get; }

    /// <summary>The dates of the map.</summary>
    public Timeline Timeline { get; }

    /// <summary>The second date, or null for the start.</summary>
    public string? ToDateId { get; }

    /// <summary>The land at the second date.</summary>
    public LandAtDate After { get; }

    /// <summary>True when the second date comes after the first; otherwise there is nothing to compare.</summary>
    public bool IsForward { get; private init; }

    /// <summary>Every province that changed, in the order of the map.</summary>
    public IReadOnlyList<LandChange> Changes { get; private set; } = Array.Empty<LandChange>();

    /// <summary>The states that gained or lost something, the largest changes first.</summary>
    public IReadOnlyList<StateBalance> Balances { get; private set; } = Array.Empty<StateBalance>();

    /// <summary>The fronts (empty when they are not wanted).</summary>
    public IReadOnlyList<FrontLine> Fronts { get; private set; } = Array.Empty<FrontLine>();

    /// <summary>Compares two dates.</summary>
    /// <param name="map">The provinces.</param>
    /// <param name="timed">The attributes with their history.</param>
    /// <param name="characters">The relations between states.</param>
    /// <param name="toDateId">The second date, or null for the start (nothing comes before it).</param>
    /// <param name="choices">What the user wants to see.</param>
    /// <returns>The view.</returns>
    /// <exception cref="ArgumentException">When the attribute of the choices is not a States attribute of the map.</exception>
    public static ConquestView Of(ProvinceMap map, TimedAttributes timed, CharacterBook characters, string? toDateId, ConquestChoices choices)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(timed);
        ArgumentNullException.ThrowIfNull(characters);
        ArgumentNullException.ThrowIfNull(choices);
        HistoryDate? to = timed.Timeline.Find(toDateId);
        HistoryDate? from = timed.Timeline.Find(choices.FromDateId);
        bool forward = to != null && (from == null || from.Order < to.Order);
        LandAtDate after = new LandAtDate(timed, choices.StatesId, to?.Id);
        ConquestView view = new ConquestView(choices, timed.Timeline, to?.Id, after) { IsForward = forward };
        if (!forward)
        {
            return view;
        }

        LandHistory history = new LandHistory(timed, choices.StatesId, from?.Id, to!.Id);
        WarList wars = new WarList(characters, choices.WarKindIds);
        List<string> provinceIds = new List<string>(map.ProvinceCount);
        foreach (Province province in map.Provinces)
        {
            provinceIds.Add(province.Id);
        }

        view.Changes = new ConquestFinder(timed, wars, history, provinceIds).Find();
        foreach (LandChange change in view.Changes)
        {
            view.changeOf.Add(change.ProvinceId, change);
        }

        view.FindDatesOfChanges();
        view.Balances = BalancesOf(view.Changes);
        if (choices.ShowFronts || choices.ShowArrows || choices.ShowSteps)
        {
            view.Fronts = view.FindFronts(new FrontFinder(map, history, choices.ShowSteps), wars.Between(from?.Order ?? double.NegativeInfinity, to.Order));
        }

        return view;
    }

    /// <summary>The dates at which something changed, in order.</summary>
    public IReadOnlyList<string> DatesOfChanges { get; private set; } = Array.Empty<string>();

    /// <summary>The place of a date among those at which something changed.</summary>
    /// <param name="dateId">One of <see cref="DatesOfChanges"/>.</param>
    /// <returns>Its place, 0 for the first one.</returns>
    public int PlaceOfDate(string dateId)
    {
        return placeOfDate[dateId];
    }

    /// <summary>How a province changed.</summary>
    /// <param name="provinceId">The province.</param>
    /// <returns>The change, or null when there is none.</returns>
    public LandChange? ChangeOf(string provinceId)
    {
        return changeOf.GetValueOrDefault(provinceId);
    }

    /// <summary>True when a change is shown: of a kind wanted, and of the state looked at.</summary>
    /// <param name="change">The change.</param>
    /// <returns>True to show it in full colour.</returns>
    public bool Shows(LandChange change)
    {
        ArgumentNullException.ThrowIfNull(change);
        foreach (LandChangeKind hidden in Choices.HiddenKinds)
        {
            if (hidden == change.Kind)
            {
                return false;
            }
        }

        return Choices.FocusStateId == null || change.Concerns(Choices.FocusStateId);
    }

    /// <summary>The short name of a state.</summary>
    /// <param name="stateId">The state, or null.</param>
    /// <returns>Its name; "nobody" for null.</returns>
    public string NameOf(string? stateId)
    {
        if (stateId == null)
        {
            return "nobody";
        }

        string name = After.States.FindState(stateId)?.Name ?? "";
        return name.Length > 0 ? name : "(no name)";
    }

    /// <summary>The label of a date.</summary>
    /// <param name="dateId">The date, or null.</param>
    /// <returns>Its label; "Start" for null.</returns>
    public string LabelOf(string? dateId)
    {
        return Timeline.Find(dateId)?.Label ?? "Start";
    }

    /// <summary>A change in one sentence. Example: "Conquered in a war: France from England, Year 1204".</summary>
    /// <param name="change">The change.</param>
    /// <returns>The sentence.</returns>
    public string Describe(LandChange change)
    {
        ArgumentNullException.ThrowIfNull(change);
        string who = change.Kind switch
        {
            LandChangeKind.Vassalised => NameOf(change.HolderAfterId) + " under " + NameOf(change.GainerId),
            LandChangeKind.ChangedOverlord => NameOf(change.HolderAfterId) + " from " + NameOf(change.LoserId) + " to " + NameOf(change.GainerId),
            LandChangeKind.Settled => NameOf(change.GainerId),
            LandChangeKind.Abandoned => "by " + NameOf(change.LoserId),
            _ => NameOf(change.GainerId) + " from " + NameOf(change.LoserId),
        };
        return LandChangeKinds.NameOf(change.Kind) + ": " + who + ", " + LabelOf(change.SinceDateId);
    }

    // Worked out once: the map asks for the colour of every province each time it is drawn.
    private void FindDatesOfChanges()
    {
        HashSet<string> used = new HashSet<string>(StringComparer.Ordinal);
        foreach (LandChange change in Changes)
        {
            used.Add(change.SinceDateId);
        }

        List<string> dates = new List<string>();
        foreach (HistoryDate date in Timeline.Dates)
        {
            if (used.Contains(date.Id))
            {
                placeOfDate.Add(date.Id, dates.Count);
                dates.Add(date.Id);
            }
        }

        DatesOfChanges = dates;
    }

    // The fronts of the wars, then, when asked, those of land taken without one.
    private List<FrontLine> FindFronts(FrontFinder finder, List<StateRelation> wars)
    {
        List<FrontLine> fronts = new List<FrontLine>();
        HashSet<(string, string)> done = new HashSet<(string, string)>();
        foreach (StateRelation war in wars)
        {
            if (!done.Add(PairOf(war.FirstStateId, war.SecondStateId)))
            {
                continue;  // another war of the same two: one front for all of them
            }

            List<StateRelation> warsOfPair = wars.FindAll(other => PairOf(other.FirstStateId, other.SecondStateId) == PairOf(war.FirstStateId, war.SecondStateId));
            bool known = After.States.FindState(war.FirstStateId) != null && After.States.FindState(war.SecondStateId) != null;
            if (known && ConcernsFocus(war.FirstStateId, war.SecondStateId) && finder.OfWars(warsOfPair) is FrontLine front)
            {
                fronts.Add(front);
            }
        }

        foreach (LandChange change in Changes)
        {
            if (!Choices.FrontsWithoutWar || !change.ChangesHolder || change.GainerId == null || change.LoserId == null
                || !ConcernsFocus(change.GainerId, change.LoserId) || !done.Add(PairOf(change.GainerId, change.LoserId)))
            {
                continue;
            }

            if (finder.OfNeighbours(change.GainerId, change.LoserId) is FrontLine front)
            {
                fronts.Add(front);
            }
        }

        return fronts;
    }

    private bool ConcernsFocus(string firstId, string secondId)
    {
        return Choices.FocusStateId == null || Choices.FocusStateId == firstId || Choices.FocusStateId == secondId;
    }

    // Two states in a fixed order, so that (A, B) and (B, A) are one pair.
    private static (string, string) PairOf(string firstId, string secondId)
    {
        return string.CompareOrdinal(firstId, secondId) < 0 ? (firstId, secondId) : (secondId, firstId);
    }

    private static List<StateBalance> BalancesOf(IReadOnlyList<LandChange> changes)
    {
        List<string> order = new List<string>();
        Dictionary<string, List<LandChange>> gains = new Dictionary<string, List<LandChange>>(StringComparer.Ordinal);
        Dictionary<string, List<LandChange>> losses = new Dictionary<string, List<LandChange>>(StringComparer.Ordinal);
        foreach (LandChange change in changes)
        {
            AddTo(gains, losses, order, change.GainerId, change);
            AddTo(losses, gains, order, change.LoserId, change);
        }

        List<StateBalance> balances = order.ConvertAll(id => new StateBalance(id, gains[id], losses[id]));
        balances.Sort((a, b) =>
        {
            int bySize = (b.Gains.Count + b.Losses.Count).CompareTo(a.Gains.Count + a.Losses.Count);
            return bySize != 0 ? bySize : string.CompareOrdinal(a.StateId, b.StateId);
        });
        return balances;
    }

    // Writes a change in one table; a state met for the first time gets its place in both.
    private static void AddTo(Dictionary<string, List<LandChange>> table, Dictionary<string, List<LandChange>> otherTable,
        List<string> order, string? stateId, LandChange change)
    {
        if (stateId == null)
        {
            return;
        }

        if (!table.ContainsKey(stateId))
        {
            order.Add(stateId);
            table.Add(stateId, new List<LandChange>());
            otherTable.Add(stateId, new List<LandChange>());
        }

        table[stateId].Add(change);
    }
}
