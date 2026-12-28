// FirstRulerChildrenWindowTests.cs
//
// WHAT: "Generate people > A throne" with a first ruler of the map who has no children: the
// app makes some, and asks when they contradict a succession of the map.

using System;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.ThroneHistories;
using Worldbuilder.Presentation.Interface;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class FirstRulerChildrenWindowTests
{
    // King Alaric has no children; his duchy went to his brother.
    internal static GeneratePeopleWindow Open(MainWindow window)
    {
        MapEditor editor = GeneratePeopleWindowTests.Prepare(window);
        Assert.True(editor.Execute(new AddCharacterCommand(Man("ch-father", "Otto", 940, 1000, null))).WasDone);
        Assert.True(editor.Execute(new AddCharacterCommand(Man("ch-king", "Alaric", 970, 1030, "ch-father"))).WasDone);
        Assert.True(editor.Execute(new AddCharacterCommand(Man("ch-brother", "Bruno", 975, 1050, "ch-father"))).WasDone);
        Assert.True(editor.Execute(new AddFunctionCommand(new StateFunction("fn-duke", "st-a", "Duke of Coire").WithLaw(new SuccessionLaw()))).WasDone);
        Assert.True(editor.Execute(new AddHoldingCommand(new Holding("hd-1", "ch-king", "fn-duke") { Start = 1000, End = 1030 })).WasDone);
        Assert.True(editor.Execute(new AddHoldingCommand(new Holding("hd-2", "ch-brother", "fn-duke") { Start = 1030 })).WasDone);
        window.Session!.Generator.Thrones["fn-king"] = new ThronePlan("fn-king", 1000, 1150) { First = FirstRuler.PersonOfMap, FirstPersonId = "ch-king" };
        return GeneratePeopleWindowTests.OpenThrone(window);
    }

    private static Character Man(string id, string name, double birth, double death, string? father)
    {
        return new Character(id, name) { Sex = Sex.Male, Birth = new CharacterDate(birth, ""), Death = new CharacterDate(death, ""), FatherId = father };
    }

    // The question over the generator, or null.
    private static ChoiceDialog? Question(GeneratePeopleWindow generator)
    {
        Dispatcher.UIThread.RunJobs();
        return generator.OwnedWindows.OfType<ChoiceDialog>().SingleOrDefault();
    }

    private static string? Second(ThroneMakerPart throne)
    {
        return throne.History!.Preview.Find(throne.History.Spans.Where(span => span.Rules).ElementAt(1).PersonId)!.FatherId;
    }

    [AvaloniaFact]
    public void The_children_stay_when_the_user_accepts_them()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            GeneratePeopleWindow generator = Open(window);
            ThroneMakerPart throne = (ThroneMakerPart)generator.Maker;
            ChoiceDialog question = Question(generator)!;
            Assert.Contains("Duke of Coire, 1030: Bruno inherited it from Alaric", question.GetLogicalDescendants().OfType<SelectableTextBlock>().Single().Text, StringComparison.Ordinal);
            CharactersWindowTests.Press(question, "Keep the children");
            GeneratorSteps.Generate(generator);
            Assert.Null(Question(generator));  // asked once
            Assert.Equal("ch-king", Second(throne));
            Assert.True(throne.ChildrenBox.IsChecked);

            // Ticked again: the question comes back.
            throne.ChildrenBox.IsChecked = false;
            GeneratorSteps.Wait(generator);
            Assert.Null(Question(generator));
            Assert.Equal("ch-father", Second(throne));
            throne.ChildrenBox.IsChecked = true;
            GeneratorSteps.Wait(generator);
            Question(generator)!.Close();
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void The_brother_inherits_when_the_user_wants_no_children()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            GeneratePeopleWindow generator = Open(window);
            ThroneMakerPart throne = (ThroneMakerPart)generator.Maker;
            CharactersWindowTests.Press(Question(generator)!, "No children");
            GeneratorSteps.Wait(generator);
            Assert.Null(Question(generator));
            Assert.False(throne.ChildrenBox.IsChecked);
            Assert.Empty(throne.History!.Preview.ChildrenOf("ch-king", adoptive: false));
            Assert.Equal("ch-father", Second(throne));

            // Another office shown and back: the answer is remembered with the plan.
            throne.Remember(kept: false);
            Assert.Equal("ch-king", window.Session!.Generator.Thrones["fn-king"].ChildlessFirstId);

            // The answer was about Alaric: another first ruler is not concerned, and Alaric still gets none when he comes back.
            ComboBox first = generator.GetLogicalDescendants().OfType<ComboBox>().Single(box => box.ItemsSource is string[] words && words.Contains("The heir of the last one"));
            Assert.True(throne.ChildrenBox.IsVisible);
            first.SelectedIndex = (int)FirstRuler.NewDynasty;
            GeneratorSteps.Wait(generator);
            Assert.Null(throne.History!.FirstWithoutChildren);
            first.SelectedIndex = (int)FirstRuler.PersonOfMap;
            GeneratorSteps.Wait(generator);
            Assert.False(throne.ChildrenBox.IsChecked);
            Assert.Null(Question(generator));
        }
        finally
        {
            window.Close();
        }
    }

    // Two questions never stand over each other: the one about the children waits.
    [AvaloniaFact]
    public void The_question_waits_for_another_one()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            GeneratePeopleWindow generator = Open(window);
            Question(generator)!.Close();
            GeneratorSteps.Wait(generator);
            ((ThroneMakerPart)generator.Maker).ChildrenBox.IsChecked = true;
            _ = ChoiceDialog.AskAsync(generator, "Another", "Another question?", "Yes");
            GeneratorSteps.Wait(generator);
            ChoiceDialog other = Question(generator)!;
            Assert.Equal("Another", other.Title);
            other.Close();
            Assert.Equal("New children contradict the map", Question(generator)!.Title);
        }
        finally
        {
            window.Close();
        }
    }
}
