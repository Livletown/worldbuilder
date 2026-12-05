// SeveralBackgroundsTests.cs
//
// WHAT: several background images, one shown at a time (format 1.8, the
// project owner's choice): "Add image" keeps the image shown before, "Next
// image" goes round them, "Remove" shows the next kept one, and every image
// travels with the map when it is saved and opened again.
//
// WHY: the images' bytes are kept by the window, their names and places by
// the editor; both lists must stay in the same order.

using System;
using System.Diagnostics;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Interface;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class SeveralBackgroundsTests
{
    // Two real 1 x 1 pixel PNG images (different colours, so different bytes).
    private static readonly byte[] RedPng = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR4nGP4z8DwHwAFAAH/iZk9HQAAAABJRU5ErkJggg==");

    private static readonly byte[] BluePng = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==");

    [AvaloniaFact]
    public void Added_images_are_kept_switched_saved_and_removed_one_by_one()
    {
        PretendFiles files = new PretendFiles();
        MainWindow window = new MainWindow(files, null);
        window.AskToSaveChanges = name => Task.FromResult(UnsavedChoice.DontSave);
        window.Show();
        try
        {
            Wait(window.DemoMapShown);
            window.StartEmptyMap();
            MapEditor editor() => window.Session!.Editor;

            Assert.True(window.AddBackgroundImage("relief.png", RedPng));
            Assert.True(window.AddBackgroundImage("political.png", BluePng));
            Assert.Equal(2, window.BackgroundImageCount);
            Assert.Equal("political.png", editor().Background!.FileName);
            Assert.Equal("relief.png", editor().OtherBackgrounds[0].FileName);

            Assert.True(window.ShowNextBackgroundImage());
            Assert.Equal("relief.png", editor().Background!.FileName);
            Assert.Equal("political.png", editor().OtherBackgrounds[0].FileName);

            Assert.True(Wait(window.SaveToFileAsync("/maps/two.map.json")));
            MapWithImage saved = files.Saved["/maps/two.map.json"];
            Assert.Equal(RedPng, saved.ImageBytes);
            Assert.Equal(BluePng, saved.OtherImageBytes[0]);

            window.StartEmptyMap();
            Assert.True(Wait(window.OpenFileAsync("/maps/two.map.json")));
            Assert.Equal(2, window.BackgroundImageCount);
            Assert.True(window.ShowNextBackgroundImage());
            Assert.True(Wait(window.SaveToFileAsync("/maps/two.map.json")));
            Assert.Equal(BluePng, files.Saved["/maps/two.map.json"].ImageBytes);

            window.FindControl<Button>("RemoveImageButton")!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.Equal(1, window.BackgroundImageCount);
            Assert.Equal("relief.png", editor().Background!.FileName);
            Assert.False(window.ShowNextBackgroundImage());
        }
        finally
        {
            window.Close();
        }
    }

    // Runs the window's jobs until a task ends (the headless window has no
    // running event loop of its own).
    private static void Wait(Task task)
    {
        Stopwatch watch = Stopwatch.StartNew();
        while (!task.IsCompleted && watch.Elapsed.TotalSeconds < 60)
        {
            Dispatcher.UIThread.RunJobs();
        }

        task.GetAwaiter().GetResult();
    }

    private static bool Wait(Task<bool> task)
    {
        Wait((Task)task);
        return task.Result;
    }
}
