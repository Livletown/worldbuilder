// LookFileTests.cs
//
// WHAT: tests of the "look" field of a map file (format 1.10): how names
// and borders look is read and saved back the same, a map with the
// default look is saved without the field, missing fields take the default,
// numbers out of range are brought within it, unknown fields and a newer
// app's unknown words are kept, and wrong kinds of values are refused.
// Format 1.22: the state panel's "statePanel" and "statePanelAttributes".
// Format 1.28: the names of substates.

using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Labels;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Storage.FormatAndVersions;
using Xunit;
using Map = Worldbuilder.Model.MapDocument.MapDocument;

namespace Worldbuilder.Storage.Tests;

public sealed class LookFileTests
{
    private static string Triangle(string look)
    {
        return MinimalFiles.Triangle.Replace("\"formatVersion\": \"1.0\",", "\"formatVersion\": \"1.10\",\n\"look\": " + look + ",");
    }

    [Fact]
    public void A_look_is_read_and_saved_back_the_same()
    {
        Map map = MapJsonReader.Read(Triangle("""
            { "showNames": true, "font": "Garamond", "bold": false, "italic": true, "capitals": false, "letterSpacing": 0.3,
              "shape": "straight", "sizeFactor": 1.2, "smallestPixels": 12, "textColour": "#112233", "textOpacity": 0.5,
              "outlineColour": "#ffeedd", "outlineWidth": 0.1, "hiddenModes": ["provinces", "at-x/lv-1"],
              "borders": "faintProvinces", "valueBorderColour": "#445566", "valueBorderPixels": 3,
              "largerGroupBorders": true }
            """));

        MapLook look = map.Look;
        Assert.True(look.ShowNames);
        Assert.Equal("Garamond", look.FontFamily);
        Assert.False(look.Bold);
        Assert.True(look.Italic);
        Assert.False(look.Capitals);
        Assert.Equal(0.3, look.LetterSpacing);
        Assert.Equal(LabelShape.Straight, look.Shape);
        Assert.Equal(1.2, look.SizeFactor);
        Assert.Equal(12, look.SmallestPixels);
        Assert.Equal(new MapColour(0x11, 0x22, 0x33), look.TextColour);
        Assert.Equal(0.5, look.TextOpacity);
        Assert.Equal(new MapColour(0xFF, 0xEE, 0xDD), look.OutlineColour);
        Assert.Equal(0.1, look.OutlineWidth);
        Assert.Equal(new[] { "provinces", "at-x/lv-1" }, look.HiddenModes);
        Assert.Equal(BorderDisplay.FaintProvinces, look.Borders);
        Assert.Equal(new MapColour(0x44, 0x55, 0x66), look.ValueBorderColour);
        Assert.Equal(3, look.ValueBorderPixels);
        Assert.True(look.LargerGroupBorders);

        Map again = MapJsonReader.Read(MapJsonWriter.Write(map));
        Assert.True(again.Look.SameAs(look));
    }

    [Fact]
    public void An_order_of_map_modes_alone_is_saved_and_read_back()
    {
        // Format 1.21: a look that differs from the default only by its order is still written.
        Map map = MapJsonReader.Read(Triangle("""{ "modeOrder": ["at-x/lv-1", "provinces", "at-gone"] }"""));
        Assert.Equal(new[] { "at-x/lv-1", "provinces", "at-gone" }, map.Look.ModeOrder);
        string saved = MapJsonWriter.Write(map);
        Assert.Contains("\"modeOrder\"", saved);
        Assert.Equal(new[] { "at-x/lv-1", "provinces", "at-gone" }, MapJsonReader.Read(saved).Look.ModeOrder);

        // An empty order is the default: no "look" field at all.
        Map plain = MapJsonReader.Read(Triangle("""{ "modeOrder": [] }"""));
        Assert.DoesNotContain("\"look\"", MapJsonWriter.Write(plain));
    }

    [Fact]
    public void The_substates_settings_are_read_and_saved_back()
    {
        Map map = MapJsonReader.Read(Triangle("""{ "substates": true, "substateDepth": "lowest", "substateAttributes": ["at-system"] }"""));
        Assert.True(map.Look.Substates.SameAs(new SubstateLook { Shown = true, Depth = SubstateDepth.Lowest, Attributes = new[] { "at-system" } }));
        Assert.Empty(map.Look.Extras.All);
        Assert.True(MapJsonReader.Read(MapJsonWriter.Write(map)).Look.SameAs(map.Look));

        // A look that differs from the default only by its substates is still written; the default is not.
        Assert.Contains("\"substateAttributes\"", MapJsonWriter.Write(MapJsonReader.Read(Triangle("""{ "substateAttributes": ["at-system"] }"""))));
        Assert.DoesNotContain("\"look\"", MapJsonWriter.Write(MapJsonReader.Read(Triangle("""{ "substates": false, "substateDepth": "next" }"""))));

        // A newer app's word is kept, until another choice is made here.
        Map newer = MapJsonReader.Read(Triangle("""{ "substates": true, "substateDepth": "everyLevel" }"""));
        Assert.Contains("\"substateDepth\": \"everyLevel\"", MapJsonWriter.Write(newer));
        MapEditor editor = new MapEditor(newer);
        editor.SetLook(newer.Look with { Substates = newer.Look.Substates with { Depth = SubstateDepth.Lowest } });
        string changed = MapJsonWriter.Write(editor.ToDocument());
        Assert.Contains("\"substateDepth\": \"lowest\"", changed);
        Assert.DoesNotContain("everyLevel", changed);
    }

