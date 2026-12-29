// LandAtDate.cs
//
// WHAT: which state each province belongs to at ONE date, asked in the ways
// this subset needs: its holder (LandChange.cs explains the word), the
// overlord of that holder, and which of two enemies it obeys.
//
// WHY A CLASS OF ITS OWN: the same questions are asked at the first date, at
// the second and at every date between them. The answers depend only on a
// province's own state, and a map has far fewer states than provinces, so
// they are worked out once per state and remembered.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Model.Conquests;

/// <summary>The states of the provinces at one date (see the file header).</summary>
public sealed class LandAtDate
{
    private readonly AttributeBook book;
    private readonly string statesId;
    private readonly Dictionary<string, string?> holderOfState = new Dictionary<string, string?>(StringComparer.Ordinal);
    private readonly Dictionary<string, List<string>> chainOfState = new Dictionary<string, List<string>>(StringComparer.Ordinal);

    /// <summary>Reads the states at a date.</summary>
    /// <param name="timed">The attributes with their history.</param>
    /// <param name="statesId">The States attribute.</param>
    /// <param name="dateId">The date, or null for the start.</param>
    /// <exception cref="ArgumentException">When the attribute is not a States attribute of the map.</exception>
    public LandAtDate(TimedAttributes timed, string statesId, string? dateId)
    {
        ArgumentNullException.ThrowIfNull(timed);
        ArgumentNullException.ThrowIfNull(statesId);
        this.statesId = statesId;
        DateId = dateId;
        book = timed.OneAttributeAt(dateId, statesId);
        AttributeDefinition? states = book.Find(statesId);
        if (states == null || states.Kind != AttributeKind.States)
        {
            throw new ArgumentException("This is not an attribute of states.", nameof(statesId));
        }

        States = states;
    }

    /// <summary>The date, or null for the start.</summary>
    public string? DateId { get; }

    /// <summary>The States attribute, its links as they are at the date.</summary>
    public AttributeDefinition States { get; }

    /// <summary>The smallest state a province belongs to.</summary>
    /// <param name="provinceId">The province.</param>
    /// <returns>The state's ID, or null for none.</returns>
    public string? OwnStateOf(string provinceId)
    {
        AttributeValue? value = book.ValueOf(statesId, provinceId);
        return value == null || !value.Fits(States) ? null : value.ChoiceId;
    }

    /// <summary>The holder of a province: the state shown for it on the map mode "top states".</summary>
    /// <param name="provinceId">The province.</param>
    /// <returns>The state's ID, or null for none.</returns>
    public string? HolderOf(string provinceId)
    {
        string? own = OwnStateOf(provinceId);
        return own == null ? null : HolderAbove(own);
    }

    /// <summary>The overlord of a holder, as a holder itself. Example: Burgundy is a vassal of France.</summary>
    /// <param name="holderId">A holder, or null.</param>
    /// <returns>The overlord's ID, or null for an independent state.</returns>
    public string? OverlordOf(string? holderId)
    {
        PoliticalState? holder = holderId == null ? null : States.FindState(holderId);
        return holder?.UpperId == null ? null : HolderAbove(holder.UpperId);
    }

    /// <summary>A province's own state and every state above it, the smallest first.</summary>
    /// <param name="provinceId">The province.</param>
    /// <returns>Their IDs (empty for a province of no state); the caller must not change the list.</returns>
    public IReadOnlyList<string> ChainOf(string provinceId)
    {
        string? own = OwnStateOf(provinceId);
        if (own == null)
        {
            return Array.Empty<string>();
        }

        if (!chainOfState.TryGetValue(own, out List<string>? chain))
        {
            chain = States.UpperChain(own).ConvertAll(state => state.Id);
            chainOfState.Add(own, chain);
        }

        return chain;
    }

    private string? HolderAbove(string stateId)
    {
        if (!holderOfState.TryGetValue(stateId, out string? holder))
        {
            holder = States.StateShownOnLevel(stateId, 0)?.Id;
            holderOfState.Add(stateId, holder);
        }

        return holder;
    }
}
