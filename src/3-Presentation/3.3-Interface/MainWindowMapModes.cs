// MainWindowMapModes.cs (subset 3.3 Interface)
//
// WHAT: another part of the MainWindow class ("partial class"): map modes
// and the attribute panel.
//   - The modes (MapModeList.cs): "Provinces" (each its own colour), then one
//     per attribute the user created, and for a group family one per level,
//     largest first ("Geography: Region"). A new attribute is shown at once.
//   - Switching: the "Map mode" list, or (step 8) keys 1 to 9 and 0 for the
//     first ten modes; each name in the list starts with its key. Since
//     format 1.21 the user can rearrange the list (MainWindowModeOrder.cs).
//   - The legend (step 8): a box floating in the map's lower-left corner
//     (LegendBox.cs), made again after every change of the map; Shift+L
//     hides or shows it.
//   - While a group level (or a state level) is shown, a RIGHT click with
//     the Select tool selects the whole group or state (SelectTool.GroupOf,
//     MainWindowLevelClicks.cs; a left click selects one province since 0.35.0).
//
// WHY: the project owner's rule (5 December 2026): each attribute the user creates
// becomes its own map mode automatically. His choice for step 8 (decision
// card, 5 December 2026): keep the list, add keys, and a floating legend
// that a key hides, so the map keeps as much room as possible.

using System;
using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Conquests;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Time;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Map modes, the legend and the attribute panel of the main window (see the file header).</summary>
public sealed partial class MainWindow
{
    // The modes shown in the list, in order (rebuilt at every attribute change).
    private List<MapModeEntry> modes = new List<MapModeEntry>();
    private bool fillingModes;
    private bool modesConnected;
    private bool legendWanted = true;

    // The deepest level of each States attribute (by ID), remembered with
    // the attribute object and the timeline it was worked out from: the
    // mode list is rebuilt after every edit, but painting provinces changes
    // neither, so the walk over all dates is not repeated (see DeepestLevel).
    private readonly Dictionary<string, (object Attribute, object Timeline, int Level)> deepestLevels =
        new Dictionary<string, (object Attribute, object Timeline, int Level)>(StringComparer.Ordinal);

    // True while a legend update waits on the window's thread (see UpdateLegend).
    private bool legendPending;

    // The editor whose change notices the modes and the legend follow (the open map's).
    private MapEditor? followedEditor;

    /// <summary>The attribute whose map mode is shown, or null for plain provinces.</summary>
    public string? ShownAttributeId { get; private set; }

    /// <summary>For a group family: the level shown; for States: the level key (StateLevels.cs); otherwise null.</summary>
    public string? ShownLevelId { get; private set; }

    /// <summary>
    /// For a group family only: the level shown; otherwise null (format
    /// 1.12: a States map mode also has a level key, but painting and
    /// clicking work on single states, not on groups).
    /// </summary>
    public string? ShownGroupLevelId
    {
        get
        {
            AttributeDefinition? shown = ShownAttributeId == null || session == null ? null : session.Editor.Attributes.Find(ShownAttributeId);
            return shown != null && shown.Kind == AttributeKind.Groups ? ShownLevelId : null;
        }
    }

    /// <summary>The map modes in the order of the list (for tests).</summary>
    public IReadOnlyList<MapModeEntry> MapModes
    {
        get { return modes; }
    }

    /// <summary>True while the legend should be shown (View > Legend switches it).</summary>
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
        CloseConquests();  // MainWindowConquests.cs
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