    [Fact]
    public void The_choice_of_short_or_long_state_names_is_read_and_saved_back()
    {
        Map map = MapJsonReader.Read(Triangle("""{ "stateNames": "long", "overlordNames": "long" }"""));
        Assert.Equal(new StateNameStyle { Own = StateNameForm.Long, Overlord = StateNameForm.Long }, map.Look.StateNames);
        Assert.Empty(map.Look.Extras.All);
        Assert.True(MapJsonReader.Read(MapJsonWriter.Write(map)).Look.SameAs(map.Look));
        Assert.DoesNotContain("\"look\"", MapJsonWriter.Write(MapJsonReader.Read(Triangle("""{ "stateNames": "short" }"""))));

        // A newer app's word is kept, until another choice is made here.
        Map newer = MapJsonReader.Read(Triangle("""{ "stateNames": "native", "overlordNames": "none" }"""));
        Assert.Contains("\"stateNames\": \"native\"", MapJsonWriter.Write(newer));
        MapEditor editor = new MapEditor(newer);
        editor.SetLook(newer.Look with { StateNames = new StateNameStyle { Own = StateNameForm.Long } });
        string changed = MapJsonWriter.Write(editor.ToDocument());
        Assert.Contains("\"stateNames\": \"long\"", changed);
        Assert.DoesNotContain("native", changed);
        Assert.Contains("\"overlordNames\": \"none\"", changed);
    }

    [Fact]
    public void The_state_panel_settings_are_read_and_saved_back()
    {
        Map map = MapJsonReader.Read(Triangle("""{ "statePanel": false, "statePanelAttributes": ["at-faith", "at-system"] }"""));
        Assert.False(map.Look.ShowStatePanel);
        Assert.Equal(new[] { "at-faith", "at-system" }, map.Look.StatePanelAttributes);
        Assert.Empty(map.Look.Extras.All);  // both fields are known

        string saved = MapJsonWriter.Write(map);
        Assert.Contains("\"statePanel\": false", saved);
        Assert.True(MapJsonReader.Read(saved).Look.SameAs(map.Look));

        // Only the panel's list changed: the look is still written, and the panel stays shown.
        Map listed = MapJsonReader.Read(Triangle("""{ "statePanelAttributes": ["at-levy"] }"""));
        Assert.True(listed.Look.ShowStatePanel);
        Assert.Contains("at-levy", MapJsonWriter.Write(listed));

        // A list holding something other than text is a problem, as for hiddenModes.
        MapFileException error = Assert.Throws<MapFileException>(() =>
            MapJsonReader.Read(Triangle("""{ "statePanel": "no", "statePanelAttributes": [3] }""")));
        string all = string.Join("\n", error.Problems);
        Assert.Contains("look.statePanel", all);
        Assert.Contains("look.statePanelAttributes[0]", all);
    }

    [Fact]
    public void A_map_with_the_default_look_is_saved_without_the_field()
    {
        string saved = MapJsonWriter.Write(MapJsonReader.Read(MinimalFiles.Triangle));

        Assert.DoesNotContain("\"look\"", saved);
        Assert.True(MapJsonReader.Read(saved).Look.SameAs(MapLook.Default));
    }

    [Fact]
    public void Missing_fields_take_the_default_and_numbers_are_brought_within_range()
    {
        Map map = MapJsonReader.Read(Triangle("""{ "showNames": true, "sizeFactor": 50, "smallestPixels": -3 }"""));

        Assert.True(map.Look.ShowNames);
        Assert.Equal("Georgia", map.Look.FontFamily);
        Assert.Equal(2, map.Look.SizeFactor);
        Assert.Equal(4, map.Look.SmallestPixels);
        Assert.Equal(BorderDisplay.AllProvinces, map.Look.Borders);
    }

    [Fact]
    public void Unknown_fields_and_a_newer_apps_words_are_kept_unchanged()
    {
        Map map = MapJsonReader.Read(Triangle("""{ "showNames": true, "shape": "spiral", "glow": { "radius": 4 } }"""));

        Assert.Equal(LabelShape.Curved, map.Look.Shape);
        string saved = MapJsonWriter.Write(map);
        Assert.Contains("\"shape\": \"spiral\"", saved);
        Assert.Contains("\"glow\"", saved);
        Assert.Contains("\"radius\"", saved);
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(saved, "\"shape\""));

        // Picking another shape here replaces the kept word.
        MapEditor editor = new MapEditor(map);
        editor.SetLook(editor.Look with { Shape = LabelShape.Level });
        string changed = MapJsonWriter.Write(editor.ToDocument());
        Assert.Contains("\"shape\": \"level\"", changed);
        Assert.DoesNotContain("spiral", changed);
    }

    [Fact]
    public void Wrong_kinds_of_values_are_refused_with_a_clear_message()
    {
        MapFileException error = Assert.Throws<MapFileException>(() =>
            MapJsonReader.Read(Triangle("""{ "showNames": "yes", "textColour": "red", "hiddenModes": [3] }""")));

        string all = string.Join("\n", error.Problems);
        Assert.Contains("look.showNames", all);
        Assert.Contains("look.textColour", all);
        Assert.Contains("look.hiddenModes[0]", all);
    }

    [Fact]
    public void Changing_the_look_counts_as_an_unsaved_change_but_not_as_an_undo_step()
    {
        MapEditor editor = new MapEditor(MapJsonReader.Read(MinimalFiles.Triangle));
        long before = editor.ChangeCount;
        int looks = 0;
        editor.LookChanged += (sender, e) => looks++;

        editor.SetLook(editor.Look with { ShowNames = true });
        editor.SetLook(editor.Look with { ShowNames = true });

        Assert.Equal(before + 1, editor.ChangeCount);
        Assert.Equal(1, looks);
        Assert.Equal(0, editor.History.UndoCount);
        Assert.True(editor.ToDocument().Look.ShowNames);
    }
}
