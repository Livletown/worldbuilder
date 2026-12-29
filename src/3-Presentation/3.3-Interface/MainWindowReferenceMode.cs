// MainWindowReferenceMode.cs (subset 3.3 Interface)
//
// WHAT: another part of the MainWindow class ("partial class"): the
// "Second map mode" controls of the Display tab (0.45.0). They choose a SECOND map
// mode, looked at while the shown one is painted, for example the terrain
// while cultures are painted (the project owner's request of 8 December
// 2026). Two ways of showing it, which can be used together (his choice):
//   - "Its borders and names" (on by default): the second mode's borders,
//     purple and dashed, and the names of its regions in italics;
//   - "Strength of its colours": a slider that lays the second mode's colours over the
//     shown ones (0 = not at all).
// The drawing itself is MapPainterReference.cs (subset 3.1). The hovered
// province's value in the second mode is added to the status line.
//
// WHY NOT SAVED: like the zoom, it is a way of looking at the map while
// working, not part of the map; the file format does not change. A new map
// starts with nothing chosen.
//
// The hovered province's value is not written for the rulers', holders'
// and relations modes (their words depend on the shown mode's state).
//
// The list holds every map mode, whatever tag is chosen for the "Map mode"
// list, so a reference never vanishes because of a tag filter. A chosen
// mode whose attribute (or level) is deleted falls back to "(none)".

using System;
using System.Collections.Generic;
using Avalonia.Controls;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The second map mode looked at while painting (see the file header).</summary>
public sealed partial class MainWindow
{
    /// <summary>The first line of the "Second map mode" list: no second map mode.</summary>
    public const string NoReferenceLabel = "(none)";

    // The modes of the "Second map mode" list, after its first line "(none)".
    private List<MapModeEntry> referenceModes = new List<MapModeEntry>();
    private bool fillingReference;

    // What the painter's second mode was made for (the session, then the
    // mode): it is made again only when one of them changes, so its names
    // are not placed again after every edit or slider move (NameLabels.cs
    // compares the colouring by reference).
    private (EditingSession? Session, bool Has, string? AttributeId, string? LevelId) referenceMadeFor;

    /// <summary>True while a second map mode is chosen in "Second map mode".</summary>
    public bool HasReferenceMode { get; private set; }

    /// <summary>The attribute of the second map mode, or null (plain provinces, or none: see HasReferenceMode).</summary>
    public string? ReferenceAttributeId { get; private set; }

    /// <summary>The level of the second map mode (as for ShownLevelId), or null.</summary>
    public string? ReferenceLevelId { get; private set; }

    /// <summary>Chooses the second map mode, or none.</summary>
    /// <param name="shown">True to show one; false for none (the other two are then ignored).</param>
    /// <param name="attributeId">Its attribute, or null for plain provinces.</param>
    /// <param name="levelId">For a group family or States: the level; otherwise null.</param>
    public void ShowReferenceMode(bool shown, string? attributeId, string? levelId = null)
    {
        HasReferenceMode = shown;
        ReferenceAttributeId = shown ? attributeId : null;
        ReferenceLevelId = shown ? levelId : null;
        FillReferenceModes();
    }

    // Connects the three controls (called once, with the Map mode list, by ConnectAttributes).
    private void ConnectReferenceControls()
    {
        ReferenceModeBox.SelectionChanged += (sender, e) => OnReferenceModePicked();
        ReferenceBordersCheck.IsCheckedChanged += (sender, e) => ApplyReferenceLook();
        ReferenceBlendSlider.ValueChanged += (sender, e) => ApplyReferenceLook();
    }

