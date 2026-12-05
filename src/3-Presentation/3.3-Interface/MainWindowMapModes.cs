// MainWindowMapModes.cs (subset 3.3 Interface)
//
// WHAT: another part of the MainWindow class ("partial class"): the map
// mode list and the attribute panel (step 7). The list holds "Provinces"
// (each its own colour) and one entry per attribute the user created;
// picking one recolours the map. A new attribute is shown at once.
//
// WHY: Alban's rule (5 December 2026): each attribute the user creates
// becomes its own map mode automatically. Step 8 adds a legend and quick
// switching by key; this file only keeps the list in step with the map.

using System;
using System.Collections.Generic;
using FantasyMap.Model.Attributes;
using FantasyMap.Model.MapDocument;
using FantasyMap.Presentation.Rendering;

namespace FantasyMap.Presentation.Interface;

/// <summary>Map modes and the attribute panel of the main window (see the file header).</summary>
public sealed partial class MainWindow
{
    // The attribute of each entry of the map mode list after the first
    // ("Provinces"), in the same order.
    private readonly List<string> modeAttributeIds = new List<string>();
    private bool fillingModes;
    private bool modesConnected;

    // The editor whose attribute notices the list follows (the open map's).
    private MapEditor? followedEditor;

    /// <summary>The attribute whose map mode is shown, or null for plain provinces.</summary>
    public string? ShownAttributeId { get; private set; }

    /// <summary>Shows the map mode of an attribute, or plain provinces (null).</summary>
    /// <param name="attributeId">The attribute's ID, or null.</param>
    public void ShowMapMode(string? attributeId)
    {
        ShownAttributeId = attributeId;
        FillMapModes();
    }

    // Called when a map is opened: the panel and the list follow the new map.
    private void ConnectAttributes(MapEditor editor)
    {
        if (!modesConnected)
        {
            modesConnected = true;
            MapModeBox.SelectionChanged += (sender, e) => OnMapModePicked();
            AttributeSidePanel.StatusMessage += (sender, message) => MessageText.Text = message;
            AttributeSidePanel.AttributeCreated += (sender, attributeId) => ShowMapMode(attributeId);
        }

        // Stop following the previous map's editor, then follow this one.
        if (followedEditor != null)
        {
            followedEditor.AttributesChanged -= OnAttributesChanged;
        }

        followedEditor = editor;
        editor.AttributesChanged += OnAttributesChanged;
        ShownAttributeId = null;
        AttributeSidePanel.Attach(session);
        FillMapModes();
    }

    private void OnAttributesChanged(object? sender, EventArgs e)
    {
        FillMapModes();
    }

    // Rebuilds the list (names may have changed) and applies the shown mode.
    private void FillMapModes()
    {
        fillingModes = true;
        modeAttributeIds.Clear();
        List<string> names = new List<string> { "Provinces (each its own colour)" };
        int selected = 0;
        AttributeBook book = session?.Editor.Attributes ?? AttributeBook.Empty;
        foreach (AttributeDefinition attribute in book.Attributes)
        {
            if (attribute.Kind == AttributeKind.FromNewerApp)
            {
                continue;
            }

            modeAttributeIds.Add(attribute.Id);
            names.Add(attribute.Name.Length > 0 ? attribute.Name : "(no name)");
            if (attribute.Id == ShownAttributeId)
            {
                selected = names.Count - 1;
            }
        }

        if (selected == 0)
        {
            // The shown attribute was deleted (or none was shown).
            ShownAttributeId = null;
        }

        MapModeBox.ItemsSource = names;
        MapModeBox.SelectedIndex = selected;
        fillingModes = false;
        ApplyMapMode();
    }

    private void OnMapModePicked()
    {
        if (fillingModes || MapModeBox.SelectedIndex < 0)
        {
            return;
        }

        int index = MapModeBox.SelectedIndex;
        ShownAttributeId = index == 0 ? null : modeAttributeIds[index - 1];
        ApplyMapMode();
    }

    // Gives the painter the colouring of the shown mode and redraws.
    private void ApplyMapMode()
    {
        if (ShownAttributeId == null || session == null)
        {
            MapArea.Painter.Colouring = new DistinctColouring();
        }
        else
        {
            EditingSession shown = session;
            MapArea.Painter.Colouring = new AttributeColouring(() => shown.Editor.Attributes, ShownAttributeId);
        }

        MapArea.RedrawMap();
    }

    // The value of the hovered province in the shown map mode, for the status line ("" for none).
    private string DescribeShownValue(string provinceId)
    {
        if (session == null || ShownAttributeId == null)
        {
            return "";
        }

        AttributeDefinition? attribute = session.Editor.Attributes.Find(ShownAttributeId);
        if (attribute == null)
        {
            return "";
        }

        AttributeValue? value = session.Editor.Attributes.ValueOf(attribute.Id, provinceId);
        return "   |   " + attribute.Name + ": " + AttributeColours.Describe(attribute, value);
    }
}
