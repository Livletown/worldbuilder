// WikiPictures.cs (for docs/wiki)
//
// WHAT: takes the pictures of the wiki: opens the real windows on the example
// world (ExampleWorld, subset 1.16) and saves them in artifacts/wiki-pictures.
// WHY: the pictures always show the app as it is. After a change of the
// interface, run these tests and copy the new pictures over those of
// docs/wiki/pictures (docs/wiki-guide.md says how).
// They are tests like the others: each window must open and draw.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.Examples;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.TerrainStyles;
using Worldbuilder.Presentation.EditingTools;
using Worldbuilder.Presentation.Export;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Look;
using Worldbuilder.Presentation.Music;
using Worldbuilder.Presentation.Rendering;
using Worldbuilder.Presentation.Tests.InterfaceTests;
using Worldbuilder.Presentation.Tests.RenderingTests;
using Xunit;

namespace Worldbuilder.Presentation.Tests.WikiTests;

/// <summary>Takes the pictures of the wiki (see the file header).</summary>
public sealed class WikiPictures
{
    /// <summary>The main window, its tools and what lies on and under the map.</summary>
    [AvaloniaFact]
    public void Pictures_of_the_main_window()
    {
        MainWindow window = OpenWorld();
        EditingSession session = window.Session!;
        MapView view = window.FindControl<MapView>("MapArea")!;
        window.ShowMapMode("at-states");
        window.PickTool(ToolChoice.Select);
        ClickMap(view, session, new Position(560, 480));
        Save(window, "window");

        window.ShowReferenceMode(true, "at-terrain");
        window.ShowMapMode("at-culture");
        Tab(window, "DisplayTab");
        window.RunCommand("StateCard");  // off: it would hide what the next pictures are about
        Save(window, "display");
        window.ShowReferenceMode(false, null);
        Tab(window, "SelectionTab");

        window.PickTool(ToolChoice.Paint);
        Save(window, "paint");

        window.ShowMapMode("at-terrain");
        window.PickTool(ToolChoice.Transform);
        Save(window, "transform");
        window.PickTool(ToolChoice.Shape);
        Save(window, "reshape");

        window.PickTool(ToolChoice.Split);
        session.Splitter.Pressed(view.Viewport.ToScreen(new Position(560, 480)), false);
        Save(window, "split");

        window.PickTool(ToolChoice.Island);
        session.Islands.Pressed(view.Viewport.ToScreen(new Position(1240, 640)), false);
        session.Islands.Moved(view.Viewport.ToScreen(new Position(1340, 690)), true);
        session.Islands.Released(view.Viewport.ToScreen(new Position(1340, 690)));
        Save(window, "island");

        window.PickTool(ToolChoice.City);
        ClickCity(session, view, new Position(520, 450));
        Save(window, "city");
        window.Close();
    }

    private static void ClickCity(EditingSession session, MapView view, Position where)
    {
        session.Cities.Pressed(view.Viewport.ToScreen(where), false);
        session.Cities.Released(view.Viewport.ToScreen(where));
        Dispatcher.UIThread.RunJobs();
    }

    /// <summary>The texts and the timeline under the map, and the map of relations.</summary>
    [AvaloniaFact]
    public void Pictures_of_the_panels_under_the_map()
    {
        MainWindow window = OpenWorld();
        window.ShowMapMode("at-states");
        window.ShowHistoryPanel(true);
        Save(window, "history-text");
        window.ShowHistoryPanel(false);
        window.ShowTimelinePanel(true);
        Save(window, "timeline");
        window.ShowTimelinePanel(false);
        window.RunCommand("StateCard");
        window.ShowRelationsOf("at-states", "st-valmere");
        Save(window, "relations-map");
        window.Close();
    }

    /// <summary>The Cartography tool, after "Decorate all".</summary>
    [AvaloniaFact]
    public void Picture_of_the_cartography_layer()
    {
        MainWindow window = OpenWorld();
        window.ShowMapMode("at-terrain");
        window.PickTool(ToolChoice.Cartography);
        window.Session!.Cartographer.DecorateLand();
        window.Session!.Cartographer.DecorateSea();
        Save(window, "cartography");
        window.Close();
    }

