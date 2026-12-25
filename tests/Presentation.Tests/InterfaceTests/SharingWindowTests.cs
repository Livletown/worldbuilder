// SharingWindowTests.cs
//
// WHAT: the main window's "Make states from a category", "Export
// characters and states" and "Import characters and states", with pretend
// files in memory: states made with a message and one undo step; an export
// holds the characters and states only (no provinces); an import adds them
// next to the map's own and brings the flag pictures; a map with nothing
// to export says so; the menu entries; and the small list window.

using System;
using System.Diagnostics;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Interface;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class SharingWindowTests
{
    private static readonly MapColour Gold = new MapColour(230, 180, 0);

    private static readonly byte[] Svg = System.Text.Encoding.UTF8.GetBytes("<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"3\" height=\"2\"/>");

    [AvaloniaFact]
    public void Make_states_turns_a_category_into_states_in_one_undo_step()
    {
        MainWindow window = OpenWindow(new PretendFiles());
        try
        {
            MapEditor editor = window.Session!.Editor;
            editor.Execute(new CreateAttributeCommand(AttributeDefinition.MakeCategory("at-owner", "Owner",
                new[] { new CategoryChoice("cc-1", "Runios", Gold), new CategoryChoice("cc-2", "Westmarch", Gold) })));
            Assert.True(window.MakeStates("at-owner", null));
            AttributeDefinition? states = Find(editor, AttributeKind.States);
            Assert.NotNull(states);
            Assert.Equal("Owner (states)", states!.Name);
            Assert.Equal(2, states.States.Count);
            Assert.Contains("Made 2 states", Message(window));

            editor.Undo();
            Assert.Null(Find(editor, AttributeKind.States));
            Assert.False(window.MakeStates("at-gone", null));
            Assert.Contains("No states were made", Message(window));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Export_then_import_adds_the_characters_and_states_beside_the_maps_own()
    {
        PretendFiles files = new PretendFiles();
        MainWindow window = OpenWindow(files);
        try
        {
            Assert.False(Wait(window.ExportSharedPartsAsync("/maps/people.map.json")));
            Assert.Contains("no characters and no states", Message(window));

            MapEditor editor = window.Session!.Editor;
            editor.Execute(new AddCharacterCommand(new Character("ch-robert", "Robert")));
            editor.Execute(new CreateAttributeCommand(AttributeDefinition.MakeStates("at-st", "States", new LinkKind[0],
                new[] { new PoliticalState("st-runios", "Runios", Gold, null, null) })));
            editor.Execute(new SetStateFlagCommand("st-runios", null, "flag-aaaaaaaaaaaa.svg"));
            window.Session.Flags.TryAdd("flag-aaaaaaaaaaaa.svg", Svg);
            Assert.True(Wait(window.ExportSharedPartsAsync("/maps/people.map.json")));
            Assert.Contains("Exported 1 characters and 1 states", Message(window));
            MapWithImage exported = files.Saved["/maps/people.map.json"];
            Assert.Empty(exported.Map.Provinces);
            Assert.Single(exported.PictureBytes);

            // A new map imports them (the pretend files keep the IDs; the real ones give new IDs).
            window.StartEmptyMap();
            MapWithImage? shared = WaitFor(window.ReadForImportAsync("/maps/people.map.json"));
            Assert.NotNull(shared);
            Assert.True(window.ImportSharedParts(shared!, null));
            Assert.Equal("Robert", window.Session!.Editor.Characters.Find("ch-robert")!.Name);
            Assert.NotNull(window.Session.Editor.Timed.Starting.Find("at-st"));
            Assert.NotNull(window.Session.Flags.Find("flag-aaaaaaaaaaaa.svg"));
            Assert.Contains("Imported 1 characters and 1 states", Message(window));

            // A missing file says so.
            Assert.Null(WaitFor(window.ReadForImportAsync("/maps/none.map.json")));
            Assert.Contains("could not be read", Message(window));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void The_menu_entries_are_there_and_the_list_window_starts_on_the_first_entry()
    {
        MainWindow window = OpenWindow(new PretendFiles());
        try
        {
            Assert.True(window.FindControl<MenuItem>("MakeStatesMenuItem")!.IsEnabled);
            Assert.True(window.FindControl<MenuItem>("ExportSharedMenuItem")!.IsEnabled);
            Assert.True(window.FindControl<MenuItem>("ImportSharedMenuItem")!.IsEnabled);
            PickOneDialog dialog = new PickOneDialog("Make states", "Which category?", new[] { "Owner", "Culture" }, "Next");
            Assert.Equal(2, dialog.List.ItemCount);
            Assert.Equal(0, dialog.List.SelectedIndex);
        }
        finally
        {
            window.Close();
        }
    }

    private static AttributeDefinition? Find(MapEditor editor, AttributeKind kind)
    {
        foreach (AttributeDefinition attribute in editor.Timed.Starting.Attributes)
        {
            if (attribute.Kind == kind)
            {
                return attribute;
            }
        }

        return null;
    }

    private static string Message(MainWindow window)
    {
        return window.FindControl<TextBlock>("MessageText")!.Text ?? "";
    }

    private static MainWindow OpenWindow(PretendFiles files)
    {
        MainWindow window = new MainWindow(files, null);
        window.AskToSaveChanges = name => Task.FromResult(UnsavedChoice.DontSave); // closing at the end
        window.Show();
        Wait(window.DemoMapShown);
        window.StartEmptyMap();
        return window;
    }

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

    private static T WaitFor<T>(Task<T> task)
    {
        Wait((Task)task);
        return task.Result;
    }
}
