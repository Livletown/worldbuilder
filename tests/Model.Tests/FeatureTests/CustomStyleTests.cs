// CustomStyleTests.cs
//
// WHAT: tests of custom border styles (step 6c): saving a new style makes
// version 1 under a new "custom-..." name; editing adds version 2 and keeps
// version 1; deleting removes every version and its name is never given
// again; each is one undo step; bad values are refused; a custom style
// draws lines like a built-in one.
//
// WHY: the map changes only through named, undoable commands (CLAUDE.md,
// rule 6), and a style version never changes (design document section 4).

using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.TerrainStyles;
using Xunit;

namespace Worldbuilder.Model.Tests.FeatureTests;

public sealed class CustomStyleTests
{
    [Fact]
    public void Saving_editing_and_deleting_a_style_are_undoable_and_keep_old_versions()
    {
        MapEditor editor = new MapEditor();
        Assert.True(editor.Execute(new SaveCustomStyleCommand(null, "Desert", WalkStyles.NoisyFractured)).WasDone);
        Assert.Equal("New border style", editor.History.NextUndoName);
        WalkStyle first = editor.Features.NewestCustomStyles()[0];
        Assert.True(MapFeatures.IsCustomStyleName(first.Name));
        Assert.Equal(1, first.Version);
        Assert.Equal("Desert", first.DisplayName);

        Assert.True(editor.Execute(new SaveCustomStyleCommand(first.Name, "Desert sand", WalkStyles.Smooth)).WasDone);
        Assert.Single(editor.Features.NewestCustomStyles());
        Assert.Equal(2, editor.Features.NewestCustomStyles()[0].Version);
        Assert.NotNull(editor.Features.FindCustomStyle(first.Name, 1));
        Assert.Equal(2, editor.Features.CustomStyles.Count);

        Assert.True(editor.Execute(new SaveCustomStyleCommand(null, "Marsh", WalkStyles.River)).WasDone);
        string second = editor.Features.NewestCustomStyles()[1].Name;
        Assert.NotEqual(first.Name, second);

        Assert.True(editor.Execute(new DeleteCustomStyleCommand(first.Name)).WasDone);
        Assert.Single(editor.Features.CustomStyles);

        // A deleted style's name is never given to a new style: recipes naming it keep their meaning.
        Assert.True(editor.Execute(new SaveCustomStyleCommand(null, "Forest", WalkStyles.Smooth)).WasDone);
        Assert.DoesNotContain(editor.Features.CustomStyles, style => style.Name == first.Name && style.DisplayName == "Forest");
        editor.Undo();

        editor.Undo();
        Assert.Equal(3, editor.Features.CustomStyles.Count);
        editor.Undo();
        editor.Undo();
        Assert.Equal(1, editor.Features.NewestCustomStyles()[0].Version);
        editor.Undo();
        Assert.Empty(editor.Features.CustomStyles);
        editor.Redo();
        Assert.Equal("Desert", editor.Features.NewestCustomStyles()[0].DisplayName);
    }

    [Fact]
    public void Bad_styles_are_refused_and_change_nothing()
    {
        MapEditor editor = new MapEditor();
        Assert.False(editor.Execute(new SaveCustomStyleCommand(null, "  ", WalkStyles.Smooth)).WasDone);
        WalkSettings bad = new WalkSettings { Big = WalkStyles.Smooth.Big with { PieceLength = 0 } };
        Assert.False(editor.Execute(new SaveCustomStyleCommand(null, "Bad", bad)).WasDone);
        Assert.False(editor.Execute(new SaveCustomStyleCommand("custom-missing", "Missing", WalkStyles.Smooth)).WasDone);
        Assert.False(editor.Execute(new DeleteCustomStyleCommand("custom-missing")).WasDone);
        Assert.False(MapFeatures.IsCustomStyleName("custom-"));
        Assert.False(MapFeatures.IsCustomStyleName("custom-A1"));
        Assert.False(MapFeatures.IsCustomStyleName("custom- 1"));
        Assert.Empty(editor.Features.CustomStyles);
        Assert.Throws<System.ArgumentException>(() => MapFeatures.Empty.WithCustomStyle(new WalkStyle("mine", 1, "Mine", WalkStyles.Smooth)));
    }

    [Fact]
    public void A_custom_style_draws_a_styled_line_with_its_recipe()
    {
        MapEditor editor = new MapEditor();
        editor.Execute(new SaveCustomStyleCommand(null, "Desert", WalkStyles.NoisyFractured));
        WalkStyle style = editor.Features.NewestCustomStyles()[0];
        List<Position> ring = new List<Position>
        {
            new Position(0, 0), new Position(600, 0), new Position(600, 600), new Position(0, 600), new Position(0, 0),
        };
        DrawLineCommand draw = new DrawLineCommand(ring, 2, new BorderStyleChoice(style, 0.5, 3));
        Assert.True(editor.Execute(draw).WasDone);
        Assert.Contains(editor.ToDocument().Recipes, recipe => recipe.StyleName == style.Name && recipe.StyleVersion == 1);
    }
}