    /// <summary>One island drawn with each line style.</summary>
    [AvaloniaFact]
    public void Picture_of_the_line_styles()
    {
        MainWindow window = OpenEmpty();
        int number = 0;
        foreach (TerrainStyle style in window.ListedStyles)
        {
            double y = 120 + (number * 130);
            Position[] line = { new Position(150, y), new Position(500, y + 30), new Position(900, y - 10), new Position(1450, y + 20) };
            CommandResult done = window.Session!.Editor.Execute(new DrawLineCommand(line, 6, new BorderStyleChoice(style, 0.5, 7)));
            Assert.True(done.WasDone, done.RefusalReason);
            number++;
        }

        window.PickTool(ToolChoice.Draw);
        window.FindControl<MapView>("MapArea")!.FitWholeMap();
        Save(window, "line-styles");
        window.Close();
    }

    /// <summary>The windows of states, offices and the parliament.</summary>
    [AvaloniaFact]
    public void Pictures_of_the_state_windows()
    {
        MainWindow window = OpenWorld();
        EditingSession session = window.Session!;
        _ = StatesWindow.ShowAsync(window, session, "at-states", "st-valmere", message => { });
        StatesWindow states = Opened<StatesWindow>(window);
        SaveParts(states, "states", "State", "Overlords", "Relations");
        states.Close();
        states = null!;
        FunctionsWindow offices = FunctionsWindow.Open(window, session, "st-valmere", "Valmere", "fn-king", message => { });
        Save(offices, "offices");
        NextHolderWindow next = NextHolderWindow.Open(window, session, "fn-king", message => { });
        Save(next, "next-holder");
        next.Close();
        AppointMoreKings(session.Editor);
        FamilyTreeWindow succession = FamilyTreeWindow.OpenSuccession(window, session, "fn-king");
        Dispatcher.UIThread.RunJobs();
        succession.FitZoom();
        Save(succession, "succession");
        succession.Close();
        offices.Close();
        ParliamentWindow parliament = ParliamentWindow.Open(window, session, "fn-council", message => { });
        Save(parliament, "parliament");
        parliament.Close();
        window.Close();
    }

    // Three kings are of one family: for the picture, a few more, with two families that follow them.
    private static void AppointMoreKings(MapEditor editor)
    {
        SuccessionLaw family = new SuccessionLaw { Rule = SuccessionRule.YoungestChild, Sexes = SuccessionSexes.Alike };
        SuccessionLaw stranger = new SuccessionLaw { Rule = SuccessionRule.Stranger };
        NameLibrary names = NameLibrary.Empty.WithList(NameList.Empty("Kings")
            .With(NameKind.MaleFirstName, new[] { "Rowan", "Alaric", "Tobias", "Corin", "Lucan", "Bertram" })
            .With(NameKind.FemaleFirstName, new[] { "Isolde", "Maren", "Linnet", "Sabine", "Ysmay" }));
        NewPeople people = new NewPeople(LineageSettings.Medieval, names, null);
        int seed = 4;
        foreach ((SuccessionLaw law, int count) in new[] { (family, 1), (stranger, 1), (family, 2), (stranger, 1), (family, 1) })
        {
            Appointments made = NextHolder.Appoint(editor.Characters, "fn-king", null, count, law, people, new Worldbuilder.Model.Generators.SeededRandom(seed++));
            CommandResult result = editor.Execute(new AppointHoldersCommand(made.People, made.Holdings));
            Assert.True(result.WasDone, result.RefusalReason);
        }
    }

