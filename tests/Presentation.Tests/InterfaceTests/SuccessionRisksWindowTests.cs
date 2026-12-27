// SuccessionRisksWindowTests.cs
//
// WHAT: the Succession risks window: what the list shows, the choices, the law of
// the office and the one for the others, the change of the map that is followed,
// and the buttons.

using System;
using System.Linq;
using System.Threading;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.SuccessionRisks;
using Worldbuilder.Presentation.Interface;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class SuccessionRisksWindowTests
{
    // King Robert of Arles (1000 to 1050, reigns from 1020) has a daughter, Ada (1022),
    // and a son, Hugh (1040); Hugh reigns from 1050 to 1080, and Ada's son Ivo (1045) after him.
    private static SuccessionRisksWindow OpenRisks(MainWindow window)
    {
        MapEditor editor = window.Session!.Editor;
        Assert.True(editor.Execute(new CreateAttributeCommand(AttributeDefinition.MakeStates("at-s", "States", new[] { new LinkKind("lk-vassal", "Vassal", false) },
            new[] { new PoliticalState("st-a", "Arles", new MapColour(1, 2, 3), null, null, title: "Kingdom of") }))).WasDone);
        editor.Execute(new AddFunctionCommand(new StateFunction("fn-king", "st-a", "King") { IsHeadOfState = true }));
        editor.Execute(new AddCharacterCommand(new Character("robert", "Robert") { Sex = Sex.Male, Birth = new CharacterDate(1000, ""), Death = new CharacterDate(1050, "") }));
        editor.Execute(new AddCharacterCommand(new Character("ada", "Ada") { Sex = Sex.Female, FatherId = "robert", Birth = new CharacterDate(1022, ""), Death = new CharacterDate(1070, "") }));
        editor.Execute(new AddCharacterCommand(new Character("hugh", "Hugh") { Sex = Sex.Male, FatherId = "robert", Birth = new CharacterDate(1040, ""), Death = new CharacterDate(1080, "") }));
        editor.Execute(new AddHoldingCommand(new Holding("hd-1", "robert", "fn-king") { Start = 1020 }));
        Assert.True(editor.Execute(new AddHoldingCommand(new Holding("hd-2", "hugh", "fn-king") { Start = 1050 })).WasDone);
        editor.Execute(new AddCharacterCommand(new Character("ivo", "Ivo") { Sex = Sex.Male, MotherId = "ada", Birth = new CharacterDate(1045, ""), Death = new CharacterDate(1110, "") }));
        Assert.True(editor.Execute(new AddHoldingCommand(new Holding("hd-3", "ivo", "fn-king") { Start = 1085 })).WasDone);
        window.FindControl<MenuItem>("SuccessionRisksMenuItem")!.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        SuccessionRisksWindow risks = window.OwnedWindows.OfType<SuccessionRisksWindow>().Single();
        Wait(risks);
        Assert.Equal("Second offices", risks.KindBox.SelectedItem);
        Assert.Equal(0, risks.List.ItemCount);  // one state: nobody can hold an office in another one
        risks.KindBox.SelectedIndex = 1;        // foreign inheritances and crises
        Wait(risks);  // "Rulers only" is ticked there, so it looks again
        Assert.True(risks.RulersBox.IsChecked);
        return risks;
    }

    // The search runs beside the app: wait until its result is shown.
    internal static void Wait(SuccessionRisksWindow risks)
    {
        Dispatcher.UIThread.RunJobs();
        DateTime end = DateTime.UtcNow.AddSeconds(30);
        while (!risks.Search.IsCompleted && DateTime.UtcNow < end)
        {
            Thread.Sleep(5);
            Dispatcher.UIThread.RunJobs();
        }

        Assert.True(risks.Search.IsCompletedSuccessfully);
        Dispatcher.UIThread.RunJobs();
    }

    private static string[] Shown(SuccessionRisksWindow risks)
    {
        return risks.List.Items.OfType<Succession>().SelectMany(one => one.Warnings.Select(warning => one.TakenAt + " " + warning.Title)).ToArray();
    }

    // Answers the small window that asks for a law.
    private static void AnswerLaw(SuccessionRisksWindow risks, string button, SuccessionSexes sexes)
    {
        CharactersWindowTests.Press(risks, button);
        Dispatcher.UIThread.RunJobs();
        SuccessionLawWindow asked = risks.OwnedWindows.OfType<SuccessionLawWindow>().Single();
        asked.Boxes.SexBox.SelectedIndex = (int)sexes;
        CharactersWindowTests.Press(asked, "OK");
        Wait(risks);
    }

    [AvaloniaFact]
    public void The_successions_of_the_map_are_judged()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            SuccessionRisksWindow risks = OpenRisks(window);
            Assert.Equal(new[] { "1050 Child heir", "1085 Empty throne" }, Shown(risks));
            Assert.Contains("2 successions looked at: 0 by someone who already held an office in another state, 0 with a foreign inheritance, 2 with a crisis.", risks.TextShown);
            Assert.Contains("1050, Arles, King: Hugh after Robert", CharactersWindowTests.Texts(risks));
            risks.List.SelectedIndex = 0;
            Assert.Contains("Law: Eldest child, men first (this office has none of its own).", risks.TextShown);
            Assert.Contains("In line: 1. Hugh, son, aged 10; 2. Ada, daughter, aged 28; 3. Ivo, grandson, aged 5.", risks.TextShown);

            risks.KindBox.SelectedIndex = 2;  // foreign inheritances
            Assert.Empty(Shown(risks));
            risks.KindBox.SelectedIndex = 3;
            Assert.Equal(2, Shown(risks).Length);

            risks.AgeOfMajorityBox.Value = 10;
            Assert.StartsWith("Looking...", risks.TextShown);
            Wait(risks);
            Assert.Equal(new[] { "1085 Empty throne" }, Shown(risks));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Second_offices_are_shown_first_a_vassal_and_its_overlord_included()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            SuccessionRisksWindow risks = OpenRisks(window);
            risks.KindBox.SelectedIndex = 0;
            Wait(risks);
            MapEditor editor = window.Session!.Editor;
            PoliticalState county = new PoliticalState("st-c", "Coire", new MapColour(4, 5, 6), null, null);
            Assert.True(editor.Execute(new AddStateCommand("at-s", county)).WasDone);
            Assert.True(editor.Execute(new SetStateLinkCommand("at-s", "st-c", "st-a", "lk-vassal", null)).WasDone);
            editor.Execute(new AddFunctionCommand(new StateFunction("fn-count", "st-c", "Count") { IsHeadOfState = true }));
            Assert.True(editor.Execute(new AddHoldingCommand(new Holding("hd-4", "ivo", "fn-count") { Start = 1070 })).WasDone);
            Wait(risks);
            Assert.Contains("2 successions looked at: 1 by someone who already held an office in another state, 0 with a foreign", risks.TextShown);
            Assert.Equal(1085, Assert.IsType<Succession>(Assert.Single(risks.List.Items)).TakenAt);
            Assert.Contains("Ivo already ruled Coire.", CharactersWindowTests.Texts(risks));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void The_law_of_the_office_is_set_here_and_comes_before_the_other_one()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            SuccessionRisksWindow risks = OpenRisks(window);
            MapEditor editor = window.Session!.Editor;
            AnswerLaw(risks, "Change...", SuccessionSexes.Alike);
            Assert.Equal(new[] { "1050 Heir passed over", "1050 Child heir", "1085 Empty throne" }, Shown(risks));  // Ada was the eldest
            Assert.Null(editor.Characters.FindFunction("fn-king")!.Law);

            risks.List.SelectedIndex = 0;
            AnswerLaw(risks, "Succession law...", SuccessionSexes.MenFirst);
            Assert.Equal(new SuccessionLaw(), editor.Characters.FindFunction("fn-king")!.Law);
            Assert.Equal(new[] { "1050 Child heir", "1085 Empty throne" }, Shown(risks));
            Assert.Contains("Law: Eldest child, men first.", risks.TextShown);  // still selected

            risks.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Z, KeyModifiers = KeyModifiers.Control });
            Wait(risks);
            Assert.Null(editor.Characters.FindFunction("fn-king")!.Law);
            Assert.Equal(3, Shown(risks).Length);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void The_list_follows_the_map()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            SuccessionRisksWindow risks = OpenRisks(window);
            MapEditor editor = window.Session!.Editor;
            editor.Execute(new RemoveHoldingCommand("hd-3"));
            Wait(risks);
            Assert.Equal(new[] { "1050 Child heir" }, Shown(risks));

            // Painting provinces does not search again.
            System.Threading.Tasks.Task before = risks.Search;
            string province = editor.Map.Provinces.First().Id;
            Assert.True(editor.Execute(new SetAttributeValueCommand("at-s", new[] { province }, AttributeValue.FromState("st-a"))).WasDone);
            Dispatcher.UIThread.RunJobs();
            Assert.Same(before, risks.Search);

            editor.Execute(new RemoveHoldingCommand("hd-2"));
            Wait(risks);
            Assert.Contains("No head of state has followed another one yet.", risks.TextShown);
            risks.RulersBox.IsChecked = false;
            Wait(risks);
            Assert.Contains("No office holder has followed another one yet.", risks.TextShown);

            // Each choice of "Look for" remembers its own tick.
            risks.KindBox.SelectedIndex = 0;
            risks.RulersBox.IsChecked = true;
            risks.KindBox.SelectedIndex = 3;
            Assert.False(risks.RulersBox.IsChecked);
            risks.KindBox.SelectedIndex = 0;
            Assert.True(risks.RulersBox.IsChecked);
            Wait(risks);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void The_buttons_open_the_office_and_its_succession()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            SuccessionRisksWindow risks = OpenRisks(window);
            risks.List.SelectedIndex = 0;
            CharactersWindowTests.Press(risks, "Offices...");
            CharactersWindowTests.Press(risks, "Offices...");  // the same window again, not a second one
            Assert.Equal("fn-king", risks.OwnedWindows.OfType<FunctionsWindow>().Single().ShownFunctionId);
            CharactersWindowTests.Press(risks, "See succession");
            Assert.Equal("fn-king", window.OwnedWindows.OfType<FamilyTreeWindow>().Single().OfficeId);
        }
        finally
        {
            window.Close();
        }
    }
}
