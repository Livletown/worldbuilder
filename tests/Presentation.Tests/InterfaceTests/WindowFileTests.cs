// WindowFileTests.cs
//
// WHAT: the main window's file rules (step 6), with pretend files in memory:
// open, save, "unsaved changes" in the title and the question before
// dropping them, autosave only when needed, recovery after a crash, and the
// background image travelling with the map.

using System;
using System.Diagnostics;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using FantasyMap.Model.Geometry;
using FantasyMap.Model.MapDocument;
using FantasyMap.Presentation.Interface;
using Xunit;

namespace FantasyMap.Presentation.Tests.InterfaceTests;

public sealed class WindowFileTests
{
    // A real 1 x 1 pixel PNG image.
    private static readonly byte[] TinyPng = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==");

    private static readonly Position[] Square =
    {
        new Position(400, 300), new Position(1200, 300), new Position(1200, 700), new Position(400, 700), new Position(400, 300),
    };

    [AvaloniaFact]
    public void Saving_clears_the_unsaved_mark_and_opening_gives_the_map_back()
    {
        PretendFiles files = new PretendFiles();
        MainWindow window = OpenWindow(files);
        try
        {
            Assert.False(window.HasUnsavedChanges);
            Draw(window);
            Assert.True(window.HasUnsavedChanges);
            Assert.StartsWith("* Untitled map", window.Title);

            Assert.True(Wait(window.SaveToFileAsync("/maps/Europe.map.json")));
            Assert.False(window.HasUnsavedChanges);
            Assert.Equal("Europe.map.json - Worldbuilder", window.Title);
            Assert.Single(files.Saved["/maps/Europe.map.json"].Map.Provinces);

            window.StartEmptyMap();
            Assert.True(Wait(window.OpenFileAsync("/maps/Europe.map.json")));
            Assert.Equal(1, window.Session!.Editor.Map.ProvinceCount);
            Assert.Equal("/maps/Europe.map.json", window.CurrentPath);
            Assert.False(window.HasUnsavedChanges);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void A_failed_save_or_open_keeps_the_map_and_says_why()
    {
        PretendFiles files = new PretendFiles { DiskFull = true };
        MainWindow window = OpenWindow(files);
        try
        {
            Draw(window);
            Assert.False(Wait(window.SaveToFileAsync("/maps/a.map.json")));
            Assert.True(window.HasUnsavedChanges);
            Assert.Contains("disk is full", window.FindControl<TextBlock>("MessageText")!.Text);

            Assert.False(Wait(window.OpenFileAsync("/maps/none.map.json")));
            Assert.Equal(1, window.Session!.Editor.Map.ProvinceCount);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Unsaved_changes_are_never_dropped_without_asking()
    {
        PretendFiles files = new PretendFiles();
        MainWindow window = OpenWindow(files);
        try
        {
            int questions = 0;
            UnsavedChoice answer = UnsavedChoice.Cancel;
            window.AskToSaveChanges = name =>
            {
                questions++;
                return Task.FromResult(answer);
            };

            Assert.True(Wait(window.ConfirmDropChangesAsync())); // nothing unsaved: no question
            Assert.Equal(0, questions);

            Draw(window);
            Assert.False(Wait(window.ConfirmDropChangesAsync()));
            answer = UnsavedChoice.DontSave;
            Assert.True(Wait(window.ConfirmDropChangesAsync()));
            Assert.Empty(files.Saved);

            Assert.True(Wait(window.SaveToFileAsync("/maps/a.map.json")));
            Draw(window, offset: 1000);
            answer = UnsavedChoice.Save;
            Assert.True(Wait(window.ConfirmDropChangesAsync()));
            Assert.Equal(2, files.Saved["/maps/a.map.json"].Map.Provinces.Count);
            Assert.Equal(3, questions);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Autosave_runs_only_when_something_changed_since_the_last_save_or_autosave()
    {
        PretendFiles files = new PretendFiles();
        MainWindow window = OpenWindow(files);
        try
        {
            window.AutosaveNow();
            Assert.Empty(files.Autosaves); // new map, unchanged

            Draw(window);
            window.AutosaveNow();
            window.AutosaveNow(); // nothing new since the first
            Wait(window.AutosaveFinished);
            Assert.Single(files.Autosaves);

            int forgottenBefore = files.Forgotten;
            Assert.True(Wait(window.SaveToFileAsync("/maps/a.map.json")));
            Wait(window.AutosaveFinished);
            Assert.Equal(forgottenBefore + 1, files.Forgotten); // the copy is no longer needed
            window.AutosaveNow();
            Wait(window.AutosaveFinished);
            Assert.Single(files.Autosaves);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void A_crashed_map_is_recovered_as_unsaved_then_its_old_copy_deleted()
    {
        PretendFiles files = new PretendFiles();
        MainWindow window = OpenWindow(files);
        try
        {
            MapEditor crashed = new MapEditor();
            crashed.Execute(new DrawLineCommand(Square, 1));
            RecoverableMap left = new RecoverableMap("id1", "/maps/Europe.map.json", DateTime.Now);
            files.LeftOver.Add(left);
            files.LeftOverContent["id1"] = new MapWithImage(crashed.ToDocument(), null);

            window.AskToRecover = map => Task.FromResult<bool?>(null); // dialog closed
            Wait(window.OfferRecoveryAsync());
            Assert.Single(files.LeftOver); // kept for next time

            window.AskToRecover = map => Task.FromResult<bool?>(true);
            Wait(window.OfferRecoveryAsync());
            Assert.Equal(1, window.Session!.Editor.Map.ProvinceCount);
            Assert.True(window.HasUnsavedChanges);
            Assert.Equal("/maps/Europe.map.json", window.CurrentPath);
            Assert.Single(files.Autosaves); // its own copy first...
            Assert.Empty(files.LeftOver);   // ...then the old one goes
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void The_background_image_is_part_of_the_map_and_saved_with_it()
    {
        PretendFiles files = new PretendFiles();
        MainWindow window = OpenWindow(files);
        try
        {
            Assert.True(window.SetBackgroundImage("old map.png", TinyPng));
            Assert.True(window.HasUnsavedChanges);
            Assert.Equal("old map.png", window.Session!.Editor.Background!.FileName);
            Assert.False(window.SetBackgroundImage("bad.png", new byte[] { 1, 2, 3 }));

            Assert.True(Wait(window.SaveToFileAsync("/maps/b.map.json")));
            MapWithImage saved = files.Saved["/maps/b.map.json"];
            Assert.Equal(TinyPng, saved.ImageBytes);

            window.StartEmptyMap();
            Assert.Null(window.FindControl<Rendering.MapView>("MapArea")!.Painter.BackgroundImage);
            Assert.True(Wait(window.OpenFileAsync("/maps/b.map.json")));
            Assert.NotNull(window.FindControl<Rendering.MapView>("MapArea")!.Painter.BackgroundImage);

            // The image file was lost: the map still opens, and says so.
            files.Saved["/maps/c.map.json"] = new MapWithImage(saved.Map, null);
            Assert.True(Wait(window.OpenFileAsync("/maps/c.map.json")));
            Assert.Contains("was not found", window.FindControl<TextBlock>("MessageText")!.Text);
        }
        finally
        {
            window.Close();
        }
    }

    // Opens the window with pretend files, waits for the demo map, then
    // starts an empty map (so province counts are small).
    private static MainWindow OpenWindow(PretendFiles files)
    {
        MainWindow window = new MainWindow(files, null);
        window.AskToSaveChanges = name => Task.FromResult(UnsavedChoice.DontSave); // closing at the end
        window.Show();
        Wait(window.DemoMapShown);
        window.StartEmptyMap();
        return window;
    }

    // Draws a closed square (one new province), moved right by offset.
    private static void Draw(MainWindow window, double offset = 0)
    {
        Position[] shape = new Position[Square.Length];
        for (int i = 0; i < Square.Length; i++)
        {
            shape[i] = new Position(Square[i].X + offset, Square[i].Y);
        }

        CommandResult result = window.Session!.Editor.Execute(new DrawLineCommand(shape, 1));
        Assert.True(result.WasDone, result.RefusalReason);
        Dispatcher.UIThread.RunJobs();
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
