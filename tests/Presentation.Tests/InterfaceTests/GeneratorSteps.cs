// GeneratorSteps.cs
//
// WHAT: what the tests of the Generate people window share: finding the window,
// waiting for its work, which is done beside the app (in Task.Run), and reaching the maker shown.

using System;
using System.Linq;
using System.Threading;
using Avalonia.Threading;
using Worldbuilder.Presentation.Interface;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

internal static class GeneratorSteps
{
    // The generator opened beside the map, once its first people are made.
    public static GeneratePeopleWindow Opened(MainWindow window)
    {
        Dispatcher.UIThread.RunJobs();
        GeneratePeopleWindow generator = window.OwnedWindows.OfType<GeneratePeopleWindow>().Single();
        Wait(generator);
        return generator;
    }

    // Does at once what waits for the user to pause, then waits for the people.
    public static void Wait(GeneratePeopleWindow generator)
    {
        Dispatcher.UIThread.RunJobs();
        generator.RefreshNow();
        DateTime end = DateTime.UtcNow.AddSeconds(60);
        while (!generator.Work.IsCompleted && DateTime.UtcNow < end)
        {
            Thread.Sleep(5);
            Dispatcher.UIThread.RunJobs();
        }

        Assert.True(generator.Work.IsCompletedSuccessfully);
        Dispatcher.UIThread.RunJobs();
    }

    // Presses a button of the generator, then waits for the people.
    public static void Press(GeneratePeopleWindow generator, string buttonText)
    {
        CharactersWindowTests.Press(generator, buttonText);
        Wait(generator);
    }

    // The people of the seed in the box; returns the problem said, or "".
    public static string Generate(GeneratePeopleWindow generator)
    {
        string problem = generator.GenerateFromSeedBox();
        Wait(generator);
        return problem;
    }

    // The maker of families shown.
    public static FamiliesMakerPart Families(GeneratePeopleWindow generator)
    {
        return Assert.IsType<FamiliesMakerPart>(generator.Maker);
    }
}
