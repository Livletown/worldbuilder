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
using Worldbuilder.Model.Cartography;
using Worldbuilder.Presentation.EditingTools;
using Worldbuilder.Presentation.Rendering;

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
        view.CartographyPainter.OwnPictures = OwnPictures;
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

        view.ShowCartography(book, book.Look.Shown ? CartographyWater.Of(Editor.Attributes, book.Look, Editor.Map) : null);
        CartographyShown?.Invoke(this, EventArgs.Empty);
    }
}