    /// <summary>The windows of people and dynasties.</summary>
    [AvaloniaFact]
    public void Pictures_of_the_windows_of_people()
    {
        MainWindow window = OpenWorld();
        EditingSession session = window.Session!;
        _ = CharactersWindow.ShowAsync(window, session, "ch-6", message => { });
        CharactersWindow characters = Opened<CharactersWindow>(window);
        SaveParts(characters, "characters", "Person", "Family", "Attributes");
        characters.Close();
        _ = LineagesWindow.ShowAsync(window, session, "ln-val", message => { });
        LineagesWindow dynasties = Opened<LineagesWindow>(window);
        Save(dynasties, "dynasties");
        dynasties.GetLogicalDescendants().OfType<SectionTabs>().First().Select("Family and members");
        Dispatcher.UIThread.RunJobs();
        Save(dynasties, "dynasties-members");
        dynasties.Close();
        _ = FamilyTreeWindow.ShowAsync(window, session, "ch-3");
        Opened<FamilyTreeWindow>(window).OpenPerson("ch-8");  // the "+" of Wenna: her husband appears
        Save(Opened<FamilyTreeWindow>(window), "family-tree");
        Opened<FamilyTreeWindow>(window).Close();
        _ = GenerateFamiliesWindow.ShowAsync(window, session, new List<string>(), message => { });
        Save(Opened<GenerateFamiliesWindow>(window), "generate-families");
        Opened<GenerateFamiliesWindow>(window).Close();
        AddUnmarriedPeople(session, "ln-est", "ln-old");
        _ = GenerateFamiliesWindow.ShowAsync(window, session, new[] { "ch-6", "ch-more-1040", "ch-more-1048" }, message => { });
        GenerateFamiliesWindow family = Opened<GenerateFamiliesWindow>(window);
        CharactersWindowTests.FindBox(family, "Seed").Text = "3";
        CharactersWindowTests.Press(family, "Generate");
        SaveParts(family, "generate", "Ancestors", "Marriages");
        family.Close();
        _ = NameListsWindow.ShowAsync(window, session.Names, message => { });
        Save(Opened<NameListsWindow>(window), "name-lists");
        window.Close();
    }

    // The example world has almost nobody left to marry: a few people more for the picture.
    private static void AddUnmarriedPeople(EditingSession session, params string[] lineageIds)
    {
        string[] men = { "Rowan", "Alaric", "Tobias", "Corin", "Lucan" };
        string[] women = { "Isolde", "Maren", "Linnet", "Sabine", "Ysmay" };
        List<Character> people = new List<Character>();
        for (int year = 1040; year < 1160; year += 4)
        {
            Sex sex = year % 8 == 0 ? Sex.Male : Sex.Female;
            people.Add(new Character("ch-more-" + year, (sex == Sex.Male ? men : women)[year / 8 % 5])
            {
                Sex = sex,
                Birth = new CharacterDate(year, ""),
                Death = new CharacterDate(year + 40 + (year * 7 % 30), ""),
                LineageId = lineageIds[year / 4 % 3 % lineageIds.Length],
            });
        }

        CommandResult result = session.Editor.Execute(new AddFamilyCommand(people, new List<Marriage>()));
        Assert.True(result.WasDone, result.RefusalReason);
    }

    /// <summary>The windows of attributes, dates, looks and pictures.</summary>
    [AvaloniaFact]
    public void Pictures_of_the_other_windows()
    {
        MainWindow window = OpenWorld();
        EditingSession session = window.Session!;
        _ = AttributeDialog.AskAsync(window, session.Editor.Attributes.Find("at-culture"));
        SaveAndClose<AttributeDialog>(window, "attribute");
        _ = AttributeDialog.AskAsync(window, session.Editor.Attributes.Find("at-lands"));
        SaveAndClose<AttributeDialog>(window, "nested-groups");
        _ = AttributeDialog.AskAsync(window, session.Editor.Attributes.Find("at-states"));
        SaveAndClose<AttributeDialog>(window, "kinds-of-link");
        List<string> west = ExampleWorld.Where(session.Editor, p => p.X < 480);
        _ = SpanDialog.AskAsync(window, session.Editor.Timed, west, "dt-1066");
        SaveAndClose<SpanDialog>(window, "set-between-dates");
        _ = DatesWindow.ShowAsync(window, session, message => { });
        SaveAndClose<DatesWindow>(window, "dates");
        window.RunCommand("Find");
        SaveAndClose<FindCommandWindow>(window, "find-a-command");
        _ = ExportDialog.AskAsync(window, ExportChoices.Default with { CartographerStyle = true, Title = "Westron" }, "Map mode: States. Date: Year 1066.");
        SaveAndClose<ExportDialog>(window, "export");
        _ = CustomStyleDialog.AskAsync(window, new CustomStyleDraft { DisplayName = "Old coast" }, false);
        SaveAndClose<CustomStyleDialog>(window, "line-style-window");
        _ = SettingsWindow.Show(window, window.Preferences, "Appearance");
        SaveAndClose<SettingsWindow>(window, "settings");
        WikiWindow wiki = WikiWindow.Open(window, () => window.ShortcutKeysNow);
        wiki.Follow("1-start/first-map.md");  // a page without pictures: they would be the ones of before
        SaveAndClose<WikiWindow>(window, "wiki");
        window.Close();
    }

