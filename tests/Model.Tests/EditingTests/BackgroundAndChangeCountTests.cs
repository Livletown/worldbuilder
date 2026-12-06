// BackgroundAndChangeCountTests.cs
//
// WHAT: step 6 additions to the map editor: the change counter (used for
// "unsaved changes" and autosave) and the background image's name and
// place, and the rule that a background image name is a plain file name.

using System;

using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Tests.BorderGraphTests;
using Xunit;

using Map = Worldbuilder.Model.MapDocument.MapDocument;

namespace Worldbuilder.Model.Tests.EditingTests;

public sealed class BackgroundAndChangeCountTests
{
    private static readonly Position[] Square = Shapes.Line(0, 0, 100, 0, 100, 100, 0, 100, 0, 0);
    private static readonly BoundingBox Area = new BoundingBox(0, 0, 200, 100);

    [Fact]
    public void Every_change_counts_and_a_refused_command_does_not()
    {
        MapEditor editor = new MapEditor();
        Assert.Equal(0, editor.ChangeCount);
        editor.Execute(new DrawLineCommand(Square, 1));
        Assert.Equal(1, editor.ChangeCount);
        editor.Undo();
        Assert.Equal(2, editor.ChangeCount);
        editor.Redo();
        Assert.Equal(3, editor.ChangeCount);

        // A refused command (a line drawn exactly over an existing border
        // changes nothing) does not count.
        CommandResult refused = editor.Execute(new DrawLineCommand(Shapes.Line(0, 0, 100, 0), 1));
        Assert.False(refused.WasDone);
        Assert.Equal(3, editor.ChangeCount);
    }

    [Fact]
    public void The_background_is_counted_kept_in_the_document_and_raises_a_notice()
    {
        MapEditor editor = new MapEditor();
        int notices = 0;
        editor.BackgroundChanged += (sender, e) => notices++;
        BackgroundImage image = new BackgroundImage("europe.png", Area);

        editor.SetBackground(image);
        editor.SetBackground(new BackgroundImage("europe.png", Area)); // the same again: no change
        Assert.Equal(1, editor.ChangeCount);
        Assert.Equal(1, notices);
        Assert.Equal(image, editor.ToDocument().Background);
        Assert.True(editor.History.CanUndo); // an undo step since the version after 0.18.0

        MapEditor reopened = new MapEditor(editor.ToDocument());
        Assert.Equal(image, reopened.Background);
        Assert.Equal(0, reopened.ChangeCount);

        editor.SetBackground(null);
        Assert.Null(editor.ToDocument().Background);
        Assert.Equal(2, notices);
    }

    [Fact]
    public void Undo_takes_an_added_image_away_and_brings_a_removed_one_back()
    {
        MapEditor editor = new MapEditor();
        BackgroundImage image = new BackgroundImage("europe.png", Area);
        BackgroundImage kept = new BackgroundImage("relief.png", Area);
        int notices = 0;
        editor.BackgroundChanged += (sender, e) => notices++;

        editor.SetBackground(image, "Choose image");
        Assert.Equal("Choose image", editor.Undo());
        Assert.Null(editor.Background);
        Assert.Equal("Choose image", editor.Redo());
        Assert.Equal(image, editor.Background);

        editor.SetBackgrounds(kept, new[] { image }, "Add image");
        editor.SetBackground(null, "Remove image");
        Assert.Null(editor.Background);
        Assert.Empty(editor.OtherBackgrounds);
        editor.Undo();
        Assert.Equal(kept, editor.Background);
        Assert.Equal(new[] { image }, editor.OtherBackgrounds);
        Assert.Equal(6, notices);  // four steps, two undos, one redo
    }

    [Fact]
    public void WithBackground_gives_a_copy_and_leaves_the_original_unchanged()
    {
        Map original = Map.CreateEmpty();
        Map copy = original.WithBackground(new BackgroundImage("a.png", Area));
        Assert.Null(original.Background);
        Assert.Equal("a.png", copy.Background!.FileName);
    }

    [Theory]
    [InlineData("map.background.png", true)]
    [InlineData("Île de Brume.jpg", true)]
    [InlineData("", false)]
    [InlineData(" ", false)]
    [InlineData("..", false)]
    [InlineData("../secret.png", false)]
    [InlineData("folder/a.png", false)]
    [InlineData("folder\\a.png", false)]
    [InlineData("C:a.png", false)]
    [InlineData("a?.png", false)]
    [InlineData("a\u0001.png", false)]
    [InlineData("notes.txt", false)]
    [InlineData("noending", false)]
    [InlineData("CON.png", false)]
    [InlineData("com1.JPG", false)]
    [InlineData("Map.WEBP", true)]
    public void Only_plain_file_names_are_accepted(string name, bool expected)
    {
        Assert.Equal(expected, BackgroundImage.IsPlainFileName(name));
    }

    [Fact]
    public void An_empty_or_endless_area_is_refused()
    {
        Assert.Throws<ArgumentException>(() => new BackgroundImage("a.png", new BoundingBox(0, 0, 0, 10)));
        Assert.Throws<ArgumentException>(() => new BackgroundImage("a.png", new BoundingBox(0, 0, double.PositiveInfinity, 10)));
        Assert.Throws<ArgumentException>(() => new BackgroundImage("../a.png", Area));
    }
}
