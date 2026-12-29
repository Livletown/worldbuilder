// ConquestColouring.cs
//
// WHAT: the colours of the Conquests view on the map (0.107.0): which state
// gained each province between two dates, how, or when. The colours are chosen
// in the model (ConquestPalette.cs, subset 1.27); this class only turns them
// into screen colours, and names the states as they are at the second date.
//
// WHY A COLOURING LIKE THE MAP MODES: the painter, the names on the map and
// the exports then need to know nothing about conquests.
//
// Flags are not laid over the provinces here: they would hide the colours that
// say what changed.

using System;
using System.Collections.Generic;
using Avalonia.Media;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Conquests;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.Labels;

namespace Worldbuilder.Presentation.Rendering;

/// <summary>Colours provinces by what changed hands between two dates (see the file header).</summary>
public sealed class ConquestColouring : IProvinceColouring, ICityColouring, IRegionNaming, IStripedColouring
{
    /// <summary>Creates the colouring of a view.</summary>
    /// <param name="view">What changed, already worked out.</param>
    public ConquestColouring(ConquestView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        View = view;
    }

    /// <summary>What is shown.</summary>
    public ConquestView View { get; }

    /// <summary>The key of the map mode "top states": names shown or hidden there are shown or hidden here.</summary>
    public string ModeKey
    {
        get { return MapLook.ModeKey(View.Choices.StatesId, StateLevels.KeyOf(0)); }
    }

    /// <inheritdoc/>
    public object? ValuesVersion
    {
        get { return View; }
    }

    /// <inheritdoc/>
    public Color ColourOf(Province province)
    {
        return ValueColourOf(province) ?? AttributeColouring.NoValueColour;
    }

    /// <inheritdoc/>
    public Color? ValueColourOf(Province province)
    {
        ArgumentNullException.ThrowIfNull(province);
        MapColour? colour = ConquestPalette.ColourOf(View, province.Id);
        return colour == null ? null : ScreenColour(colour.Value);
    }

    /// <inheritdoc/>
    public IReadOnlyList<Color>? StripesOf(Province province)
    {
        ArgumentNullException.ThrowIfNull(province);
        IReadOnlyList<MapColour>? colours = ConquestPalette.StripesOf(View, province.Id);
        if (colours == null)
        {
            return null;
        }

        List<Color> stripes = new List<Color>();
        foreach (MapColour colour in colours)
        {
            stripes.Add(ScreenColour(colour));
        }

        return stripes;
    }

    /// <summary>The colour of the state a city belongs to at the second date.</summary>
    /// <param name="cityId">The city.</param>
    /// <returns>The colour, or null for no state.</returns>
    public Color? CityColourOf(string cityId)
    {
        ArgumentNullException.ThrowIfNull(cityId);
        string? holder = View.After.HolderOf(cityId);
        return holder == null ? null : ScreenColour(ConquestPalette.StateColour(View, holder));
    }

    /// <summary>The state that holds a province at the second date.</summary>
    /// <param name="provinceId">The province.</param>
    /// <returns>The state's ID, or null for none.</returns>
    public string? RegionKeyOf(string provinceId)
    {
        ArgumentNullException.ThrowIfNull(provinceId);
        return View.After.HolderOf(provinceId);
    }

    /// <inheritdoc/>
    public string NameOfRegion(string key, ProvinceMap map, StateNameStyle stateNames)
    {
        ArgumentNullException.ThrowIfNull(key);
        PoliticalState? state = View.After.States.FindState(key);
        return state == null ? "" : StateColours.MapNameOf(View.After.States, state, stateNames);
    }

    /// <inheritdoc/>
    public bool IsItalicRegion(string key)
    {
        ArgumentNullException.ThrowIfNull(key);
        PoliticalState? state = View.After.States.FindState(key);
        return state != null && StateColours.IsNamedWithUpper(View.After.States, state);
    }

    /// <inheritdoc/>
    public string? StateIdOfRegion(string key)
    {
        return null;  // no flags: see the file header
    }

    /// <summary>Holders have no larger groups here: always 0.</summary>
    /// <param name="firstProvinceId">One province.</param>
    /// <param name="secondProvinceId">Another province.</param>
    /// <returns>0.</returns>
    public int LargerGroupsApart(string firstProvinceId, string secondProvinceId)
    {
        return 0;
    }

    private static Color ScreenColour(MapColour colour)
    {
        return Color.FromRgb(colour.Red, colour.Green, colour.Blue);
    }
}
