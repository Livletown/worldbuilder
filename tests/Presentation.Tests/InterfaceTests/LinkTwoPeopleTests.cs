// LinkTwoPeopleTests.cs
//
// WHAT: "Generate people > Two people" (LinkMakerPart.cs): the list follows the two people, a
// click makes another link, the year, the filters, the question before a link that contradicts a succession, Keep and undo.

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.FamilyLinks;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Interface;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class LinkTwoPeopleTests
{
    // Alaric is Duke of Coire until 1030; his brother Bruno follows. Conrad, older than Bruno, and Dora have no family.
    private static GeneratePeopleWindow Open(MainWindow window, params string[] people)
    {
        MapEditor editor = GeneratePeopleWindowTests.Prepare(window);
        foreach (Character person in new[]
        {
            Person("ch-father", "Otto", Sex.Male, 940, 1000), Person("ch-mother", "Greta", Sex.Female, 945, 1010),
            Person("ch-king", "Alaric", Sex.Male, 970, 1030) with { FatherId = "ch-father", MotherId = "ch-mother" },
            Person("ch-brother", "Bruno", Sex.Male, 975, 1050) with { FatherId = "ch-father", MotherId = "ch-mother" },
            Person("ch-older", "Conrad", Sex.Male, 972, 1049), Person("ch-dora", "Dora", Sex.Female, 974, 1040),
        })
        {
            Assert.True(editor.Execute(new AddCharacterCommand(person)).WasDone);
        }

        Assert.True(editor.Execute(new AddFunctionCommand(new StateFunction("fn-duke", "st-a", "Duke of Coire").WithLaw(new SuccessionLaw()))).WasDone);
        Assert.True(editor.Execute(new AddHoldingCommand(new Holding("hd-1", "ch-king", "fn-duke") { Start = 1000, End = 1030 })).WasDone);
        Assert.True(editor.Execute(new AddHoldingCommand(new Holding("hd-2", "ch-brother", "fn-duke") { Start = 1030 })).WasDone);
        _ = GeneratePeopleWindow.ShowAsync(window, window.Session!, GeneratorStart.TwoPeople, people, message => { });
        return GeneratorSteps.Opened(window);
    }

    private static Character Person(string id, string name, Sex sex, double birth, double death)
    {
        return new Character(id, name) { Sex = sex, Birth = new CharacterDate(birth, ""), Death = new CharacterDate(death, "") };
    }

    private static List<RadioButton> Rows(LinkMakerPart part)
    {
        return part.Ways.GetLogicalDescendants().OfType<RadioButton>().ToList();
    }

    [AvaloniaFact]
    public void The_way_clicked_is_made_and_kept()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            GeneratePeopleWindow generator = Open(window, "ch-king", "ch-dora");
            LinkMakerPart part = Assert.IsType<LinkMakerPart>(generator.Maker);
            Assert.StartsWith("Today: no link", part.TodayWords, StringComparison.Ordinal);
            Assert.Equal(part.Ways.Shown.Count, Rows(part).Count);
            Assert.Equal(LinkRecipe.Wedding, part.Ways.Chosen!.Recipe);
            Assert.Single(generator.Made!.Additions.Marriages);

            // Another way: the wedding of Bruno.
            LinkIdea bruno = new LinkIdea(LinkRecipe.Wedding, "ch-brother", "ch-dora");
            Rows(part).Single(row => bruno.Equals(row.Tag)).IsChecked = true;
            GeneratorSteps.Wait(generator);
            Assert.True(generator.Made!.Additions.Marriages.Single().Joins("ch-brother"));

            // The year typed, a wrong one then a good one.
            part.Ways.YearBox.Text = "1100";
            GeneratorSteps.Wait(generator);
            Assert.Null(generator.Made);
            part.Ways.YearBox.Text = "1002";
            GeneratorSteps.Wait(generator);
            Assert.Equal(1002, generator.Made!.Additions.Marriages.Single().Married.Number);

            // Another seed: the same way, in the same year.
            generator.TryAgain();
            GeneratorSteps.Wait(generator);
            Assert.Equal(bruno, part.Ways.Chosen);
            Assert.Equal("1002", part.Ways.YearBox.Text);

            CharacterBook before = window.Session!.Editor.Characters;
            Assert.Equal("Link two people: done (Ctrl+Z to undo).", generator.Keep());
            Assert.Single(window.Session.Editor.Characters.MarriagesOf("ch-dora"));
            window.Session.Editor.Undo();
            Assert.Same(before, window.Session.Editor.Characters);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void The_filters_hide_ways_and_choose_one_that_is_shown()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            GeneratePeopleWindow generator = Open(window, "ch-king", "ch-dora");
            LinkMakerPart part = (LinkMakerPart)generator.Maker;
            part.Ways.Filters.Kind.SelectedIndex = 2;
            GeneratorSteps.Wait(generator);
            Assert.NotEmpty(Rows(part));
            Assert.All(part.Ways.Shown, one => Assert.Equal(FamilyLinkKind.CommonAncestor, one.Kind));
            Assert.Contains(part.Ways.Shown, one => one.Idea == part.Ways.Chosen);
            part.Ways.Choose(part.Ways.Shown[^1].Idea);
            Assert.Equal(part.Ways.Chosen, Rows(part).Single(row => row.IsChecked == true).Tag);
            part.Ways.Filters.Kind.SelectedIndex = 0;
            part.Ways.Filters.NobodyNew.IsChecked = true;
            GeneratorSteps.Wait(generator);
            Assert.All(part.Ways.Shown, one => Assert.Equal(0, one.NewPeople));
            Assert.Empty(generator.Made!.Additions.People);

            // The filters stay for other people. With none shown, nothing is made, so nothing hidden can be kept.
            part.Ways.Filters.NobodyNew.IsChecked = false;
            part.Ways.Filters.Kind.SelectedIndex = 2;
            part.People.Second.Pick("ch-older", "Conrad");
            GeneratorSteps.Wait(generator);
            Assert.Equal(FamilyLinkKind.CommonAncestor, part.Ways.Shown.Single(one => one.Idea == part.Ways.Chosen).Kind);
            part.Ways.Filters.Kind.SelectedIndex = 4;  // a child of two men
            GeneratorSteps.Wait(generator);
            Assert.Empty(part.Ways.Shown);
            Assert.Null(part.Ways.Chosen);
            Assert.True(generator.Made!.Additions.IsEmpty);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Other_people_give_another_list()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            GeneratePeopleWindow generator = Open(window, "ch-king");
            LinkMakerPart part = (LinkMakerPart)generator.Maker;
            Assert.Null(generator.Made);
            Assert.Empty(Rows(part));
            part.People.Second.Pick("ch-brother", "Bruno");
            GeneratorSteps.Wait(generator);
            Assert.Equal("Today: Bruno is the brother of Alaric.", part.TodayWords);
            part.People.Second.Pick("ch-older", "Conrad");
            GeneratorSteps.Wait(generator);
            Assert.StartsWith("Today: no link", part.TodayWords, StringComparison.Ordinal);
            Assert.Contains(part.Ways.Shown, one => one.After == "Conrad is the brother of Alaric");
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void A_new_brother_who_should_have_inherited_is_asked_about()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            GeneratePeopleWindow generator = Open(window, "ch-king", "ch-older");
            LinkMakerPart part = (LinkMakerPart)generator.Maker;
            LinkIdea sameParents = new LinkIdea(LinkRecipe.Parent, "ch-father", "ch-older");
            Rows(part).Single(row => sameParents.Equals(row.Tag)).IsChecked = true;
            GeneratorSteps.Wait(generator);
            Assert.Contains("it should have gone to Conrad", generator.Made!.Question!.Text, StringComparison.Ordinal);

            // Refused, then accepted.
            foreach (string answer in new[] { "Cancel", "Keep this link" })
            {
                CharactersWindowTests.Press(generator, "Keep");
                Dispatcher.UIThread.RunJobs();
                Assert.Null(window.Session!.Editor.Characters.Find("ch-older")!.FatherId);
                CharactersWindowTests.Press(generator.OwnedWindows.OfType<ChoiceDialog>().Single(), answer);
                Dispatcher.UIThread.RunJobs();
            }

            Assert.Equal("ch-father", window.Session!.Editor.Characters.Find("ch-older")!.FatherId);
        }
        finally
        {
            window.Close();
        }
    }
}
