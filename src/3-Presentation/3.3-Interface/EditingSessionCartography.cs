// EditingSessionCartography.cs
//
// WHAT: the Cartography layer of a session: its tool, showing it in the map
// view, and switching it on and off.
//
// WHY SWITCHING WORKS IN VIEW MODE TOO: a map in view mode cannot be
// changed, and "shown" is saved in the map. A reader must still be able to
// look at the map with or without its drawings, so there the switch is only
// remembered by this session.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Cartography;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Presentation.EditingTools;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The Cartography layer of a session (see the file header).</summary>
public sealed partial class EditingSession
{
    // In view mode: what the reader chose; null to follow the map.
    private bool? shownForReader;

    /// <summary>Raised when the layer changed or was switched on or off.</summary>
    public event EventHandler? CartographyShown;

    /// <summary>The Cartography tool.</summary>
    public CartographyTool Cartographer { get; private set; } = null!;

    /// <summary>True when the Cartography layer is drawn.</summary>
    public bool ShowsCartography
    {
        get { return view.ShowsCartography; }
    }

    /// <summary>Switches the Cartography layer on or off.</summary>
    /// <param name="shown">True to draw it.</param>
    public void ShowCartography(bool shown)
    {
        if (Editor.ViewMode)
        {
            shownForReader = shown;
            RefreshCartography();
            return;
        }

        Editor.SetCartographyLook(Editor.Cartography.Look with { Shown = shown });
    }

    private void ConnectCartography()
    {
        Cartographer = new CartographyTool(view, Editor);
        Cartographer.StatusMessage += (sender, message) => StatusMessage?.Invoke(this, message);
        Editor.CartographyChanged += OnCartographyChanged;
        Editor.ViewModeChanged += OnCartographyChanged;
        Editor.AttributesChanged += OnWaterMayHaveChanged;
        Editor.ShownDateChanged += OnWaterMayHaveChanged;
        RefreshCartography();
    }

    private void DisconnectCartography()
    {
        Editor.CartographyChanged -= OnCartographyChanged;
        Editor.ViewModeChanged -= OnCartographyChanged;
        Editor.AttributesChanged -= OnWaterMayHaveChanged;
        Editor.ShownDateChanged -= OnWaterMayHaveChanged;
        view.ShowCartography(CartographyBook.Empty, null);
    }

    private void OnCartographyChanged(object? sender, EventArgs e)
    {
        if (!Editor.ViewMode)
        {
            shownForReader = null;
        }

        RefreshCartography();
    }

    // The sea may be the provinces with some value ("Sea"): a change of
    // values, or another date, may then move the coasts.
    private void OnWaterMayHaveChanged(object? sender, EventArgs e)
    {
        if (view.ShowsCartography && Editor.Cartography.Look.WaterAttributeId != null)
        {
            RefreshCartography();
        }
    }

    private void RefreshCartography()
    {
        CartographyBook book = Editor.Cartography;
        if (shownForReader != null)
        {
            book = book.WithLook(book.Look with { Shown = shownForReader.Value });
        }

        view.ShowCartography(book, book.Look.Shown ? WaterProvinces(Editor.Attributes, book.Look, Editor.Map) : null);
        CartographyShown?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>The provinces that the look says are water.</summary>
    /// <param name="attributes">The values at the date shown.</param>
    /// <param name="look">The look of the layer.</param>
    /// <param name="map">The provinces.</param>
    /// <returns>Their IDs, or null when the look names no water.</returns>
    public static HashSet<string>? WaterProvinces(AttributeBook attributes, CartographyLook look, ProvinceMap map)
    {
        ArgumentNullException.ThrowIfNull(attributes);
        ArgumentNullException.ThrowIfNull(look);
        ArgumentNullException.ThrowIfNull(map);
        if (look.WaterAttributeId == null || look.WaterValueId == null || attributes.Find(look.WaterAttributeId) == null)
        {
            return null;
        }

        HashSet<string> water = new HashSet<string>(StringComparer.Ordinal);
        foreach (KeyValuePair<string, AttributeValue> value in attributes.ValuesOf(look.WaterAttributeId))
        {
            if (value.Value.ChoiceId == look.WaterValueId && map.HasProvince(value.Key))
            {
                water.Add(value.Key);
            }
        }

        return water;
    }
}