    /// <summary>The window "Merge tiny provinces", and the map with its slivers selected.</summary>
    [AvaloniaFact]
    public void Picture_of_merging_tiny_provinces()
    {
        MainWindow window = OpenWorld();
        AddRiverBesideBorders(window.Session!.Editor);
        window.FindControl<MenuItem>("MergeTinyMenuItem")!.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        TinyProvincesWindow tiny = Opened<TinyProvincesWindow>(window);
        Save(tiny, "merge-tiny-provinces");
        tiny.ShowNext();
        Save(window, "merge-tiny-provinces-before");
        tiny.Merge();
        Save(window, "merge-tiny-provinces-after");
        window.Close();
    }

    /// <summary>The window "Succession risks", with a child on a throne, who then takes a second one from the lawful heir.</summary>
    [AvaloniaFact]
    public void Picture_of_the_succession_risks()
    {
        MainWindow window = OpenWorld();
        MapEditor editor = window.Session!.Editor;
        Character[] added =
        {
            new Character("ch-x1", "Godiva") { Sex = Sex.Female, Birth = new CharacterDate(1046, ""), Death = new CharacterDate(1110, ""), FatherId = "ch-6", LineageId = "ln-val" },
            new Character("ch-x2", "Cedric") { Sex = Sex.Male, Birth = new CharacterDate(1066, ""), Death = new CharacterDate(1120, ""), FatherId = "ch-9", MotherId = "ch-8", LineageId = "ln-est" },
        };
        foreach (Character person in added)
        {
            Assert.True(editor.Execute(new AddCharacterCommand(person)).WasDone);
        }

        Assert.True(editor.Execute(new AddHoldingCommand(new Holding("hd-x1", "ch-x2", "fn-prince") { Start = 1079 })).WasDone);
        Assert.True(editor.Execute(new AddHoldingCommand(new Holding("hd-x2", "ch-x2", "fn-king") { Start = 1093 })).WasDone);
        window.FindControl<MenuItem>("SuccessionRisksMenuItem")!.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        SuccessionRisksWindow risks = Opened<SuccessionRisksWindow>(window);
        SuccessionRisksWindowTests.Wait(risks);
        risks.List.SelectedIndex = 0;
        Save(risks, "succession-risks");
        risks.KindBox.SelectedIndex = 1;
        SuccessionRisksWindowTests.Wait(risks);
        risks.List.SelectedIndex = 1;
        Save(risks, "succession-crises");
        window.Close();
    }

    /// <summary>A map exported on parchment.</summary>
    [AvaloniaFact]
    public void Picture_of_an_exported_map()
    {
        MapEditor editor = ExampleWorld.Build();
        ExportScene scene = new ExportScene(editor.Map, new ProvinceShapes(editor.Map), editor.Features, editor.Timed, "at-states", null)
        {
            Look = editor.Look with { ShowNames = true },
            Characters = editor.Characters,
            Cartography = editor.Cartography.WithLook(editor.Cartography.Look with { Shown = false }),
        };
        ExportSettings settings = ExportSettings.Default with { Width = 1400, CartographerStyle = true, Title = "Westron" };
        using (RenderTargetBitmap picture = PngMapPainter.Paint(scene, settings, "dt-1066"))
        {
            string folder = Path.Combine(MapImages.RepositoryFolder(), "artifacts", "wiki-pictures");
            Directory.CreateDirectory(folder);
            picture.Save(Path.Combine(folder, "export-parchment.jpg"), new JpegBitmapEncoderOptions { Quality = 82 });
        }
    }