        CloseConquests();  // MainWindowConquests.cs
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
            ConnectReferenceControls();  // the second map mode (MainWindowReferenceMode.cs)
            ConnectFlagsCheck();  // the "Flags" box (MainWindowFlags.cs)
        }

        // Stop following the previous map's editor, then follow this one.
        if (followedEditor != null)
        {
            followedEditor.AttributesChanged -= OnAttributesChanged;
            followedEditor.Changed -= OnMapEdited;
            followedEditor.CharactersChanged -= OnCharactersChanged;
        }

        followedEditor = editor;
        editor.AttributesChanged += OnAttributesChanged;
        editor.Changed += OnMapEdited;
        editor.CharactersChanged += OnCharactersChanged;
        ShownAttributeId = null;
        HasReferenceMode = false;  // a new map starts with no second map mode (MainWindowReferenceMode.cs)
        AttributeSidePanel.Attach(session);
        ShowHiddenMenuCheck.IsChecked = false;  // a new session lists hidden items only when asked again
        FillTagBox();
        FillMapModes();
    }

    private void OnAttributesChanged(object? sender, EventArgs e)
    {
        FillTagBox();  // MainWindowTags.cs: a tag may have been added or removed
        FillMapModes();
    }

    // Functions and holders (format 1.15): the rulers' and holders' modes
    // may appear, vanish or change colours.
    private void OnCharactersChanged(object? sender, EventArgs e)
    {
        FillTagBox();  // character attributes have tags too (format 1.16)
        FillMapModes();
    }

    // A shape edit (a split, a merge, an erased province) changes the counts.
    private void OnMapEdited(object? sender, ProvinceChanges e)
    {
        UpdateLegend();
    }

    // The deepest level a States attribute reaches at any date, from the
    // remembered table when neither the attribute nor the dates changed.
    private int DeepestLevel(string attributeId)
    {
        TimedAttributes timed = session!.Editor.Timed;
        AttributeDefinition? attribute = timed.Starting.Find(attributeId);
        if (attribute == null)
        {
            return 0;
        }

        if (deepestLevels.TryGetValue(attributeId, out (object Attribute, object Timeline, int Level) known)
            && ReferenceEquals(known.Attribute, attribute) && ReferenceEquals(known.Timeline, timed.Timeline))
        {
            return known.Level;
        }

        int level = timed.DeepestStateLevelEver(attributeId);
        deepestLevels[attributeId] = (attribute, timed.Timeline, level);
        return level;
    }

    // Rebuilds the list (names may have changed) and applies the shown mode;
    // a shown attribute or level that was deleted falls back (MapModeList.PositionOf).
    private void FillMapModes()
    {
        Func<string, int>? deepest = session == null ? null : DeepestLevel;
        modes = InUserOrder(MapModeList.Build(session?.Editor.Attributes ?? AttributeBook.Empty, session != null && session.ShowHidden, ChosenTag(), deepest,
            session?.Editor.Characters));  // the user's order, format 1.21 (MainWindowModeOrder.cs)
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
        modeOrderWindow?.Refresh();  // MainWindowModeOrder.cs
        ApplyMapMode();
        FillReferenceModes();  // the "Second map mode" list follows the same changes (MainWindowReferenceMode.cs)
    }

    // A mode picked in the list (not while the list is being filled).
    private void OnMapModePicked()
    {
        if (!fillingModes && MapModeBox.SelectedIndex >= 0)
        {
            ShowMapModeAt(MapModeBox.SelectedIndex);
        }
    }

    // Keys 1 to 9 and 0 show the first ten modes (called by OnKeyDown, MainWindowShortcuts.cs). Not while typing
    // in a box, and not with Ctrl, Cmd or Alt (those are other shortcuts).
    // Shift is allowed with a digit: on a French (AZERTY) keyboard the top
    // row needs Shift to give a digit. The keys also work while a list or
    // a slider has the focus; that is wanted (the same key, everywhere).
    private bool TryMapModeKey(KeyEventArgs e)
    {
        if (IsWritingIn(e.Source) || (e.KeyModifiers & ~KeyModifiers.Shift) != KeyModifiers.None)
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
            MapArea.Painter.Colouring = FunctionMapModes.IsFunctionMode(ShownLevelId)
                ? FunctionColouringOf(shown)  // rulers and holders (format 1.15), MainWindowFunctionModes.cs
                : new AttributeColouring(() => shown.Editor.Attributes, ShownAttributeId, ShownLevelId);

            session.Selection.GroupOf = WholeSelector(shown);  // MainWindowLevelClicks.cs
        }

        if (Conquests != null)
        {
            MapArea.Painter.Colouring = new ConquestColouring(Conquests);  // instead of the map mode's (MainWindowConquests.cs)
        }

        ApplySubstates();  // the names of lower states, and the redraw (MainWindowSubstates.cs)
        UpdateLegend();
        UpdateStatePanel();  // the panel shows the state of the shown level (MainWindowStatePanel.cs)
        RefreshPaintRow();
    }

    // Asks for the legend of the shown mode to be made again (counts change
    // with every edit). One value edit raises two notices (Changed, then
    // AttributesChanged), so the work is posted once and done after both:
    // the legend is made once per edit, not twice (review of step 8).
    private void UpdateLegend()
    {
        if (legendPending)
        {
            return;
        }

        legendPending = true;
        Dispatcher.UIThread.Post(MakeLegend);
    }

    private void MakeLegend()
    {
        legendPending = false;
        Legend.IsVisible = legendWanted && session != null;
        LegendMenuCheck.IsChecked = legendWanted;
        if (!Legend.IsVisible)
        {
            return;
        }

        if (Conquests != null)
        {
            Legend.Show(ConquestPalette.LegendOf(Conquests));  // MainWindowConquests.cs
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

        // Cities behave like provinces for attributes (step 10c): a city
        // with a value counts in its line like a province does.
        foreach (City city in session.Editor.Features.Cities)
        {
            ids.Add(city.Id);
        }

        Legend.Show(FunctionMapModes.IsFunctionMode(ShownLevelId)
            ? FunctionLegendOf(session, ids)  // MainWindowFunctionModes.cs
            : MapLegend.For(session.Editor.Attributes, ShownAttributeId, ShownLevelId, ids));
    }

    // For the Select tool's right click: every province (and city, step 10c) of the clicked province's group on the shown level.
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

            return book.ProvincesInGroup(familyId, group.Id).FindAll(id => shown.Editor.Map.HasProvince(id) || shown.Editor.Features.FindCity(id) != null);
        };
    }

    // The value of the hovered province in the shown map mode, for the status line ("" for none).
    private string DescribeShownValue(string provinceId)
    {
        if (Conquests != null)
        {
            return DescribeConquest(Conquests, provinceId);  // MainWindowConquests.cs
        }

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
        if (FunctionMapModes.IsFunctionMode(ShownLevelId) && attribute.Kind == AttributeKind.States)
        {
            return "   |   " + DescribeHolders(session, attribute, value);  // MainWindowFunctionModes.cs
        }

        return "   |   " + attribute.Name + ": " + AttributeColours.Describe(attribute, value, ShownLevelId);
    }
}
