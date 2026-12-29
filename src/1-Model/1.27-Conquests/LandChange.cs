// LandChange.cs
//
// WHAT: what happened to one province between two dates: how it changed
// (LandChangeKind), which state gained by it, which one lost, and at which
// date of the history the province came to be as it is at the second date.
//
// WHY NINE KINDS: the project owner asked (29 December 2026) to see conquests
// "as well as annexation, vassalisation etc". A map only records which state
// a province belongs to, so the kind is worked out from what is known: the
// states before and after, the links between states, and the wars written
// down (ConquestFinder.cs says how).
//
// "HOLDER" in this subset: the state shown for a province on the map mode
// "top states". A substate drawn in its upper state's colour is not told
// apart from it; a vassal, which has a colour of its own, is a holder with an
// overlord. So a province that only moves from one duchy to another inside
// the same kingdom did not change hands.

using System.Collections.Generic;
using Worldbuilder.Model.Attributes;

namespace Worldbuilder.Model.Conquests;

/// <summary>How a province changed between two dates (see the file header).</summary>
public enum LandChangeKind
{
    /// <summary>Taken from a state while a war with it was going on.</summary>
    Conquered,

    /// <summary>Taken with everything that its state still had: that state holds no land any more.</summary>
    Annexed,

    /// <summary>Taken from a state without a war written down: given, sold, inherited.</summary>
    Ceded,

    /// <summary>Same holder, which came under an overlord.</summary>
    Vassalised,

    /// <summary>Same holder, which passed from one overlord to another.</summary>
    ChangedOverlord,

    /// <summary>Its holder threw off its overlord, or is a state that broke away from the holder before.</summary>
    Independent,

    /// <summary>Its state vanished and a new one stands in its place.</summary>
    Replaced,

    /// <summary>It belonged to nobody and now belongs to a state.</summary>
    Settled,

    /// <summary>It belonged to a state and now belongs to nobody.</summary>
    Abandoned,
}

/// <summary>One province that changed between two dates (see the file header).</summary>
/// <param name="ProvinceId">The province.</param>
/// <param name="Kind">How it changed.</param>
/// <param name="GainerId">The state that gained by it (for a new vassal, its overlord), or null for nobody.</param>
/// <param name="LoserId">The state that lost by it, or null for nobody.</param>
/// <param name="HolderBeforeId">Its holder at the first date, or null.</param>
/// <param name="HolderAfterId">Its holder at the second date, or null.</param>
/// <param name="SinceDateId">The date of the history from which it is as at the second date.</param>
public sealed record LandChange(string ProvinceId, LandChangeKind Kind, string? GainerId, string? LoserId,
    string? HolderBeforeId, string? HolderAfterId, string SinceDateId)
{
    /// <summary>True when the province has another holder; false when only its holder's overlord changed.</summary>
    public bool ChangesHolder
    {
        get { return HolderBeforeId != HolderAfterId; }
    }

    /// <summary>True when a state gained or lost by this change.</summary>
    /// <param name="stateId">The state.</param>
    /// <returns>True when it is one of the two.</returns>
    public bool Concerns(string stateId)
    {
        return GainerId == stateId || LoserId == stateId;
    }
}

/// <summary>Words and colours of the kinds of change.</summary>
public static class LandChangeKinds
{
    /// <summary>Every kind, in the order of the lists.</summary>
    public static readonly IReadOnlyList<LandChangeKind> All = new[]
    {
        LandChangeKind.Conquered, LandChangeKind.Annexed, LandChangeKind.Ceded, LandChangeKind.Vassalised, LandChangeKind.ChangedOverlord,
        LandChangeKind.Independent, LandChangeKind.Replaced, LandChangeKind.Settled, LandChangeKind.Abandoned,
    };

    /// <summary>The name of a kind, for lists and legends. Example: "Conquered in a war".</summary>
    /// <param name="kind">The kind.</param>
    /// <returns>Its name.</returns>
    public static string NameOf(LandChangeKind kind)
    {
        switch (kind)
        {
            case LandChangeKind.Conquered:
                return "Conquered in a war";
            case LandChangeKind.Annexed:
                return "Annexed whole";
            case LandChangeKind.Ceded:
                return "Gained without a war";
            case LandChangeKind.Vassalised:
                return "Became a vassal";
            case LandChangeKind.ChangedOverlord:
                return "Changed overlord";
            case LandChangeKind.Independent:
                return "Became independent";
            case LandChangeKind.Replaced:
                return "Replaced by a new state";
            case LandChangeKind.Settled:
                return "Empty land taken";
            default:
                return "Left empty";
        }
    }

    /// <summary>The colour of a kind when the map is coloured by how land was taken.</summary>
    /// <param name="kind">The kind.</param>
    /// <returns>Its colour: warm for land taken, blue and violet for overlords, green for freedom and new land.</returns>
    public static MapColour ColourOf(LandChangeKind kind)
    {
        switch (kind)
        {
            case LandChangeKind.Conquered:
                return new MapColour(192, 57, 43);
            case LandChangeKind.Annexed:
                return new MapColour(230, 126, 34);
            case LandChangeKind.Ceded:
                return new MapColour(241, 196, 80);
            case LandChangeKind.Vassalised:
                return new MapColour(74, 105, 189);
            case LandChangeKind.ChangedOverlord:
                return new MapColour(142, 104, 190);
            case LandChangeKind.Independent:
                return new MapColour(39, 154, 96);
            case LandChangeKind.Replaced:
                return new MapColour(70, 178, 178);
            case LandChangeKind.Settled:
                return new MapColour(163, 200, 90);
            default:
                return new MapColour(120, 120, 120);
        }
    }
}
