// MainWindowMapModes.cs (subset 3.3 Interface)
//
// WHAT: another part of the MainWindow class ("partial class"): map modes
// and the attribute panel.
//   - The modes (MapModeList.cs): "Provinces" (each its own colour), then one
//     per attribute the user created, and for a group family one per level,
//     largest first ("Geography: Region"). A new attribute is shown at once.
//   - Switching: the "Map mode" list, or (step 8) keys 1 to 9 and 0 for the
//     first ten modes; each name in the list starts with its key.
//   - The legend (step 8): a box floating in the map's lower-left corner
//     (LegendBox.cs), made again after every change of the map; the L key
//     hides or shows it.
//   - While a group level is shown, a click with the Select tool selects the
//     whole group (SelectTool.GroupOf).
//
// WHY: Alban's rule (5 December 2026): each attribute the user creates
// becomes its own map mode automatically. His choice for step 8 (decision
// card, 5 December 2026): keep the list, add keys, and a floating legend
// that L hides, so the map keeps as much room as possible.

using System;
using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Input;
using FantasyMap.Model.Attributes;
using FantasyMap.Model.Geometry;
using FantasyMap.Model.MapDocument;
using FantasyMap.Presentation.Rendering;

namespace FantasyMap.Presentation.Interface;

/// <summary>Map modes, the legend and the attribute panel of the main window (see the file header).</summary>
public sealed partial class MainWindow
{
    // The modes shown in the list, in order (rebuilt at every attribute change).
    private List<MapModeEntry> modes = new List<MapModeEntry>();
    private bool fillingModes;
    private bool modesConnected;
    private bool legendWanted = true;

    // The editor whose change notices the modes and the legend follow (the open map's).
    private MapEditor? followedEditor;

    /// <summary>The attribute whose map mode is shown, or null for plain provinces.</summary>
    public string? ShownAttributeId { get; private set; }

    /// <summary>For a group family: the level shown; otherwise null.</summary>
    public string? ShownLevelId { get; private set; }

    /// <summary>The map modes in the order of the list (for tests).</summary>
    public IReadOnlyList<MapModeEntry> MapModes
    {
        get { return modes; }
    }

    /// <summary>True while the legend should be shown (the L key switches it).</summary>
    public bool LegendWanted
    {
        get { return legendWanted; }
        set
        {
            legendWanted = value;
            UpdateLegend();
        }
    }

    /// <summary>Shows the map mode of an attribute, or plain provinces (null).</summary>
    /// <param name="attributeId">The attribute's ID, or null.</param>
    /// <param name="levelId">For a group family: the level (null: its largest level).</param>
    public void ShowMapMode(string? attributeId, string? levelId = null)
    {
        ShownAttributeId = attributeId;
        ShownLevelId = levelId;
        FillMapModes();
    }

    /// <summary>Shows the mode at a position of the list (what a key does).</summary>
    /// <param name="position">The position, from 0; nothing happens when there is no such mode.</param>
    public void ShowMapModeAt(int position)
    {
        if (position < 0 || position >= modes.Count)
        {
            return;
        }

        ShownAttributeId = modes[position].AttributeId;
        ShownLevelId = modes[position].LevelId;
        fillingModes = true;
        MapModeBox.SelectedIndex = position;
        fillingModes = false;
        ApplyMapMode();
    }

