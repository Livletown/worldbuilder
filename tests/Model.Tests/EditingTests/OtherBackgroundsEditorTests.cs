// OtherBackgroundsEditorTests.cs
//
// WHAT: the map editor keeps several background images (format 1.8): the
// shown one and the other ones; they go into the saved document, and
// removing the shown image with SetBackground(null) removes them all.
//
// WHY: a map may keep other images only beside a shown one (an older app
// reads only the shown one), so the editor must never break that rule.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Xunit;

namespace Worldbuilder.Model.Tests.EditingTests;

public sealed class OtherBackgroundsEditorTests
{
    private static readonly BackgroundImage Shown = new BackgroundImage("a.png", new BoundingBox(0, 0, 10, 10));
    private static readonly BackgroundImage Kept = new BackgroundImage("b.jpg", new BoundingBox(5, 5, 20, 20));

    [Fact]
    public void Other_images_go_into_the_document_and_come_back()
    {
        MapEditor editor = new MapEditor();
        editor.SetBackgrounds(Shown, new List<BackgroundImage> { Kept });
        MapEditor reopened = new MapEditor(editor.ToDocument());
        Assert.Equal(Shown, reopened.Background);
        Assert.Equal(Kept, Assert.Single(reopened.OtherBackgrounds));
    }

    [Fact]
    public void Changing_the_shown_image_keeps_the_others_and_removing_it_removes_all()
    {
        MapEditor editor = new MapEditor();
        editor.SetBackgrounds(Shown, new List<BackgroundImage> { Kept });
        long changes = editor.ChangeCount;
        editor.SetBackground(new BackgroundImage("c.png", new BoundingBox(0, 0, 5, 5)));
        Assert.Single(editor.OtherBackgrounds);
        editor.SetBackground(null);
        Assert.Empty(editor.OtherBackgrounds);
        Assert.Equal(changes + 2, editor.ChangeCount);
    }

    [Fact]
    public void Other_images_without_a_shown_one_are_refused()
    {
        MapEditor editor = new MapEditor();
        Assert.Throws<ArgumentException>(() => editor.SetBackgrounds(null, new List<BackgroundImage> { Kept }));
        Assert.Throws<ArgumentException>(() => MapDocument.MapDocument.CreateEmpty().WithBackground(null, new List<BackgroundImage> { Kept }));
    }
}
