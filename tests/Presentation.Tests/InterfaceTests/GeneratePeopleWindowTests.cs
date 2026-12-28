// GeneratePeopleWindowTests.cs
//
// WHAT: the Generate people window in the real app, for a throne, for the houses
// defined by the user and for the relatives of a person: what each start makes, what is said when
// it cannot, "Keep" as one undo step, and what is remembered when the window opens again. The
// families made at random and the descendants: GenerateFamiliesOneTests.cs and ...SeveralTests.cs.

using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.HouseTrees;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.ThroneHistories;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Tests.LookTests;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class GeneratePeopleWindowTests
{
    private static readonly System.Action<string> Quiet = message => { };

    // Two states with a crown never held; a list of names.
    internal static MapEditor Prepare(MainWindow window)
    {
        window.Session!.Names.Replace(NameLibrary.Empty.WithList(NameList.Empty("Runian names")
            .With(NameKind.MaleFirstName, new[] { "Aldric", "Edwin", "Osric", "Godric", "Harold", "Leofric", "Wulfstan" })
            .With(NameKind.FemaleFirstName, new[] { "Matilda", "Wenna", "Edith", "Godiva", "Hilda" })
            .With(NameKind.LineageName, new[] { "Alding", "Beorning", "Carrow", "Dunmore", "Estmere" })));
        MapEditor editor = window.Session!.Editor;
        Assert.True(editor.Execute(new CreateAttributeCommand(AttributeDefinition.MakeStates("at-s", "States", new LinkKind[0],
            new[] { new PoliticalState("st-a", "Arles", new MapColour(1, 2, 3), null, null) }))).WasDone);
        Assert.True(editor.Execute(new AddFunctionCommand(new StateFunction("fn-king", "st-a", "King of Arles") { IsHeadOfState = true })).WasDone);
        return editor;
    }

    internal static GeneratePeopleWindow OpenThrone(MainWindow window)
    {
        _ = GeneratePeopleWindow.ShowThroneAsync(window, window.Session!, "fn-king", Quiet);
        GeneratePeopleWindow generator = GeneratorSteps.Opened(window);
        CharactersWindowTests.FindBox(generator, "Seed").Text = "5";
        GeneratorSteps.Generate(generator);
        return generator;
    }

    [AvaloniaFact]
    public void A_throne_gets_rulers_an_event_changes_them_and_keep_is_one_step()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            MapEditor editor = Prepare(window);
            GeneratePeopleWindow generator = OpenThrone(window);
            ThroneMakerPart throne = Assert.IsType<ThroneMakerPart>(generator.Maker);
            Assert.Equal(0, throne.History!.Spans.First(span => span.Rules).From);  // two centuries, proposed: the office was never held
            Assert.Equal(200, throne.History.Spans.Last(span => span.Rules).Until);
            Assert.DoesNotContain(throne.History.Spans, span => !span.Rules);
            Assert.StartsWith(throne.History.Spans.Count + " rulers", throne.Picture.Summary);

            // A coup: the picture follows by itself, and the row says what happened.
            throne.AddEvent(ThroneEventKind.Coup);
            Assert.False(Button(generator, "Keep").IsEnabled);  // the picture is not the one of the choices any more
            GeneratorSteps.Wait(generator);
            Assert.True(Button(generator, "Keep").IsEnabled);
            Assert.Contains("overthrown", Assert.Single(throne.EventRows).OutcomeWords);
            Assert.Contains(throne.History!.Spans, span => !span.Rules);

            int people = throne.History.Additions.People.Count;
            CharactersWindowTests.Press(generator, "Keep");
            Assert.Equal(people, editor.Characters.Characters.Count);
            Assert.NotEmpty(editor.Characters.Holdings);
            Assert.NotEmpty(editor.Characters.Claims);
            editor.Undo();
            Assert.Empty(editor.Characters.Characters);
            Assert.Empty(editor.Characters.Holdings);
            Assert.Empty(editor.Characters.Claims);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Events_are_suggested_remembered_and_said_when_impossible()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            Prepare(window);
            GeneratePeopleWindow generator = OpenThrone(window);
            GeneratorSteps.Press(generator, "Suggest events");
            ThroneMakerPart throne = (ThroneMakerPart)generator.Maker;
            List<ThroneEvent> events = throne.EventRows.ConvertAll(row => row.Event);
            Assert.True(events.Count >= 2);
            Assert.Equal(events.Count, events.Select(one => one.Kind).Distinct().Count());  // not three coups
            generator.Close();

            // Not kept: the list is there again.
            generator = OpenThrone(window);
            throne = (ThroneMakerPart)generator.Maker;
            Assert.Equal(events, throne.EventRows.ConvertAll(row => row.Event));

            // Events after the last year: said beside each, and the rest is made without them.
            CharactersWindowTests.FindBox(generator, "Last year").Text = "5";
            Assert.Equal("", GeneratorSteps.Generate(generator));
            Assert.All(throne.EventRows, row => Assert.StartsWith("The year must be between 0 and 5", row.OutcomeWords));
            Assert.NotNull(generator.Made);

            // Years the wrong way round: said, and nothing can be kept.
            CharactersWindowTests.FindBox(generator, "Last year").Text = "-20";
            Assert.Equal("The last year must come after the first one.", GeneratorSteps.Generate(generator));
            Assert.Null(generator.Made);
            Assert.False(Button(generator, "Keep").IsEnabled);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Houses_are_drawn_filled_with_people_and_remembered()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            MapEditor editor = Prepare(window);
            _ = GeneratePeopleWindow.ShowAsync(window, window.Session!, GeneratorStart.Houses, new List<string>(), Quiet);
            GeneratePeopleWindow generator = GeneratorSteps.Opened(window);
            HousesMakerPart houses = Assert.IsType<HousesMakerPart>(generator.Maker);
            UseSeed(generator, "5");
            Assert.Equal(3, houses.Tree!.Houses.Count);  // two houses, and the one of their wedding
            Assert.All(houses.Tree.Houses, house => Assert.Equal("", house.Problem));

            houses.AddWedding();
            GeneratorSteps.Wait(generator);
            Assert.NotNull(Assert.Single(houses.Tree!.Weddings).Marriage);
            Assert.Contains(CharactersWindowTests.Texts(generator), text => text.Contains(" marries "));

            // A house taken out: the one that came from it is told so, or comes from the other one alone.
            HouseTreePlan before = houses.PlanNow();
            generator.Close();
            _ = GeneratePeopleWindow.ShowAsync(window, window.Session!, GeneratorStart.Houses, new List<string>(), Quiet);
            generator = GeneratorSteps.Opened(window);
            houses = (HousesMakerPart)generator.Maker;
            UseSeed(generator, "5");
            Assert.Equal(before.Houses, houses.PlanNow().Houses);
            Assert.Equal(before.Weddings, houses.PlanNow().Weddings);

            int people = houses.Tree!.Additions.People.Count;
            CharactersWindowTests.Press(generator, "Keep");
            Assert.Equal(people, editor.Characters.Characters.Count);
            Assert.True(editor.Characters.Lineages.Count >= 3);  // the three houses, and those that spouses came from
            Assert.Single(editor.Characters.Lineages, lineage => lineage.SecondParentId != null);
            editor.Undo();
            Assert.Empty(editor.Characters.Lineages);
        }
        finally
        {
            window.Close();
        }
    }

    // The window opens with a seed drawn by chance, and with a few seeds a house cannot be
    // made (the app says so). A test needs the same people every time.
    private static void UseSeed(GeneratePeopleWindow generator, string seed)
    {
        CharactersWindowTests.FindBox(generator, "Seed").Text = seed;
        Assert.Equal("", GeneratorSteps.Generate(generator));
        GeneratorSteps.Wait(generator);  // showing the houses can ask for the same people once more
        Assert.NotNull(generator.Made);
    }

    [AvaloniaFact]
    public void Houses_can_come_from_a_dynasty_of_the_map()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            MapEditor editor = Prepare(window);
            _ = GeneratePeopleWindow.ShowAsync(window, window.Session!, GeneratorStart.Houses, new List<string>(), Quiet);
            CharactersWindowTests.Press(GeneratorSteps.Opened(window), "Keep");
            Dispatcher.UIThread.RunJobs();
            Lineage first = editor.Characters.Lineages[0];
            _ = LineagesWindow.ShowAsync(window, window.Session!, first.Id, Quiet);
            Dispatcher.UIThread.RunJobs();
            CharactersWindowTests.Press(window.OwnedWindows.OfType<LineagesWindow>().Single(), "Generate houses...");
            GeneratePeopleWindow generator = GeneratorSteps.Opened(window);
            HousesMakerPart houses = (HousesMakerPart)generator.Maker;
            Assert.Equal(first.Id, houses.PlanNow().Houses[0].DynastyId);
            Lineage branch = Assert.Single(houses.Tree!.Additions.Lineages, lineage => lineage.FirstParentId != null);  // the others: dynasties of spouses
            Assert.Equal(first.Id, branch.FirstParentId);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Relatives_are_made_around_the_person_selected()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            MapEditor editor = Prepare(window);
            editor.Execute(new AddCharacterCommand(new Character("ch-x", "Aldric") { Sex = Sex.Male, Birth = new CharacterDate(1000, ""), Death = new CharacterDate(1060, "") }));
            _ = CharactersWindow.ShowAsync(window, window.Session!, "ch-x", Quiet);
            Dispatcher.UIThread.RunJobs();
            CharactersWindow characters = window.OwnedWindows.OfType<CharactersWindow>().Single();
            CharactersWindowTests.Press(characters, "Generate relatives...");
            GeneratePeopleWindow generator = GeneratorSteps.Opened(window);
            KinMakerPart relatives = Assert.IsType<KinMakerPart>(generator.Maker);
            foreach (CheckBox kind in generator.GetLogicalDescendants().OfType<CheckBox>().Where(box => box.Content is "Husband or wife" or "Children" or "Brothers and sisters" or "Cousins"))
            {
                kind.IsChecked = kind.Content is "Cousins";
            }

            GeneratorSteps.Wait(generator);
            Assert.NotEmpty(generator.Made!.Additions.People);
            Assert.All(generator.Made.Additions.People, person => Assert.True(relatives.Preview.IsVisible && person.Birth.Number < 1060));

            // Nothing ticked: said, nothing to keep.
            generator.GetLogicalDescendants().OfType<CheckBox>().Single(box => box.Content is "Cousins").IsChecked = false;
            GeneratorSteps.Wait(generator);
            Assert.Null(generator.Made);
            Assert.Contains("Tick at least one kind of relative.", CharactersWindowTests.Texts(generator));
        }
        finally
        {
            window.Close();
        }
    }

    // A change of the map while the window is open: the people are made again from the new map.
    [AvaloniaFact]
    public void The_window_follows_the_map()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            MapEditor editor = Prepare(window);
            GeneratePeopleWindow generator = OpenThrone(window);
            Assert.NotNull(generator.Made);
            editor.Execute(new RemoveFunctionCommand("fn-king"));
            GeneratorSteps.Wait(generator);
            CharacterBook book = editor.Characters;
            Assert.True(generator.Made == null || generator.Made.Additions.Offices.Count == 1);  // no office any more, or a new crown
            Assert.Empty(book.Functions);
        }
        finally
        {
            window.Close();
        }
    }

    private static Button Button(Window target, string words)
    {
        return target.GetLogicalDescendants().OfType<Button>().Single(button => ButtonWords.Of(button) == words);
    }
}
