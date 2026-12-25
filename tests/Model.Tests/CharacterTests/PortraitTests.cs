// PortraitTests.cs
//
// WHAT: portraits of characters in the model (format 1.29): which file
// names are allowed, a picture's name comes from its content, setting and
// removing a portrait are commands that can be undone, and the book lists
// every picture file once (flags, then portraits).

using System;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MapDocument;
using Xunit;

using Map = Worldbuilder.Model.MapDocument.MapDocument;

namespace Worldbuilder.Model.Tests.CharacterTests;

public sealed class PortraitTests
{
    [Theory]
    [InlineData("portrait-3f9a0c1d2e4b.png", true)]
    [InlineData("face.JPEG", true)]
    [InlineData("face.jpg", true)]
    [InlineData("face.svg", false)]
    [InlineData("face.gif", false)]
    [InlineData("../face.png", false)]
    [InlineData("CON.png", false)]
    [InlineData("", false)]
    public void Only_plain_png_and_jpeg_names_are_portraits(string name, bool allowed)
    {
        Assert.Equal(allowed, CharacterPortrait.IsPortraitFileName(name));
        if (!allowed)
        {
            Assert.Throws<ArgumentException>(() => new Character("ch-1", "Robert") { PortraitFileName = name });
        }
    }

    [Fact]
    public void A_portraits_name_comes_from_its_content()
    {
        byte[] picture = { 10, 20, 30 };
        Assert.Matches("^portrait-[0-9a-f]{12}\\.png$", CharacterPortrait.NameFor(picture, ".PNG"));
        Assert.Equal(CharacterPortrait.NameFor(picture, ".png"), CharacterPortrait.NameFor(new byte[] { 10, 20, 30 }, ".png"));
        Assert.NotEqual(CharacterPortrait.NameFor(picture, ".png"), CharacterPortrait.NameFor(new byte[] { 10, 20, 31 }, ".png"));
        Assert.Throws<ArgumentException>(() => CharacterPortrait.NameFor(picture, ".svg"));
    }

    [Fact]
    public void Setting_and_removing_a_portrait_can_be_undone()
    {
        MapEditor editor = new MapEditor(Map.CreateEmpty());
        Character robert = new Character("ch-1", "Robert");
        Assert.True(editor.Execute(new AddCharacterCommand(robert)).WasDone);
        Assert.True(editor.Execute(new ChangeCharacterCommand(robert with { PortraitFileName = "a.png" }, "Set portrait")).WasDone);
        Assert.Equal("a.png", editor.Characters.Find("ch-1")!.PortraitFileName);
        Assert.True(editor.Execute(new ChangeCharacterCommand(robert, "Remove portrait")).WasDone);
        Assert.Null(editor.Characters.Find("ch-1")!.PortraitFileName);
        Assert.Equal("Remove portrait", editor.Undo());
        Assert.Equal("a.png", editor.Characters.Find("ch-1")!.PortraitFileName);
    }

    [Fact]
    public void The_book_lists_each_picture_file_once()
    {
        CharacterBook book = CharacterBook.Empty
            .WithAdded(new Character("ch-1", "Robert") { PortraitFileName = "a.png" })
            .WithAdded(new Character("ch-2", "Twin") { PortraitFileName = "a.png" })
            .WithAdded(new Character("ch-3", "Hugh"))
            .WithAdded(new Character("ch-4", "Adela") { PortraitFileName = "both.png" })
            .WithFlag("st-1", null, "both.png")
            .WithFlag("st-1", 1200, "both.png");
        Assert.Equal(new[] { "a.png", "both.png" }, book.PortraitFileNames());
        Assert.Equal(new[] { "both.png" }, book.FlagFileNames());
        Assert.Equal(new[] { "both.png", "a.png" }, book.PictureFileNames());
    }
}
