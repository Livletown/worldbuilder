// PartOfThePictureTests.cs
//
// WHAT: a click on an event or a wedding in the picture of "Generate people" opens the
// part of the window that holds its row.

using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Worldbuilder.Model.HouseTrees;
using Worldbuilder.Model.ThroneHistories;
using Worldbuilder.Presentation.Interface;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class PartOfThePictureTests
{
    private static string PartShown(GeneratePeopleWindow generator)
    {
        Dispatcher.UIThread.RunJobs();
        TabStrip names = generator.GetVisualDescendants().OfType<TabStrip>().First();
        return (string)((TabStripItem)names.SelectedItem!).Content!;
    }

    [AvaloniaFact]
    public void An_event_opens_the_part_of_the_events()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            GeneratePeopleWindowTests.Prepare(window);
            GeneratePeopleWindow generator = GeneratePeopleWindowTests.OpenThrone(window);
            ThroneMakerPart throne = (ThroneMakerPart)generator.Maker;
            throne.AddEvent(ThroneEventKind.Coup);
            GeneratorSteps.Generate(generator);
            Assert.Equal("Throne", PartShown(generator));
            throne.GoToEvent(throne.EventRows[0].Event);
            Assert.Equal("Events", PartShown(generator));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void A_wedding_opens_the_part_of_the_weddings()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            EditingSession session = window.Session!;
            HousePlan[] houses = { new HousePlan("1") { From = 1000 }, new HousePlan("2") { From = 1020 } };
            session.Generator.Houses = new HouseTreePlan(houses, new List<WeddingPlan> { new WeddingPlan("1", "2", 1100) }, 1200);
            _ = GeneratePeopleWindow.ShowAsync(window, session, GeneratorStart.Houses, new List<string>(), message => { });
            GeneratePeopleWindow generator = GeneratorSteps.Opened(window);
            HousesMakerPart maker = (HousesMakerPart)generator.Maker;
            Assert.Equal("Houses", PartShown(generator));
            maker.ShowWeddingRow(maker.PlanNow().Weddings[0]);
            Assert.Equal("Weddings", PartShown(generator));
        }
        finally
        {
            window.Close();
        }
    }
}
