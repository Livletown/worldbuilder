// GeneratePeopleMemoryTests.cs
//
// WHAT: the Generate people window when things happen in an unusual order: opened again
// for another office, choices changed while people are being made, years typed badly,
// the map changed meanwhile; and its part "Spouses".
//
// WHY: each of these once went wrong while the window was reviewed. The usual ways: GeneratePeopleWindowTests.cs.

using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Tests.LookTests;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class GeneratePeopleMemoryTests
{
    private static readonly System.Action<string> Quiet = message => { };

    // Two states, each with a crown never held.
    private static MapEditor Prepare(MainWindow window)
    {
        MapEditor editor = window.Session!.Editor;
        PoliticalState[] states = { new PoliticalState("st-a", "Arles", new MapColour(1, 2, 3), null, null), new PoliticalState("st-b", "Bern", new MapColour(1, 2, 9), null, null) };
        Assert.True(editor.Execute(new CreateAttributeCommand(AttributeDefinition.MakeStates("at-s", "States", new LinkKind[0], states))).WasDone);
        Assert.True(editor.Execute(new AddFunctionCommand(new StateFunction("fn-a", "st-a", "King of Arles") { IsHeadOfState = true })).WasDone);
        Assert.True(editor.Execute(new AddFunctionCommand(new StateFunction("fn-b", "st-b", "King of Bern") { IsHeadOfState = true })).WasDone);
        return editor;
    }

    private static GeneratePeopleWindow OpenThrone(MainWindow window, string officeId)
    {
        _ = GeneratePeopleWindow.ShowThroneAsync(window, window.Session!, officeId, Quiet);
        return GeneratorSteps.Opened(window);
    }

    private static SuccessionLawBoxes LawOf(GeneratePeopleWindow generator)
    {
        return generator.GetLogicalDescendants().OfType<SuccessionLawBoxes>().First();
    }

    private static Button KeepOf(GeneratePeopleWindow generator)
    {
        return generator.GetLogicalDescendants().OfType<Button>().First(button => (button.Content as string) == "Keep");
    }

    // Lets the work end without asking for new work, as when the user does nothing.
    private static void LetTheWorkEnd(GeneratePeopleWindow generator)
    {
        for (int i = 0; i < 1000 && !generator.Work.IsCompleted; i++)
        {
            Thread.Sleep(5);
            Dispatcher.UIThread.RunJobs(DispatcherPriority.Normal);
        }

        Assert.True(generator.Work.IsCompleted);
    }

    [AvaloniaFact]
    public void Asking_for_another_office_or_dynasty_while_open_shows_it()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            MapEditor editor = Prepare(window);
            Lineage alding = new Lineage("ln-x", "Alding", new MapColour(4, 5, 6));
            Assert.True(editor.Execute(new AddGeneratedPeopleCommand(new BookAdditions { Lineages = new[] { alding } }, "Dynasty")).WasDone);
            OpenThrone(window, "fn-a");
            GeneratePeopleWindow generator = OpenThrone(window, "fn-b");
            Assert.Equal("fn-b", Assert.IsType<ThroneOffice>(Assert.IsType<ThroneMakerPart>(generator.Maker).OfficeBox.SelectedItem).Office.Id);

            _ = GeneratePeopleWindow.ShowHousesAsync(window, window.Session!, "ln-x", Quiet);
            generator = GeneratorSteps.Opened(window);
            Assert.Contains(Assert.IsType<HousesMakerPart>(generator.Maker).HouseRows, row => row.House.DynastyId == "ln-x");
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void The_law_chosen_for_an_office_is_remembered()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            Prepare(window);
            GeneratePeopleWindow generator = OpenThrone(window, "fn-a");
            LawOf(generator).Show(new SuccessionLaw { Rule = SuccessionRule.BrothersFirst });
            GeneratorSteps.Wait(generator);

            // To another office and back.
            ComboBox offices = Assert.IsType<ThroneMakerPart>(generator.Maker).OfficeBox;
            int first = offices.SelectedIndex;
            offices.SelectedIndex = 1 - first;
            GeneratorSteps.Wait(generator);
            Assert.NotEqual(SuccessionRule.BrothersFirst, LawOf(generator).Law.Rule);
            offices.SelectedIndex = first;
            GeneratorSteps.Wait(generator);
            Assert.Equal(SuccessionRule.BrothersFirst, LawOf(generator).Law.Rule);

            // Closed and opened again.
            generator.Close();
            Assert.Equal(SuccessionRule.BrothersFirst, LawOf(OpenThrone(window, "fn-a")).Law.Rule);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void People_made_for_older_choices_cannot_be_kept()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            Prepare(window);
            GeneratePeopleWindow generator = OpenThrone(window, "fn-a");
            generator.TryAgain();
            CharactersWindowTests.FindBox(generator, "Last year").Text = "150";
            LetTheWorkEnd(generator);
            Assert.False(KeepOf(generator).IsEnabled);

            GeneratorSteps.Wait(generator);
            generator.TryAgain();
            generator.StartFrom(GeneratorStart.Houses);
            LetTheWorkEnd(generator);
            Assert.False(KeepOf(generator).IsEnabled);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void A_year_typed_badly_is_said_beside_the_house()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            Prepare(window);
            _ = GeneratePeopleWindow.ShowAsync(window, window.Session!, GeneratorStart.Houses, new List<string>(), Quiet);
            GeneratePeopleWindow generator = GeneratorSteps.Opened(window);
            HouseRow row = Assert.IsType<HousesMakerPart>(generator.Maker).HouseRows[1];
            row.GetLogicalDescendants().OfType<TextBox>().First(box => box.PlaceholderText == "goes on").Text = "l50";
            GeneratorSteps.Wait(generator);
            Assert.Contains(row.GetLogicalDescendants().OfType<TextBlock>(), text => text.Classes.Contains("problem") && !string.IsNullOrEmpty(text.Text));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Keep_refuses_when_the_office_was_removed_meanwhile()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            MapEditor editor = Prepare(window);
            GeneratePeopleWindow generator = OpenThrone(window, "fn-a");
            Assert.True(editor.Execute(new RemoveFunctionCommand("fn-a")).WasDone);
            Assert.Contains("no longer", generator.Keep());
            Assert.Empty(editor.Characters.Characters);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Spouses_come_from_dynasties_as_chosen_and_the_choice_is_remembered()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            MapEditor editor = Prepare(window);
            GeneratePeopleWindow generator = OpenThrone(window, "fn-a");
            Assert.Equal("75", CharactersWindowTests.FindBox(generator, "Spouses from a dynasty (%)").Text);
            CharactersWindowTests.FindBox(generator, "Spouses from a dynasty (%)").Text = "100";
            GeneratorSteps.Wait(generator);
            generator.Keep();
            CharacterBook book = editor.Characters;
            Assert.True(book.Lineages.Count > 1);
            Assert.NotEmpty(book.Marriages);
            Assert.All(book.Marriages, marriage => Assert.True(book.Find(marriage.FirstId)!.LineageId != null && book.Find(marriage.SecondId)!.LineageId != null));

            Dispatcher.UIThread.RunJobs();
            window.OwnedWindows.OfType<GeneratePeopleWindow>().SingleOrDefault()?.Close();
            generator = OpenThrone(window, "fn-b");
            Assert.Equal("100", CharactersWindowTests.FindBox(generator, "Spouses from a dynasty (%)").Text);

            // A number that cannot be: nothing to keep.
            CharactersWindowTests.FindBox(generator, "Spouses from a dynasty (%)").Text = "140";
            GeneratorSteps.Wait(generator);
            Assert.False(KeepOf(generator).IsEnabled);
        }
        finally
        {
            window.Close();
        }
    }
}