    // Called when a map is opened: the panel, the list and the legend follow the new map.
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
            followedEditor.Changed -= OnMapEdited;
        }

        followedEditor = editor;
        editor.AttributesChanged += OnAttributesChanged;
        editor.Changed += OnMapEdited;
        ShownAttributeId = null;
        AttributeSidePanel.Attach(session);
        FillMapModes();
    }

    private void OnAttributesChanged(object? sender, EventArgs e)
    {
        FillMapModes();
    }

    // A shape edit (a split, a merge, an erased province) changes the counts.
    private void OnMapEdited(object? sender, ProvinceChanges e)
    {
        UpdateLegend();
    }

    // Rebuilds the list (names may have changed) and applies the shown mode;
    // a shown attribute or level that was deleted falls back (MapModeList.PositionOf).
    private void FillMapModes()
    {
        modes = MapModeList.Build(session?.Editor.Attributes ?? AttributeBook.Empty);
        int shown = MapModeList.PositionOf(modes, ShownAttributeId, ShownLevelId);
        ShownAttributeId = modes[shown].AttributeId;
        ShownLevelId = modes[shown].LevelId;
        List<string> names = new List<string>();
        foreach (MapModeEntry mode in modes)
        {
            names.Add(mode.KeyLabel.Length > 0 ? mode.KeyLabel + "  " + mode.Name : mode.Name);
        }

        fillingModes = true;
        MapModeBox.ItemsSource = names;
        MapModeBox.SelectedIndex = shown;
        fillingModes = false;
        ApplyMapMode();
    }

    // A mode picked in the list (not while the list is being filled).
    private void OnMapModePicked()
    {
        if (!fillingModes && MapModeBox.SelectedIndex >= 0)
        {
            ShowMapModeAt(MapModeBox.SelectedIndex);
        }
    }

    // Keys 1 to 9 and 0 show the first ten modes and L hides or shows the
    // legend, unless the key is typing in a box or comes with Ctrl, Cmd,
    // Alt or Shift (called by OnKeyDown, MainWindowToolbar.cs).
    private bool TryMapModeKey(KeyEventArgs e)
    {
        if (e.Source is TextBox || e.KeyModifiers != KeyModifiers.None)
        {
            return false;
        }

        if (e.Key == Key.L)
        {
            LegendWanted = !LegendWanted;
            return true;
        }

        int position = MapModeList.PositionOfKey(e.Key);
        if (position < 0 || position >= modes.Count)
        {
            return false;
        }

        ShowMapModeAt(position);
        return true;
    }

    // Gives the painter the colouring of the shown mode, redraws, and remakes the legend.
    private void ApplyMapMode()
    {
        if (ShownAttributeId == null || session == null)
        {
            MapArea.Painter.Colouring = new DistinctColouring();
            if (session != null)
            {
                session.Selection.GroupOf = null;
            }
        }
        else
        {
            EditingSession shown = session;
            MapArea.Painter.Colouring = new AttributeColouring(() => shown.Editor.Attributes, ShownAttributeId, ShownLevelId);
            session.Selection.GroupOf = ShownLevelId == null ? null : GroupSelector(shown, ShownAttributeId, ShownLevelId);
        }

        MapArea.RedrawMap();
        UpdateLegend();
    }

    // Makes the legend of the shown mode again (counts change with every edit).
    private void UpdateLegend()
    {
        Legend.IsVisible = legendWanted && session != null;
        if (!Legend.IsVisible)
        {
            return;
        }

        ProvinceMap map = session!.Editor.Map;
        if (ShownAttributeId == null)
        {
            Legend.Show(MapLegend.ForPlainProvinces(map.ProvinceCount));
            return;
        }

        List<string> ids = new List<string>(map.ProvinceCount);
        foreach (Province province in map.Provinces)
        {
            ids.Add(province.Id);
        }

        Legend.Show(MapLegend.For(session.Editor.Attributes, ShownAttributeId, ShownLevelId, ids));
    }

    // For the Select tool: every province of the clicked province's group on the shown level.
    private static Func<string, IReadOnlyList<string>> GroupSelector(EditingSession shown, string familyId, string levelId)
    {
        return provinceId =>
        {
            AttributeBook book = shown.Editor.Attributes;
            AttributeDefinition? family = book.Find(familyId);
            AttributeValue? value = book.ValueOf(familyId, provinceId);
            ProvinceGroup? group = family == null || value == null || !value.Fits(family) ? null : family.GroupAtLevel(value.ChoiceId!, levelId);
            if (group == null)
            {
                return new[] { provinceId };
            }

            return book.ProvincesInGroup(familyId, group.Id).FindAll(shown.Editor.Map.HasProvince);
        };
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
        return "   |   " + attribute.Name + ": " + AttributeColours.Describe(attribute, value, ShownLevelId);
    }
}
