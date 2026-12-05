// MainWindowMapModes.cs (subset 3.3 Interface)
//
// WHAT: another part of the MainWindow class ("partial class"): map modes
// and the attribute panel.
//   - The modes (MapModeList.cs): "Provinces" (each its own colour), then one
//     per attribute the user created, and for a group family one per level,
//     largest first ("Geography: Region"). A new attribute is shown at once.
//   - Switching (step 8): a button in the bar under the map (MapModeBar.cs),
//     or keys 1 to 9 and 0 (the first ten modes).
//   - The legend (step 8): a box in the map's lower-left corner (LegendBox.cs),
//     made again after every change of the map, shown or hidden by the bar's
//     "Legend" box.
//   - While a group level is shown, a click with the Select tool selects the
//     whole group (SelectTool.GroupOf).
//
// WHY: Alban's rule (5 December 2026): each attribute the user creates
// becomes its own map mode automatically. The step 8 layout (Paradox-like,
// see docs/steps/step-08.md): buttons under the map, keys, and a legend in
// the map's corner.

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
    // The modes shown in the bar, in order (rebuilt at every attribute change).
    private List<MapModeEntry> modes = new List<MapModeEntry>();
    private bool modesConnected;

    // The editor whose change notices the modes and the legend follow (the open map's).
    private MapEditor? followedEditor;

    /// <summary>The attribute whose map mode is shown, or null for plain provinces.</summary>
    public string? ShownAttributeId { get; private set; }

    /// <summary>For a group family: the level shown; otherwise null.</summary>
    public string? ShownLevelId { get; private set; }

    /// <summary>The map modes in the order of the bar (for tests).</summary>
    public IReadOnlyList<MapModeEntry> MapModes
    {
        get { return modes; }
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

    /// <summary>Shows the mode at a position of the bar (what a button or a key does).</summary>
    /// <param name="position">The position, from 0; nothing happens when there is no such mode.</param>
    public void ShowMapModeAt(int position)
    {
        if (position < 0 || position >= modes.Count)
        {
            return;
        }

        ShownAttributeId = modes[position].AttributeId;
        ShownLevelId = modes[position].LevelId;
        ModeBar.Press(position);
        ApplyMapMode();
    }

    // Called when a map is opened: the panel, the bar and the legend follow the new map.
    private void ConnectAttributes(MapEditor editor)
    {
        if (!modesConnected)
        {
            modesConnected = true;
            ModeBar.ModeClicked += (sender, position) => ShowMapModeAt(position);
            ModeBar.LegendToggled += (sender, wanted) => UpdateLegend();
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
        ModeBar.Show(modes, shown);
        ApplyMapMode();
    }

    // Keys 1 to 9 and 0 show the first ten modes, unless the key is typing
    // in a box or comes with Ctrl, Cmd or Alt (OnKeyDown, MainWindowToolbar.cs).
    private bool TryMapModeKey(KeyEventArgs e)
    {
        if (e.Source is TextBox || e.KeyModifiers != KeyModifiers.None)
        {
            return false;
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
        Legend.IsVisible = ModeBar.LegendWanted && session != null;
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
