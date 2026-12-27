// AttributeDefinitionStates.cs
//
// WHAT: the part of AttributeDefinition ("partial class": one class written
// in several files) for attributes of kind States (format 1.12,
// StateFamily.cs): the kinds of link and the states, the checks that keep
// the links sound, and the questions the map asks: "which state is above
// this one?", "how deep is it?", "which state is shown for it on a level?".
//
// LEVELS (map modes by depth, the owner's choice B1): level 0 is the top
// states (those under no other state), level 1 the states just under a
// top state, and so on. On the map mode of level n, a province shows the
// state above its own state that lies on level n; when its own state is
// higher (a province directly in a kingdom, on the duchies' map mode), its
// own state is shown (inferred: a province of the kingdom belongs to it,
// so leaving it grey would say something false).
//
// DRAWN IN THE UPPER COLOUR (the owner's choice B2): climbing from a
// province's own state towards level n stops at a link whose kind keeps the
// lower state's own colour (a vassal, if the user says so): the vassal is
// then shown, not its overlord, in the colours its kind of link asks for
// (StateColours.cs). The spec says this for the top-level map
// mode; it is applied to every level (inferred: a vassal two levels down
// should not vanish into its overlord on one level and not on another).
//
// The dated links are in AttributeDefinitionStateLinks.cs, the checks in
// AttributeDefinitionStateRules.cs.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Attributes;

public sealed partial class AttributeDefinition
{
    // The states by ID, filled once by the constructor: the map asks
    // "which state is this?" for every province at every redraw.
    private readonly Dictionary<string, PoliticalState> statesById;

    // Each state's place in States, by ID, for the same reason.
    private readonly Dictionary<string, int> statePositions;

    /// <summary>For States: the kinds of link the user created, in the user's order; otherwise empty.</summary>
    public IReadOnlyList<LinkKind> LinkKinds { get; }

    /// <summary>For States: the states, in the order they were made; otherwise empty.</summary>
    public IReadOnlyList<PoliticalState> States { get; }

    /// <summary>Makes an attribute of kind States (format 1.12).</summary>
    /// <param name="id">Its ID.</param>
    /// <param name="name">Its name, such as "States".</param>
    /// <param name="kinds">The kinds of link (may be empty).</param>
    /// <param name="states">The states (may be empty).</param>
    /// <param name="extras">Fields from newer versions, or null.</param>
    /// <returns>The attribute.</returns>
    /// <exception cref="ArgumentException">When a rule of StateFamily.cs is broken.</exception>
    public static AttributeDefinition MakeStates(string id, string name, IEnumerable<LinkKind> kinds, IEnumerable<PoliticalState> states,
        ExtraFields? extras = null)
    {
        StateSet set = new StateSet(new List<LinkKind>(kinds), new List<PoliticalState>(states));
        return new AttributeDefinition(id, name, AttributeKind.States, new CategoryChoice[0], null, DefaultYes, DefaultNo, null, extras, null, set);
    }

    /// <summary>A copy of a States attribute with other kinds of link and states (tags and "hidden" stay).</summary>
    /// <param name="kinds">The new kinds of link.</param>
    /// <param name="states">The new states.</param>
    /// <returns>The copy.</returns>
    /// <exception cref="InvalidOperationException">When this is not a States attribute.</exception>
    /// <exception cref="ArgumentException">When a rule of StateFamily.cs is broken.</exception>
    public AttributeDefinition WithStates(IEnumerable<LinkKind> kinds, IEnumerable<PoliticalState> states)
    {
        RequireKind(AttributeKind.States);
        return CarryLabelsTo(MakeStates(Id, Name, kinds, states, Extras));
    }

    /// <summary>
    /// Like <see cref="WithStates"/>, but links that name a state or a kind
    /// that is not in the new lists are dropped first: a state left under a
    /// removed state is under none at the start, and a dated change to it
    /// becomes "under none" at the same date (kept, not forgotten, so the
    /// link before it cannot run on and close a circle later).
    /// </summary>
    /// <param name="kinds">The new kinds of link.</param>
    /// <param name="states">The new states.</param>
    /// <returns>The copy.</returns>
    public AttributeDefinition WithStatesCleaned(IEnumerable<LinkKind> kinds, IEnumerable<PoliticalState> states)
    {
        List<LinkKind> kindList = new List<LinkKind>(kinds);
        List<PoliticalState> stateList = new List<PoliticalState>(states);
        return WithStates(kindList, CleanedLinks(kindList, stateList));
    }

    /// <summary>Finds a state by ID.</summary>
    /// <param name="stateId">The state's ID.</param>
    /// <returns>The state, or null when this attribute has none with that ID.</returns>
    public PoliticalState? FindState(string stateId)
    {
        statesById.TryGetValue(stateId, out PoliticalState? state);
        return state;
    }

    /// <summary>A state's place in <see cref="States"/>, 0 for the first one made.</summary>
    /// <param name="stateId">The state's ID.</param>
    /// <returns>The place, or -1 when this attribute has none with that ID.</returns>
    public int StatePosition(string stateId)
    {
        return statePositions.TryGetValue(stateId, out int position) ? position : -1;
    }

