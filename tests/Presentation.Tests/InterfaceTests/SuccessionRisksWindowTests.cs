// SuccessionRisksWindowTests.cs
//
// WHAT: the Succession risks window: what the list shows for one year and for
// all of history, the choices, the year that follows the date shown, the
// change of the map that is followed, and the two buttons.

using System;
using System.Linq;
using System.Threading;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.SuccessionRisks;
using Worldbuilder.Model.Time;
using Worldbuilder.Presentation.Interface;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class SuccessionRisksWindowTests
{
    // King Robert of Arles (1000 to 1050, reigns from 1020) has a daughter, Ada (1022),
    // and a son, Hugh (1040); Hugh reigns from 1050 and dies childless in 1080.
    private static SuccessionRisksWindow OpenRisks(MainWindow window)
    {
        MapEditor editor = window.Session!.Editor;
        Assert.True(editor.Execute(new CreateAttributeCommand(AttributeDefinition.MakeStates("at-s", "States", new LinkKind[0],
            new[] { new PoliticalState("st-a", "Arles", new MapColour(1, 2, 3), null, null, title: "Kingdom of") }))).WasDone);
        editor.Execute(new AddFunctionCommand(new StateFunction("fn-king", "st-a", "King") { IsHeadOfState = true }));
        editor.Execute(new AddCharacterCommand(new Character("robert", "Robert") { Sex = Sex.Male, Birth = new CharacterDate(1000, ""), Death = new CharacterDate(1050, "") }));
        editor.Execute(new AddCharacterCommand(new Character("ada", "Ada") { Sex = Sex.Female, FatherId = "robert", Birth = new CharacterDate(1022, ""), Death = new CharacterDate(1070, "") }));
        editor.Execute(new AddCharacterCommand(new Character("hugh", "Hugh") { Sex = Sex.Male, FatherId = "robert", Birth = new CharacterDate(1040, ""), Death = new CharacterDate(1080, "") }));
        editor.Execute(new AddHoldingCommand(new Holding("hd-1", "robert", "fn-king") { Start = 1020 }));
        Assert.True(editor.Execute(new AddHoldingCommand(new Holding("hd-2", "hugh", "fn-king") { Start = 1050 })).WasDone);
        window.FindControl<MenuItem>("SuccessionRisksMenuItem")!.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        SuccessionRisksWindow risks = window.OwnedWindows.OfType<SuccessionRisksWindow>().Single();
        Wait(risks);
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
        return risks.List.Items.OfType<Succession>().SelectMany(one => one.Warnings.Select(warning => one.Seat.At + " " + warning.Title)).ToArray();
    }

    [AvaloniaFact]
    public void One_year_then_all_of_history()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            SuccessionRisksWindow risks = OpenRisks(window);
            Assert.Equal(1050, risks.YearBox.Value);  // no date on this map: the year the last ruler came
            Assert.Empty(Shown(risks));
            Assert.Contains("1 succession looked at: 0 with a foreign inheritance, 0 with a crisis.", risks.TextShown);

            risks.YearBox.Value = 1045;
            Wait(risks);
            Assert.Equal(new[] { "1045 Child heir" }, Shown(risks));
            risks.List.SelectedIndex = 0;
            Assert.Contains("In line: 1. Hugh, son, aged 5; 2. Ada, daughter, aged 23.", risks.TextShown);

            risks.WhoBox.SelectedIndex = (int)SuccessionSexes.Alike;
            Wait(risks);
            Assert.Empty(Shown(risks));  // Ada, the eldest, is grown up
            risks.WhoBox.SelectedIndex = (int)SuccessionSexes.MenFirst;

            risks.WhenBox.SelectedIndex = 1;
            Wait(risks);
            Assert.False(risks.YearBox.IsEnabled);
            Assert.Equal(new[] { "1050 Child heir", "1080 No heir" }, Shown(risks));
            risks.KindBox.SelectedIndex = 1;  // foreign inheritances
            Assert.Empty(Shown(risks));
            risks.KindBox.SelectedIndex = 2;
            Assert.Equal(2, Shown(risks).Length);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void The_list_follows_the_map_and_the_year_follows_the_date_shown()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            SuccessionRisksWindow risks = OpenRisks(window);
            MapEditor editor = window.Session!.Editor;
            Assert.True(editor.Execute(new AddDateCommand(new HistoryDate("dt-1", "Year 1075", 1075))).WasDone);
            editor.ShowDate("dt-1");
            Wait(risks);
            Assert.Equal(1075, risks.YearBox.Value);
            Assert.Equal(new[] { "1075 No heir" }, Shown(risks));

            editor.Execute(new AddCharacterCommand(new Character("ivo", "Ivo") { Sex = Sex.Male, FatherId = "hugh", Birth = new CharacterDate(1055, "") }));
            Wait(risks);
            Assert.Empty(Shown(risks));
            editor.Undo();
            Wait(risks);
            Assert.Equal(new[] { "1075 No heir" }, Shown(risks));

            // Painting provinces does not search again.
            System.Threading.Tasks.Task before = risks.Search;
            string province = window.Session!.Editor.Map.Provinces.First().Id;
            Assert.True(editor.Execute(new SetAttributeValueCommand("at-s", new[] { province }, AttributeValue.FromState("st-a"))).WasDone);
            Dispatcher.UIThread.RunJobs();
            Assert.Same(before, risks.Search);

            // "Look for" during a search does not present the old result as the new one.
            risks.YearBox.Value = 1076;
            risks.KindBox.SelectedIndex = 2;
            Assert.StartsWith("Looking...", risks.TextShown);
            risks.YearBox.Value = 1075;
            Wait(risks);

            // An emptied box keeps the year until another one is typed.
            risks.YearBox.Value = null;
            Wait(risks);
            Assert.Null(risks.YearBox.Value);
            Assert.Equal(new[] { "1075 No heir" }, Shown(risks));

            risks.YearBox.Value = 900;
            Wait(risks);
            Assert.Contains("There is no head of state in that year.", risks.TextShown);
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
            risks.YearBox.Value = 1045;
            Wait(risks);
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