    // Rebuilds the "Second map mode" list (names may have changed) and applies the choice.
    private void FillReferenceModes()
    {
        AttributeBook book = session == null ? AttributeBook.Empty : session.Editor.Attributes;
        bool showHidden = session != null && session.ShowHidden;
        Func<string, int>? deepest = session == null ? null : DeepestLevel;
        CharacterBook? people = session == null ? null : session.Editor.Characters;
        referenceModes = InUserOrder(MapModeList.Build(book, showHidden, null, deepest, people));  // no tag: every mode
        int chosen = HasReferenceMode ? ExactPositionOf(referenceModes, ReferenceAttributeId, ReferenceLevelId) : -1;
        if (chosen < 0)
        {
            // Nothing chosen, or the chosen mode no longer exists.
            HasReferenceMode = false;
            ReferenceAttributeId = null;
            ReferenceLevelId = null;
        }

        List<string> names = new List<string> { NoReferenceLabel };
        foreach (MapModeEntry mode in referenceModes)
        {
            names.Add(mode.Name);
        }

        fillingReference = true;
        ReferenceModeBox.ItemsSource = names;
        ReferenceModeBox.SelectedIndex = chosen + 1;
        fillingReference = false;
        ApplyReferenceMode();
    }

    // The position of exactly this mode in a list, or -1 (no fallback to
    // another level, unlike MapModeList.PositionOf: a reference that is gone
    // is simply no longer shown).
    private static int ExactPositionOf(List<MapModeEntry> list, string? attributeId, string? levelId)
    {
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i].AttributeId == attributeId && list[i].LevelId == levelId)
            {
                return i;
            }
        }

        return -1;
    }

    // A line picked in the "Second map mode" list (not while it is being filled).
    private void OnReferenceModePicked()
    {
        int index = ReferenceModeBox.SelectedIndex;
        if (fillingReference || index < 0)
        {
            return;
        }

        HasReferenceMode = index > 0;
        ReferenceAttributeId = index > 0 ? referenceModes[index - 1].AttributeId : null;
        ReferenceLevelId = index > 0 ? referenceModes[index - 1].LevelId : null;
        ApplyReferenceMode();
    }

    // Gives the painter the second mode (made again only when the choice or
    // the map changed), then how it is shown, and redraws.
    private void ApplyReferenceMode()
    {
        (EditingSession? Session, bool Has, string? AttributeId, string? LevelId) wanted = (session, HasReferenceMode && Conquests == null, ReferenceAttributeId, ReferenceLevelId);
        if (wanted != referenceMadeFor)
        {
            referenceMadeFor = wanted;
            MapArea.Painter.Reference = wanted.Has && session != null ? ReferenceColouringOf(session) : null;
        }

        ApplyReferenceLook();
    }

    // Gives the painter the check box and the slider, and redraws.
    private void ApplyReferenceLook()
    {
        ReferenceBordersCheck.IsEnabled = HasReferenceMode;
        ReferenceBlendGroup.IsEnabled = HasReferenceMode;
        MapArea.Painter.ReferenceBorders = ReferenceBordersCheck.IsChecked == true;
        MapArea.Painter.ReferenceOpacity = ReferenceBlendSlider.Value / 100.0;
        MapArea.RedrawMap();
    }

    // The colouring of the second mode (as ApplyMapMode does for the shown one).
    private IProvinceColouring ReferenceColouringOf(EditingSession shown)
    {
        if (ReferenceAttributeId == null)
        {
            return new DistinctColouring();
        }

        if (FunctionMapModes.IsFunctionMode(ReferenceLevelId))
        {
            // Rulers, holders and relations (format 1.15 and later); the
            // relations mode is drawn with nobody chosen.
            return new FunctionColouring(() => shown.Editor.Attributes, () => shown.Editor.Characters,
                () => CharactersWindow.ShownNumber(shown.Editor), ReferenceAttributeId, ReferenceLevelId!);
        }

        return new AttributeColouring(() => shown.Editor.Attributes, ReferenceAttributeId, ReferenceLevelId);
    }

    // The hovered province's value in the second mode, for the status line ("" for none).
    private string DescribeReferenceValue(string provinceId)
    {
        string? attributeId = ReferenceAttributeId;
        if (session == null || !HasReferenceMode || attributeId == null || FunctionMapModes.IsFunctionMode(ReferenceLevelId))
        {
            return "";
        }

        AttributeDefinition? attribute = session.Editor.Attributes.Find(attributeId);
        if (attribute == null)
        {
            return "";
        }

        AttributeValue? value = session.Editor.Attributes.ValueOf(attribute.Id, provinceId);
        return "   |   also: " + attribute.Name + ": " + AttributeColours.Describe(attribute, value, ReferenceLevelId);
    }
}
