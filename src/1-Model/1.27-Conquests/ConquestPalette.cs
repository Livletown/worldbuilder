// ConquestPalette.cs
//
// WHAT: the colours and the legend of the Conquests view. A province that
// changed has a full colour (who gained it, how, or when: ConquestColours);
// every other province has a pale shade of its state's colour, so that the
// changes stand out and the states can still be recognised.
//
// WITH ONE STATE CHOSEN, the land it held all along is shown in a middle
// shade: its growth is then read at a glance, from the old core outwards.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;

namespace Worldbuilder.Model.Conquests;

/// <summary>Colours and legend of the Conquests view (see the file header).</summary>
public static class ConquestPalette
{
    private static readonly MapColour White = new MapColour(250, 248, 242);
    private static readonly MapColour Nobody = new MapColour(150, 150, 150);

    // From the first dates to the last ones: light yellow, orange, dark red.
    // The usual scale for "more and more" (ColorBrewer "YlOrRd", colorbrewer2.org).
    private static readonly MapColour FirstDate = new MapColour(254, 217, 118);
    private static readonly MapColour MiddleDate = new MapColour(240, 100, 40);
    private static readonly MapColour LastDate = new MapColour(110, 0, 38);

    // How much of its colour an unchanged province loses.
    private const double Pale = 0.72;
    private const double PaleCore = 0.35;

    /// <summary>The colour of a province.</summary>
    /// <param name="view">The view.</param>
    /// <param name="provinceId">The province.</param>
    /// <returns>Its colour, or null for land that belongs to nobody and did not change.</returns>
    public static MapColour? ColourOf(ConquestView view, string provinceId)
    {
        ArgumentNullException.ThrowIfNull(view);
        LandChange? change = view.ChangeOf(provinceId);
        if (change == null || !view.Shows(change))
        {
            return PaleColourOf(view, provinceId);
        }

        switch (view.Choices.ColourBy)
        {
            case ConquestColours.How:
                return LandChangeKinds.ColourOf(change.Kind);
            case ConquestColours.When:
                return ColourOfDate(view.PlaceOfDate(change.SinceDateId), view.DatesOfChanges.Count);
            default:
                return StateColour(view, change.GainerId);
        }
    }

    /// <summary>
    /// The stripes of a province, when the colours say who gained it: two
    /// parts of the gainer, one of the loser (for a new vassal, its own colour).
    /// </summary>
    /// <param name="view">The view.</param>
    /// <param name="provinceId">The province.</param>
    /// <returns>Three colours, the main one first, or null for no stripes.</returns>
    public static IReadOnlyList<MapColour>? StripesOf(ConquestView view, string provinceId)
    {
        ArgumentNullException.ThrowIfNull(view);
        LandChange? change = view.ChangeOf(provinceId);
        if (change == null || !view.Shows(change) || view.Choices.ColourBy != ConquestColours.Who || change.Kind == LandChangeKind.Settled)
        {
            return null;
        }

        bool isVassal = change.Kind == LandChangeKind.Vassalised || change.Kind == LandChangeKind.ChangedOverlord;
        MapColour main = StateColour(view, change.GainerId);
        MapColour other = StateColour(view, isVassal ? change.HolderAfterId : change.LoserId);
        return new[] { main, main, other };
    }

    /// <summary>The legend of the view.</summary>
    /// <param name="view">The view.</param>
    /// <returns>One line per state, kind or date shown, then the provinces without a change.</returns>
    public static MapLegend LegendOf(ConquestView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        string title = "Conquests: " + view.LabelOf(view.Choices.FromDateId) + " to " + view.LabelOf(view.ToDateId);
        if (!view.IsForward)
        {
            return MapLegend.FromLines(title, Array.Empty<LegendEntry>(), "The second date must come after the first one.");
        }

        List<LandChange> shown = new List<LandChange>();
        foreach (LandChange change in view.Changes)
        {
            if (view.Shows(change))
            {
                shown.Add(change);
            }
        }

        return MapLegend.FromLines(title, LinesOf(view, shown), NoteOf(view, shown.Count));
    }

    /// <summary>The colour of a state, or grey for nobody.</summary>
    /// <param name="view">The view.</param>
    /// <param name="stateId">The state, or null.</param>
    /// <returns>Its colour.</returns>
    public static MapColour StateColour(ConquestView view, string? stateId)
    {
        ArgumentNullException.ThrowIfNull(view);
        return stateId == null ? Nobody : view.After.States.FindState(stateId)?.Colour ?? Nobody;
    }

    private static MapColour? PaleColourOf(ConquestView view, string provinceId)
    {
        string? holder = view.After.HolderOf(provinceId);
        if (holder == null)
        {
            return null;
        }

        bool isCore = holder == view.Choices.FocusStateId && view.ChangeOf(provinceId) == null;
        return MapColour.Blend(StateColour(view, holder), White, isCore ? PaleCore : Pale);
    }

    private static List<LegendEntry> LinesOf(ConquestView view, List<LandChange> shown)
    {
        List<LegendEntry> lines = new List<LegendEntry>();
        switch (view.Choices.ColourBy)
        {
            case ConquestColours.How:
                foreach (LandChangeKind kind in LandChangeKinds.All)
                {
                    AddLine(lines, LandChangeKinds.ColourOf(kind), LandChangeKinds.NameOf(kind), shown.FindAll(change => change.Kind == kind).Count, null);
                }

                break;
            case ConquestColours.When:
                IReadOnlyList<string> dates = view.DatesOfChanges;
                for (int i = 0; i < dates.Count; i++)
                {
                    AddLine(lines, ColourOfDate(i, dates.Count), view.LabelOf(dates[i]), shown.FindAll(change => change.SinceDateId == dates[i]).Count, null);
                }

                break;
            default:
                foreach (StateBalance balance in view.Balances)
                {
                    AddLine(lines, StateColour(view, balance.StateId), view.NameOf(balance.StateId),
                        shown.FindAll(change => change.GainerId == balance.StateId).Count, balance.StateId);
                }

                AddLine(lines, Nobody, LandChangeKinds.NameOf(LandChangeKind.Abandoned), shown.FindAll(change => change.GainerId == null).Count, null);
                break;
        }

        return lines;
    }

    // A line nobody needs is left out.
    private static void AddLine(List<LegendEntry> lines, MapColour colour, string label, int count, string? stateId)
    {
        if (count > 0)
        {
            lines.Add(new LegendEntry(colour, label, count) { StateId = stateId });
        }
    }

    private static string NoteOf(ConquestView view, int shownCount)
    {
        bool front = view.Choices.ShowFronts && view.Fronts.Count > 0;
        if (shownCount == 0 && !front)
        {
            return view.Changes.Count == 0 ? "Nothing changed hands." : "Every change is hidden by the choices of the window.";
        }

        string note = view.Choices.ColourBy == ConquestColours.Who && shownCount > 0 ? "Who gained; stripes: from whom. " : "";
        return (note + (front ? "Thick line: the front reached; dashed: before." : "")).Trim();
    }

    private static MapColour ColourOfDate(int index, int count)
    {
        double place = count <= 1 ? 0.5 : index / (double)(count - 1);
        return place <= 0.5
            ? MapColour.Blend(FirstDate, MiddleDate, place * 2)
            : MapColour.Blend(MiddleDate, LastDate, (place - 0.5) * 2);
    }
}
