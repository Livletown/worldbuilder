// MainWindowMapModes.cs (subset 3.3 Interface)
//
// WHAT: another part of the MainWindow class ("partial class"): the map
// mode list and the attribute panel (step 7). The list holds "Provinces"
// (each its own colour) and one entry per attribute the user created, and
// for a group family one entry per level, largest first ("Geography:
// Region"); picking one recolours the map. A new attribute is shown at once.
// While a group level is shown, a click with the Select tool selects the
// whole group (SelectTool.GroupOf).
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
    // The attribute (and, for a group family, the level) of each entry of
    // the map mode list after the first ("Provinces"), in the same order.
    private readonly List<(string AttributeId, string? LevelId)> modeEntries = new List<(string AttributeId, string? LevelId)>();
    private bool fillingModes;
    private bool modesConnected;

    // The editor whose attribute notices the list follows (the open map's).
    private MapEditor? followedEditor;

    /// <summary>The attribute whose map mode is shown, or null for plain provinces.</summary>
    public string? ShownAttributeId { get; private set; }

    /// <summary>For a group family: the level shown; otherwise null.</summary>
    public string? ShownLevelId { get; private set; }

    /// <summary>Shows the map mode of an attribute, or plain provinces (null).</summary>
    /// <param name="attributeId">The attribute's ID, or null.</param>
    /// <param name="levelId">For a group family: the level (null: its largest level).</param>
    public void ShowMapMode(string? attributeId, string? levelId = null)
    {
        ShownAttributeId = attributeId;
        ShownLevelId = levelId;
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
        modeEntries.Clear();
        List<string> names = new List<string> { "Provinces (each its own colour)" };
        int shownIndex = 0;
        AttributeBook book = session?.Editor.Attributes ?? AttributeBook.Empty;
        foreach (AttributeDefinition attribute in book.Attributes)
        {
            string name = attribute.Name.Length > 0 ? attribute.Name : "(no name)";
            if (attribute.Kind == AttributeKind.Groups)
            {
                // One entry per level, largest first. The level to show: the
                // one asked for if it still exists, otherwise the largest.
                string wantedLevel = attribute.Levels[attribute.Levels.Count - 1].Id;
                if (ShownLevelId != null && attribute.LevelIndex(ShownLevelId) >= 0)
                {
                    wantedLevel = ShownLevelId;
                }

                for (int i = attribute.Levels.Count - 1; i >= 0; i--)
                {
                    GroupLevel level = attribute.Levels[i];
                    modeEntries.Add((attribute.Id, level.Id));
                    names.Add(name + ": " + (level.Name.Length > 0 ? level.Name : "(no name)"));
                    if (attribute.Id == ShownAttributeId && level.Id == wantedLevel)
                    {
                        shownIndex = names.Count - 1;
                    }
                }
            }
            else if (attribute.Kind != AttributeKind.FromNewerApp)
            {
                modeEntries.Add((attribute.Id, null));
                names.Add(name);
                if (attribute.Id == ShownAttributeId)
                {
                    shownIndex = names.Count - 1;
                }
            }
        }

        // Entry 0 is plain provinces (the shown attribute was deleted, or none was shown).
        ShownAttributeId = shownIndex == 0 ? null : modeEntries[shownIndex - 1].AttributeId;
        ShownLevelId = shownIndex == 0 ? null : modeEntries[shownIndex - 1].LevelId;
        MapModeBox.ItemsSource = names;
        MapModeBox.SelectedIndex = shownIndex;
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
        ShownAttributeId = index == 0 ? null : modeEntries[index - 1].AttributeId;
        ShownLevelId = index == 0 ? null : modeEntries[index - 1].LevelId;
        ApplyMapMode();
    }

    // Gives the painter the colouring of the shown mode and redraws.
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