    /// <summary>Finds a kind of link by ID.</summary>
    /// <param name="kindId">The kind's ID.</param>
    /// <returns>The kind, or null when this attribute has none with that ID.</returns>
    public LinkKind? FindLinkKind(string kindId)
    {
        foreach (LinkKind kind in LinkKinds)
        {
            if (kind.Id == kindId)
            {
                return kind;
            }
        }

        return null;
    }

    /// <summary>
    /// A state and every state above it, from the state itself up to its
    /// top state. Example: for Dijon, [Dijon, Burgundy, France].
    /// </summary>
    /// <param name="stateId">The state's ID.</param>
    /// <returns>A new list; empty when there is no such state.</returns>
    public List<PoliticalState> UpperChain(string stateId)
    {
        List<PoliticalState> chain = new List<PoliticalState>();
        PoliticalState? state = FindState(stateId);

        // The rules forbid circles, so the walk ends; the step limit is
        // only a second safety, never reached by a sound attribute.
        while (state != null && chain.Count <= States.Count)
        {
            chain.Add(state);
            state = state.UpperId == null ? null : FindState(state.UpperId);
        }

        return chain;
    }

    /// <summary>The level of a state: 0 for a top state, 1 for a state just under one, and so on.</summary>
    /// <param name="stateId">The state's ID.</param>
    /// <returns>The level, or -1 when there is no such state.</returns>
    public int StateLevel(string stateId)
    {
        return UpperChain(stateId).Count - 1;
    }

    /// <summary>The deepest level of any state (0 when every state is a top state, or there are none).</summary>
    /// <returns>The deepest level.</returns>
    public int DeepestStateLevel()
    {
        int deepest = 0;
        foreach (PoliticalState state in States)
        {
            deepest = Math.Max(deepest, StateLevel(state.Id));
        }

        return deepest;
    }

    /// <summary>The state above (or equal to) a state that lies on a level, without the colour rule.</summary>
    /// <param name="stateId">The state's ID.</param>
    /// <param name="level">The level wanted (0 = top).</param>
    /// <returns>The state on that level, or null when the state is higher than that level (or does not exist).</returns>
    public PoliticalState? StateOnLevel(string stateId, int level)
    {
        List<PoliticalState> chain = UpperChain(stateId);
        int own = chain.Count - 1;
        if (level < 0 || level > own)
        {
            return null;
        }

        return chain[own - level];
    }

    /// <summary>
    /// The state shown for a province on a level's map mode (see the file
    /// header): the state above its own state on that level, or its own
    /// state when that one is higher, stopping below a link drawn in the
    /// lower state's own colour.
    /// </summary>
    /// <param name="stateId">The province's own state.</param>
    /// <param name="level">The level shown (0 = top states).</param>
    /// <returns>The state shown, or null when there is no such state.</returns>
    public PoliticalState? StateShownOnLevel(string stateId, int level)
    {
        List<PoliticalState> chain = UpperChain(stateId);
        if (chain.Count == 0)
        {
            return null;
        }

        int own = chain.Count - 1;
        int target = own - Math.Max(0, level);
        for (int i = 0; i < target; i++)
        {
            LinkKind? kind = chain[i].KindId == null ? null : FindLinkKind(chain[i].KindId!);
            if (kind != null && !kind.DrawnInUpperColour)
            {
                return chain[i];
            }
        }

        return chain[Math.Max(0, target)];
    }

    /// <summary>The states that lie directly under a state, in the order the states were made.</summary>
    /// <param name="stateId">The upper state's ID.</param>
    /// <returns>A new list, empty for none.</returns>
    public List<PoliticalState> StatesDirectlyUnder(string stateId)
    {
        List<PoliticalState> lower = new List<PoliticalState>();
        foreach (PoliticalState state in States)
        {
            if (state.UpperId == stateId)
            {
                lower.Add(state);
            }
        }

        return lower;
    }

    /// <summary>The next "last used" counter for a state: one more than the largest so far.</summary>
    /// <returns>The counter.</returns>
    public int NextStateLastUsed()
    {
        int largest = 0;
        foreach (PoliticalState state in States)
        {
            largest = Math.Max(largest, state.LastUsed);
        }

        return largest == int.MaxValue ? int.MaxValue : largest + 1;
    }

    private bool SameStatesAs(AttributeDefinition other)
    {
        if (LinkKinds.Count != other.LinkKinds.Count || States.Count != other.States.Count)
        {
            return false;
        }

        for (int i = 0; i < LinkKinds.Count; i++)
        {
            if (!LinkKinds[i].SameAs(other.LinkKinds[i]))
            {
                return false;
            }
        }

        for (int i = 0; i < States.Count; i++)
        {
            if (!States[i].SameAs(other.States[i]))
            {
                return false;
            }
        }

        return true;
    }

    // The kinds of link and states together, as handed to the constructor.
    private sealed record StateSet(IReadOnlyList<LinkKind> Kinds, IReadOnlyList<PoliticalState> States)
    {
        public static readonly StateSet None = new StateSet(new LinkKind[0], new PoliticalState[0]);
    }

    // This definition's kinds of link and states, for a copy.
    private StateSet SameStates()
    {
        return new StateSet(LinkKinds, States);
    }
}
