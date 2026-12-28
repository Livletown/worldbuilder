// HouseDrawingTests.cs
//
// WHAT: drawing houses and weddings with the mouse on the picture of "Generate people >
// Houses" (HouseTimeline*.cs): the rows of the form follow.

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.HouseTrees;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Interface;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class HouseDrawingTests
{
    // Runs a test on two houses of 1000 to 1200: a (1000 to 1150) and b (1020, goes on).
    private static void WithTwoHouses(Action<GeneratePeopleWindow, HousesMakerPart> test)
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            window.Session!.Generator.Houses = new HouseTreePlan(
                new[] { new HousePlan("1") { From = 1000, Until = 1150 }, new HousePlan("2") { From = 1020 } }, new List<WeddingPlan>(), 1200);
            _ = GeneratePeopleWindow.ShowAsync(window, window.Session!, GeneratorStart.Houses, new List<string>(), message => { });
            GeneratePeopleWindow generator = GeneratorSteps.Opened(window);
            test(generator, (HousesMakerPart)generator.Maker);
        }
        finally
        {
            window.Close();
        }
    }

    private static Point At(Window window, HousesMakerPart houses, string? key, double year)
    {
        (Point at, Canvas of) = houses.Timeline.PlaceOf(key, year);
        return of.TranslatePoint(at, window)!.Value;
    }

    private static void Press(Window window, Point from, Point to)
    {
        window.MouseMove(from, RawInputModifiers.None);
        window.MouseDown(from, MouseButton.Left);
        window.MouseMove(new Point((from.X + to.X) / 2, (from.Y + to.Y) / 2), RawInputModifiers.LeftMouseButton);
        window.MouseMove(to, RawInputModifiers.LeftMouseButton);
        Dispatcher.UIThread.RunJobs();
    }

    private static void Drag(Window window, Point from, Point to)
    {
        Press(window, from, to);
        window.MouseUp(to, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void A_house_a_branch_and_a_wedding_are_drawn_and_the_rows_follow()
    {
        WithTwoHouses((window, houses) =>
        {
            Press(window, At(window, houses, null, 1040), At(window, houses, null, 1120));
            Assert.Equal("New house, 1040 to 1120", houses.Timeline.DragWords);
            window.MouseUp(At(window, houses, null, 1120), MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
            HousePlan drawn = houses.HouseRows[2].House;
            Assert.Equal((1040.0, 1120.0), (drawn.From, drawn.Until!.Value));
            Assert.Equal("", houses.Timeline.DragWords);

            Drag(window, At(window, houses, "2", 1090), At(window, houses, null, 1100));
            HousePlan branch = houses.HouseRows[3].House;
            Assert.Equal((1100.0, "2"), (branch.From, branch.FirstParent));

            Drag(window, At(window, houses, "1", 1050), At(window, houses, "2", 1060));
            WeddingPlan wedding = Assert.Single(houses.WeddingRows).Wedding;
            Assert.Equal(new WeddingPlan("1", "2", 1060), wedding);

            // The people come for what was drawn.
            GeneratorSteps.Wait(window);
            Assert.Equal(4, houses.Tree!.Houses.Count(house => house.HeadIds.Count > 0));
            Assert.NotNull(houses.Tree.Weddings[0].Marriage);
        });
    }

    [AvaloniaFact]
    public void The_ends_the_house_and_the_wedding_move_and_ctrl_z_takes_back()
    {
        WithTwoHouses((window, houses) =>
        {
            HouseTreePlan first = houses.PlanNow();
            Drag(window, At(window, houses, "1", 1150), At(window, houses, "1", 1130));
            Assert.Equal(1130, houses.HouseRows[0].House.Until);
            Drag(window, At(window, houses, "1", 1000), At(window, houses, "1", 1010));
            Assert.Equal(1010, houses.HouseRows[0].House.From);
            Drag(window, At(window, houses, "1", 1060), At(window, houses, "1", 1080));
            Assert.Equal((1030.0, 1150.0), (houses.HouseRows[0].House.From, houses.HouseRows[0].House.Until!.Value));

            for (int i = 0; i < 3; i++)
            {
                window.KeyPressQwerty(PhysicalKey.Z, RawInputModifiers.Control);
            }

            Assert.True(HouseTreeEdits.AreSame(first, houses.PlanNow()));

            Drag(window, At(window, houses, "1", 1050), At(window, houses, "2", 1060));
            Drag(window, At(window, houses, "2", 1060), At(window, houses, "2", 1075));
            Assert.Equal(1075, Assert.Single(houses.WeddingRows).Wedding.Year);
            Drag(window, At(window, houses, "1", 1075), At(window, houses, null, 1075));
            Assert.Empty(houses.WeddingRows);
            HousePlan founded = houses.HouseRows[2].House;
            Assert.Equal((1075.0, "1", "2"), (founded.From, founded.FirstParent, founded.SecondParent));
        });
    }

    [AvaloniaFact]
    public void Escape_gives_up_and_a_click_only_shows()
    {
        WithTwoHouses((window, houses) =>
        {
            HouseTreePlan before = houses.PlanNow();
            Point to = At(window, houses, "1", 1100);
            Press(window, At(window, houses, "1", 1050), to);
            window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
            window.MouseUp(to, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
            Assert.True(window.IsVisible);  // Escape closed nothing
            Drag(window, At(window, houses, "2", 1100), At(window, houses, "2", 1100));
            Drag(window, At(window, houses, null, 1100), At(window, houses, null, 1100));
            Assert.True(HouseTreeEdits.AreSame(before, houses.PlanNow()));
        });
    }

    [AvaloniaFact]
    public void A_plan_that_changes_during_a_drag_waits_for_its_end()
    {
        WithTwoHouses((window, houses) =>
        {
            // Ctrl+Z while the house just drawn is held.
            Drag(window, At(window, houses, null, 1040), At(window, houses, null, 1120));
            Point to = At(window, houses, "3", 1090);
            Press(window, At(window, houses, "3", 1080), to);
            window.KeyPressQwerty(PhysicalKey.Z, RawInputModifiers.Control);
            window.MouseMove(to + new Point(5, 0), RawInputModifiers.LeftMouseButton);
            window.MouseUp(to, MouseButton.Left);
            Assert.Equal(1050, houses.HouseRows[2].House.From);

            // Its year is emptied, and the people are asked for while it is held.
            CharactersWindowTests.FindBox(houses.HouseRows[2], "Year").Text = "";
            Press(window, At(window, houses, "3", 1080), to);
            window.GenerateFromSeedBox();
            window.MouseMove(to + new Point(5, 0), RawInputModifiers.LeftMouseButton);
            window.MouseUp(to, MouseButton.Left);
            GeneratorSteps.Wait(window);
            Assert.Equal(3, houses.HouseRows.Count);
        });
    }

    [AvaloniaFact]
    public void After_typing_ctrl_z_says_so_and_leaves_the_map_alone()
    {
        WithTwoHouses((window, houses) =>
        {
            MainWindow main = (MainWindow)window.Owner!;
            CommandResult added = main.Session!.Editor.Execute(new PutSocietyCommand("Add a country", ReadySocieties.Make(0, "Norland", 0, 100, 1)));
            Assert.True(added.WasDone);
            Drag(window, At(window, houses, "1", 1060), At(window, houses, "1", 1080));
            CharactersWindowTests.FindBox(houses.HouseRows[1], "Year").Text = "10x";
            houses.Timeline.PlaceOf("1", 0).Of.Focus();
            window.KeyPressQwerty(PhysicalKey.Z, RawInputModifiers.Control);
            Assert.Single(main.Session.Editor.Societies.Societies);
            Assert.Equal(1020, houses.HouseRows[0].House.From);

            // Another drag leaves the box with its mistake as it is.
            Drag(window, At(window, houses, "1", 1060), At(window, houses, "1", 1080));
            Assert.Equal("10x", CharactersWindowTests.FindBox(houses.HouseRows[1], "Year").Text);
        });
    }

    [AvaloniaFact]
    public void Removing_a_house_in_the_form_removes_its_weddings()
    {
        WithTwoHouses((window, houses) =>
        {
            houses.AddWedding();
            Assert.Single(houses.WeddingRows);
            Button cross = Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(houses.HouseRows[0]).OfType<Button>().Single(button => ToolTip.GetTip(button) as string == "Remove this house");
            cross.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            Assert.Empty(houses.WeddingRows);
            Assert.Equal("2", Assert.Single(houses.HouseRows).Key);
        });
    }
}
