// PortraitWindowTests.cs
//
// WHAT: portraits of characters in the real windows (format 1.29): the
// Characters window sets, changes and removes a portrait (each one undo
// step) and refuses a file that is not a picture; typed fields are kept;
// the family tree's box and the state panel's ruler badge show it; a large
// picture is made smaller in memory only; a saved map gives its portraits
// back when opened.

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Rendering;
using Worldbuilder.Presentation.Tests.LookTests;
using Worldbuilder.Presentation.Tests.RenderingTests;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class PortraitWindowTests
{
    [AvaloniaFact]
    public void The_characters_window_sets_changes_and_removes_a_portrait()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            EditingSession session = window.Session!;
            MapEditor editor = session.Editor;
            editor.Execute(new AddCharacterCommand(new Character("ch-1", "Robert") { Birth = new CharacterDate(1032, "") }));
            CharactersWindow characters = Open(window, "ch-1");
            Assert.Empty(PicturesIn(characters));
            Assert.DoesNotContain("Remove portrait", ButtonTexts(characters));

            // Typed but not saved: kept by its own step, before the portrait's.
            CharactersWindowTests.FindBox(characters, "Name").Text = "Robert the Wise";
            byte[] face = Face(300, 400, Colors.SteelBlue);
            characters.SetPortrait("ch-1", "robert.PNG", face);
            Dispatcher.UIThread.RunJobs();
            Character robert = editor.Characters.Find("ch-1")!;
            Assert.Equal(CharacterPortrait.NameFor(face, ".png"), robert.PortraitFileName);
            Assert.Equal("Robert the Wise", robert.Name);
            Assert.Single(PicturesIn(characters));
            MapImages.Save(characters.CaptureRenderedFrame()!, "portrait-characters-window.png");

            // Refused: not a picture, and a kind of picture that is not asked for.
            characters.SetPortrait("ch-1", "notes.png", new byte[] { 1, 2, 3 });
            Assert.Contains(CharactersWindowTests.Texts(characters), text => text.Contains("could not be read as a portrait"));
            characters.SetPortrait("ch-1", "flag.svg", FlagsWindowTests.CrossFlag);
            Assert.Equal(robert.PortraitFileName, editor.Characters.Find("ch-1")!.PortraitFileName);

            // Starts like a PNG but is damaged: refused too.
            characters.SetPortrait("ch-1", "cut.png", face.AsSpan(0, 40).ToArray());
            Assert.Equal(robert.PortraitFileName, editor.Characters.Find("ch-1")!.PortraitFileName);

            // Removed, then back by undo, picture included.
            CharactersWindowTests.Press(characters, "Remove portrait");
            Assert.Null(editor.Characters.Find("ch-1")!.PortraitFileName);
            Assert.Empty(PicturesIn(characters));
            Assert.Equal("Remove portrait", editor.Undo());
            Dispatcher.UIThread.RunJobs();
            Assert.Single(PicturesIn(characters));
            Assert.Equal("Set portrait", editor.Undo());
            characters.Close();
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void The_family_tree_and_the_ruler_badge_show_the_portrait()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            EditingSession session = window.Session!;
            MapEditor editor = session.Editor;
            string face = session.ImportPortrait(Face(300, 400, Colors.SteelBlue), ".png")!;
            editor.Execute(new AddCharacterCommand(new Character("ch-1", "Robert the Magnificent") { PortraitFileName = face }));
            editor.Execute(new AddCharacterCommand(new Character("ch-2", "Hugh") { FatherId = "ch-1" }));

            FamilyTreeDrawing drawing = new FamilyTreeDrawing(editor.Characters, new FamilyTreeGrowth("ch-1").Build(editor.Characters, 2, 2), null, new FamilyTreeActions(id => { }, id => { }, id => { }, id => { }), session.PortraitOf);
            Assert.Single(PortraitBrushesIn(drawing.Canvas));  // Robert's box only
            Window tree = new Window { Content = drawing.Canvas, Width = 260, Height = 260, Background = Brushes.White };
            tree.Show();
            Dispatcher.UIThread.RunJobs();
            MapImages.Save(tree.CaptureRenderedFrame()!, "portrait-family-tree.png");
            tree.Close();

            editor.Execute(new CreateAttributeCommand(AttributeDefinition.MakeStates("at-s", "Realms", new LinkKind[0],
                new[] { new PoliticalState("st-a", "Runios", new MapColour(120, 170, 120), null, null) })));
            editor.Execute(new AddFunctionCommand(new StateFunction("fn-king", "st-a", "King") { IsHeadOfState = true }));
            editor.Execute(new AddHoldingCommand(new Holding("hd-1", "ch-1", "fn-king")));
            List<string> provinces = new List<string>();
            foreach (Worldbuilder.Model.Geometry.Province province in editor.Map.Provinces)
            {
                provinces.Add(province.Id);
            }

            editor.Execute(new SetAttributeValueCommand("at-s", provinces.ToArray(), AttributeValue.FromState("st-a")));
            session.Selection.SelectAll();
            Dispatcher.UIThread.RunJobs();
            window.MakeStatePanel();
            StatePanel panel = window.FindControl<StatePanel>("MapStatePanel")!;
            Assert.Equal("st-a", panel.ShownStateId);
            Assert.Single(PortraitBrushesIn(panel));
            Assert.DoesNotContain("RM", CharactersWindowTests.Texts(panel));  // no initials
            MapImages.Save(window.CaptureRenderedFrame()!, "portrait-state-panel.png");
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void A_large_picture_is_made_smaller_in_memory_only()
    {
        PortraitPictures portraits = new PortraitPictures();
        byte[] large = Face(600, 1200, Colors.Olive);
        Assert.True(portraits.TryAdd("large.png", large));
        Assert.Equal(new PixelSize(256, 512), portraits.Find("large.png")!.PixelSize);
        Assert.Same(large, portraits.Bytes["large.png"]);
        Assert.Same(portraits.Find("large.png"), portraits.Find("large.png"));
        Assert.Null(portraits.Find("unknown.png"));
        Assert.Null(portraits.Find(null));

        // A text file that a map names as a portrait is not kept, so never copied elsewhere.
        Assert.False(portraits.TryAdd("secret.png", new byte[] { 65, 66, 67 }));
        Assert.False(portraits.Bytes.ContainsKey("secret.png"));
    }

    [Fact]
    public void The_size_is_read_from_the_start_of_the_file()
    {
        // A JPEG's first blocks: a comment of 2 bytes, then the size, 300 x 200.
        byte[] jpeg = { 0xFF, 0xD8, 0xFF, 0xFE, 0, 4, 1, 2, 0xFF, 0xC0, 0, 17, 8, 0, 200, 1, 44, 3 };
        Assert.Equal(new PixelSize(300, 200), PictureSize.Read(jpeg));
        Assert.Null(PictureSize.Read(jpeg.AsSpan(0, 10).ToArray()));
        Assert.Null(PictureSize.Read(new byte[] { 0xFF, 0xD8, 0xFF, 0xFE, 0, 0, 0, 0, 0, 0, 0, 0 }));
        Assert.Null(PictureSize.Read(new byte[0]));

        // A PNG that says 20000 x 20000: refused before it is read.
        byte[] huge = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 13, 73, 72, 68, 82, 0, 0, 0x4E, 0x20, 0, 0, 0x4E, 0x20 };
        Assert.Equal(new PixelSize(20000, 20000), PictureSize.Read(huge));
        Assert.False(new PortraitPictures().TryAdd("huge.png", huge));
    }

    [AvaloniaFact]
    public void A_saved_map_gives_its_portraits_back_and_says_when_one_is_missing()
    {
        PretendFiles files = new PretendFiles();
        MainWindow window = new MainWindow(files, null);
        window.AskToSaveChanges = name => Task.FromResult(UnsavedChoice.DontSave);
        window.Show();
        try
        {
            GroupPanelTests.WaitForDemoMap(window);
            window.StartEmptyMap();
            string face = window.Session!.ImportPortrait(Face(60, 80, Colors.SteelBlue), ".png")!;
            window.Session.Editor.Execute(new AddCharacterCommand(new Character("ch-1", "Robert") { PortraitFileName = face }));
            Run(window.SaveToFileAsync("/maps/a.map.json"));
            Assert.Single(files.Saved["/maps/a.map.json"].PictureBytes);

            window.StartEmptyMap();
            Assert.Empty(window.Session!.Portraits.Bytes);
            Run(window.OpenFileAsync("/maps/a.map.json"));
            Assert.NotNull(window.Session!.PortraitOf("ch-1"));
            Assert.Equal(0, window.Session.CountMissingPictures());

            files.Saved["/maps/b.map.json"] = new MapWithImage(files.Saved["/maps/a.map.json"].Map, null);
            Run(window.OpenFileAsync("/maps/b.map.json"));
            Assert.Null(window.Session!.PortraitOf("ch-1"));
            Assert.Contains("1 picture was not found", window.FindControl<TextBlock>("MessageText")!.Text);
        }
        finally
        {
            window.Close();
        }
    }

    private static void Run(Task task)
    {
        System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
        while (!task.IsCompleted && watch.Elapsed.TotalSeconds < 60)
        {
            Dispatcher.UIThread.RunJobs();
        }

        task.GetAwaiter().GetResult();
    }

    private static CharactersWindow Open(MainWindow window, string characterId)
    {
        _ = CharactersWindow.ShowAsync(window, window.Session!, characterId, message => { });
        Dispatcher.UIThread.RunJobs();
        return Assert.IsType<CharactersWindow>(Assert.Single(window.OwnedWindows));
    }

    // A simple face as a PNG file: a head with a crown on a coloured background.
    private static byte[] Face(int width, int height, Color background)
    {
        Canvas canvas = new Canvas { Width = width, Height = height, Background = new SolidColorBrush(background) };
        Ellipse head = new Ellipse { Width = width * 0.5, Height = height * 0.5, Fill = Brushes.BurlyWood };
        Canvas.SetLeft(head, width * 0.25);
        Canvas.SetTop(head, height * 0.2);
        Rectangle crown = new Rectangle { Width = width * 0.5, Height = height * 0.1, Fill = Brushes.Gold };
        Canvas.SetLeft(crown, width * 0.25);
        Canvas.SetTop(crown, height * 0.15);
        canvas.Children.Add(head);
        canvas.Children.Add(crown);
        canvas.Measure(new Size(width, height));
        canvas.Arrange(new Rect(0, 0, width, height));
        using RenderTargetBitmap picture = new RenderTargetBitmap(new PixelSize(width, height));
        picture.Render(canvas);
        using MemoryStream file = new MemoryStream();
        picture.Save(file, new PngBitmapEncoderOptions());
        return file.ToArray();
    }

    private static List<Image> PicturesIn(Control root)
    {
        List<Image> found = new List<Image>();
        foreach (ILogical item in root.GetLogicalDescendants())
        {
            if (item is Image image && image.Source is Bitmap)
            {
                found.Add(image);
            }
        }

        return found;
    }

    private static List<ImageBrush> PortraitBrushesIn(Control root)
    {
        List<ImageBrush> found = new List<ImageBrush>();
        foreach (ILogical item in root.GetLogicalDescendants())
        {
            IBrush? brush = item is Border border ? border.Background : item is Shape shape ? shape.Fill : null;
            if (brush is ImageBrush picture)
            {
                found.Add(picture);
            }
        }

        return found;
    }

    private static List<string> ButtonTexts(Control root)
    {
        List<string> texts = new List<string>();
        foreach (ILogical item in root.GetLogicalDescendants())
        {
            if (item is Button button && ButtonWords.Of(button) is string text)
            {
                texts.Add(text);
            }
        }

        return texts;
    }
}
