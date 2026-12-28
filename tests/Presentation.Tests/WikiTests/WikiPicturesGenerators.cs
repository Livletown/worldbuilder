// WikiPicturesGenerators.cs
//
// WHAT: another part of the WikiPictures class ("partial class", see WikiPictures.cs):
// the pictures of the Generate people window, one for each of its starts, on the example world.

using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.ThroneHistories;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Tests.InterfaceTests;
using Xunit;

namespace Worldbuilder.Presentation.Tests.WikiTests;

/// <summary>The pictures of the generators (see the file header).</summary>
public sealed partial class WikiPictures
{
    /// <summary>The Generate people window.</summary>
    [AvaloniaFact]
    public void Pictures_of_the_generators()
    {
        MainWindow window = OpenWorld();
        EditingSession session = window.Session!;
        _ = GeneratePeopleWindow.ShowThroneAsync(window, session, null, message => { });
        GeneratePeopleWindow generator = GeneratorSteps.Opened(window);
        CharactersWindowTests.FindBox(generator, "Seed").Text = "3";
        ((ThroneMakerPart)generator.Maker).AddEvent(ThroneEventKind.Coup);
        ((ThroneMakerPart)generator.Maker).AddEvent(ThroneEventKind.DaughterInherits);
        GeneratorSteps.Generate(generator);
        Save(generator, "generate-throne");
        SaveParts(generator, "generate-throne", "Events", "Spouses");
        SaveVote(generator, session);
        SaveNoThrone(generator);
        SaveSeveralLines(generator);

        generator.StartFrom(GeneratorStart.Houses);
        GeneratorSteps.Wait(generator);
        ((HousesMakerPart)generator.Maker).AddWedding();
        GeneratorSteps.Wait(generator);
        SaveParts(generator, "generate-houses", "Houses", "Weddings");
        SaveDrag(generator);
        generator.ChooseWay(second: true);
        GeneratorSteps.Wait(generator);
        Save(generator, "generate-families");
        generator.Close();

        AddUnmarriedPeople(session, "ln-est", "ln-old");
        session.Generator.Descendants = true;
        _ = GeneratePeopleWindow.ShowAsync(window, session, GeneratorStart.People, new[] { "ch-6", "ch-more-1040", "ch-more-1048" }, message => { });
        generator = GeneratorSteps.Opened(window);
        CharactersWindowTests.FindBox(generator, "Seed").Text = "3";
        GeneratorSteps.Generate(generator);
        SaveParts(generator, "generate", "Ancestors", "Marriages");
        generator.Close();
        session.Generator.Descendants = false;
        _ = GeneratePeopleWindow.ShowAsync(window, session, GeneratorStart.People, new[] { "ch-6" }, message => { });
        generator = GeneratorSteps.Opened(window);
        CharactersWindowTests.FindBox(generator, "Seed").Text = "3";
        GeneratorSteps.Generate(generator);
        Save(generator, "generate-relatives");
        generator.Close();
        _ = GeneratePeopleWindow.ShowAsync(window, session, GeneratorStart.TwoPeople, new[] { "ch-6", "ch-more-1044" }, message => { });
        generator = GeneratorSteps.Opened(window);
        CharactersWindowTests.FindBox(generator, "Seed").Text = "3";
        LinkMakerPart links = (LinkMakerPart)generator.Maker;
        links.Ways.Filters.Kind.SelectedIndex = 2;
        GeneratorSteps.Wait(generator);
        Save(generator, "link-two-people-ancestors");
        links.Ways.Filters.Kind.SelectedIndex = 0;
        links.Ways.Choose(links.Ways.Shown[0].Idea);
        GeneratorSteps.Generate(generator);
        Save(generator, "link-two-people");
        window.Close();
    }