    // A river that cuts provinces and winds round the longest border between
    // two of them, a little to one side and then to the other: it leaves slivers.
    private static void AddRiverBesideBorders(MapEditor editor)
    {
        List<Position> longest = new List<Position>();
        foreach (Worldbuilder.Model.Geometry.Border border in editor.Map.Borders)
        {
            List<Position> line = editor.Map.FullLine(border);
            bool between = editor.Map.ProvinceOnLeftOf(new BorderStep(border.Id, false)) != null
                && editor.Map.ProvinceOnLeftOf(new BorderStep(border.Id, true)) != null;
            if (between && line.Count > longest.Count)
            {
                longest = line;
            }
        }

        List<Position> river = new List<Position>();
        int step = Math.Max(1, longest.Count / 12);
        for (int i = 0; i < longest.Count; i += step)
        {
            double aside = river.Count % 2 == 0 ? 3 : -3;
            river.Add(new Position(longest[i].X + aside, longest[i].Y + aside));
        }

        RiverEffects cuts = new RiverEffects(false, true, false, 10);
        CommandResult result = editor.Execute(new AddRiverCommand(new River(StableIds.NewRiverId(), "Winding", river, null, cuts), 0.5));
        Assert.True(result.WasDone, result.RefusalReason);
    }

    private static MainWindow OpenEmpty()
    {
        Application.Current!.RequestedThemeVariant = UiThemes.CartographerVariant;
        MainWindow window = new MainWindow { Width = 1200, Height = 760 };
        window.SetRenderScaling(1.5);
        window.Show();
        GroupPanelTests.WaitForDemoMap(window);
        window.StartEmptyMap();
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    internal static MainWindow OpenWorld()
    {
        MainWindow window = OpenEmpty();
        EditingSession session = window.Session!;
        session.Names.Replace(NameLibrary.Empty.WithList(NameList.Empty("Westron names")
            .With(NameKind.MaleFirstName, new[] { "Aldric", "Edwin", "Osric", "Godric", "Leofric", "Harold", "Cedric", "Wulfstan" })
            .With(NameKind.FemaleFirstName, new[] { "Matilda", "Wenna", "Edith", "Godiva", "Hilda", "Mildred", "Rowena" })
            .With(NameKind.LineageName, new[] { "Alding", "Beorning", "Carrow", "Dunmore", "Estmere" })));
        session.ImportFlag(ExampleWorld.Flag.ToArray(), ".svg");
        ExampleWorld.Fill(session.Editor);
        session.Editor.ShowDate("dt-1066");
        window.FindControl<MapView>("MapArea")!.FitWholeMap();
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    private static void ClickMap(MapView view, EditingSession session, Position where)
    {
        session.Selection.Pressed(view.Viewport.ToScreen(where), false);
        session.Selection.Released(view.Viewport.ToScreen(where));
        Dispatcher.UIThread.RunJobs();
    }

    private static void Tab(MainWindow window, string name)
    {
        window.FindControl<TabItem>(name)!.IsSelected = true;
        Dispatcher.UIThread.RunJobs();
    }

    private static T Opened<T>(MainWindow window) where T : Window
    {
        Dispatcher.UIThread.RunJobs();
        return window.OwnedWindows.OfType<T>().Single();
    }

    private static void SaveAndClose<T>(MainWindow window, string name) where T : Window
    {
        T opened = Opened<T>(window);
        Save(opened, name);
        opened.Close();
        Dispatcher.UIThread.RunJobs();
    }

    // One picture per part (tab) of a window: "states-overlords".
    private static void SaveParts(Window window, string name, params string[] parts)
    {
        foreach (string part in parts)
        {
            window.GetLogicalDescendants().OfType<SectionTabs>().First().Select(part);
            Dispatcher.UIThread.RunJobs();
            Save(window, name + "-" + part.ToLowerInvariant());
        }
    }

    internal static void Save(Window window, string name)
    {
        window.SetRenderScaling(1.5);
        Dispatcher.UIThread.RunJobs();
        using WriteableBitmap picture = window.CaptureRenderedFrame()!;
        string folder = Path.Combine(MapImages.RepositoryFolder(), "artifacts", "wiki-pictures");
        Directory.CreateDirectory(folder);
        picture.Save(Path.Combine(folder, name + ".jpg"), new JpegBitmapEncoderOptions { Quality = 82 });
    }
}