    // A house being drawn with the mouse, on the empty line under the others.
    private static void SaveDrag(GeneratePeopleWindow generator)
    {
        HousesMakerPart houses = (HousesMakerPart)generator.Maker;
        double until = houses.PlanNow().Until;
        Point[] places = new[] { until - 130, until - 100, until - 40 }.Select(year =>
        {
            (Point at, Canvas of) = houses.Timeline.PlaceOf(null, year);
            return of.TranslatePoint(at, generator)!.Value;
        }).ToArray();
        generator.MouseDown(places[0], MouseButton.Left);
        generator.MouseMove(places[1], RawInputModifiers.LeftMouseButton);
        generator.MouseMove(places[2], RawInputModifiers.LeftMouseButton);
        Save(generator, "generate-houses-draw");
        generator.MouseUp(places[2], MouseButton.Left);
        GeneratorSteps.Wait(generator);
    }

    // The same throne, given by a vote of the election simulator.
    private static void SaveVote(GeneratePeopleWindow generator, EditingSession session)
    {
        ThroneMakerPart throne = (ThroneMakerPart)generator.Maker;
        double from = throne.History!.Spans[0].From;
        Assert.True(session.Editor.Execute(new PutSocietyCommand("Add a country", ReadySocieties.Make(0, "Norland", from - 10, from + 400, 7))).WasDone);
        RemoveEvents(throne);
        throne.AddEvent(ThroneEventKind.Election);
        throne.EventRows[0].Taker.Choose(ThroneTaker.ElectionWinner, null);
        GeneratorSteps.Generate(generator);
        SaveParts(generator, "generate-throne-vote", "Events");
    }

    // The same throne, empty while the state is a republic.
    private static void SaveNoThrone(GeneratePeopleWindow generator)
    {
        ThroneMakerPart throne = (ThroneMakerPart)generator.Maker;
        RemoveEvents(throne);
        throne.AddEvent(ThroneEventKind.NoThrone);
        throne.EventRows[0].GetLogicalDescendants().OfType<TextBox>().Single(box => box.PlaceholderText == "never").Text =
            (throne.EventRows[0].Event.Year + 50).ToString(System.Globalization.CultureInfo.InvariantCulture);
        throne.EventRows[0].GetLogicalDescendants().OfType<ComboBox>().Single(box => box.ItemsSource is string[] words && words.Contains("A republic")).SelectedIndex = 1;
        GeneratorSteps.Generate(generator);
        SaveParts(generator, "generate-throne-republic", "Events");
    }

    // Two coups, then an occupation: three families claim the throne, and the first one gets it back.
    private static void SaveSeveralLines(GeneratePeopleWindow generator)
    {
        ThroneMakerPart throne = (ThroneMakerPart)generator.Maker;
        RemoveEvents(throne);
        for (int coup = 0; coup < 2; coup++)
        {
            throne.AddEvent(ThroneEventKind.Coup);
            GeneratorSteps.Generate(generator);
        }

        // The two coups early enough to leave room for what follows.
        double first = throne.EventRows.Min(row => row.Event.Year);
        for (int place = 0; place < 2; place++)
        {
            ThroneEventRow row = throne.EventRows[place];
            row.GetLogicalDescendants().OfType<TextBox>().First().Text = (first - 20 + (place * 35)).ToString(System.Globalization.CultureInfo.InvariantCulture);
            ComboBox fates = row.GetLogicalDescendants().OfType<ComboBox>().Last(box => box.ItemsSource is List<string> words && words.Contains("Claims it, gives up"));
            fates.SelectedIndex = ((List<string>)fates.ItemsSource!).IndexOf("Claims it, goes on");
        }

        GeneratorSteps.Generate(generator);
        throne.AddEvent(ThroneEventKind.NoThrone);
        GeneratorSteps.Generate(generator);
        Assert.Equal(ThroneTaker.ClaimantLine, throne.EventRows[2].Event.Taker);
        generator.GetLogicalDescendants().OfType<SectionTabs>().First().Select("Events");
        Dispatcher.UIThread.RunJobs();
        throne.EventRows[2].BringIntoView();
        Save(generator, "generate-throne-claimants-events");
    }

    private static void RemoveEvents(ThroneMakerPart throne)
    {
        foreach (ThroneEventRow row in throne.EventRows)
        {
            Button cross = row.GetLogicalDescendants().OfType<Button>().First(button => ToolTip.GetTip(button) as string == "Remove this event");
            cross.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        }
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
}
