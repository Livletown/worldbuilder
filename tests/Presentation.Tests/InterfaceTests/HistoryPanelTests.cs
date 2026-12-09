// HistoryPanelTests.cs
//
// WHAT: the history panel under the map in the real main window (0.46.0):
// hidden at start, shown by F4 (or the View menu and the button) at half
// of the height, hidden by "×"; typing there never picks a map mode; the
// typing goes into the map as ONE undo step when the map is clicked,
// another date is shown or the map is saved; bold with Ctrl+B and the B
// button; "- " makes a bullet and Enter continues it; Ctrl+Z in the text
// undoes typing, not the map; "All dates" lists every date's text and a
// click on a date shows the map at it. A picture is saved for people
// (artifacts/visual-tests/history-panel.png).

using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.VisualTree;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Worldbuilder.Model.Chronicle;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Rendering;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class HistoryPanelTests
{
    private static MainWindow OpenWindow(PretendFiles files)
    {
        MainWindow window = new MainWindow(files, null);
        window.AskToSaveChanges = name => Task.FromResult(UnsavedChoice.DontSave);  // closing at the end
        window.Show();
        GroupPanelTests.WaitForDemoMap(window);
        window.StartEmptyMap();
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    // Puts the cursor in the history text, ready to type.
    private static HistoryPanel FocusText(MainWindow window)
    {
        HistoryPanel panel = window.FindControl<HistoryPanel>("HistoryPane")!;
        Dispatcher.UIThread.RunJobs();  // the panel is laid out first: a control not laid out yet cannot take the focus
        bool done = panel.Box.Editor.TextArea.Focus();
        Dispatcher.UIThread.RunJobs();
        Assert.True(done);
        return panel;
    }

    [AvaloniaFact]
    public void The_panel_starts_hidden_and_F4_shows_it_at_half_of_the_height()
    {
        MainWindow window = OpenWindow(new PretendFiles());
        try
        {
            Assert.False(window.HistoryPanelShown);
            window.KeyPressQwerty(PhysicalKey.F4, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.True(window.HistoryPanelShown);
            Assert.True(window.FindControl<CheckBox>("HistoryPanelMenuCheck")!.IsChecked);
            MapView map = window.FindControl<MapView>("MapArea")!;
            HistoryPanel panel = window.FindControl<HistoryPanel>("HistoryPane")!;
            Assert.InRange(panel.Bounds.Height / map.Bounds.Height, 0.9, 1.1);  // fifty-fifty (the splitter is 5 pixels)

            window.ShowHistoryPanel(false);
            Assert.False(panel.IsVisible);
            Assert.False(window.FindControl<ToggleButton>("HistoryPanelButton")!.IsChecked);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Typing_becomes_one_map_step_when_the_map_is_clicked()
    {
        MainWindow window = OpenWindow(new PretendFiles());
        try
        {
            MapEditor editor = window.Session!.Editor;
            window.ShowHistoryPanel(true);
            HistoryPanel panel = FocusText(window);
            string? modeBefore = window.ShownModeKey;
            window.KeyTextInput("The year 1066");
            window.KeyPressQwerty(PhysicalKey.Digit1, RawInputModifiers.None);  // typing: never a map mode key
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("The year 1066", panel.Box.Current.Text);
            Assert.Equal(modeBefore, window.ShownModeKey);
            Assert.Equal(0, editor.Notes.Count);  // not yet in the map

            // Ctrl+Z in the text takes back typing, not a map change.
            int steps = editor.History.UndoCount;
            window.KeyPressQwerty(PhysicalKey.Z, RawInputModifiers.Control);
            Assert.Equal("", panel.Box.Current.Text);
            Assert.Equal(steps, editor.History.UndoCount);
            window.KeyPressQwerty(PhysicalKey.Y, RawInputModifiers.Control);
            Assert.Equal("The year 1066", panel.Box.Current.Text);

            window.FindControl<MapView>("MapArea")!.Focus();  // the author clicks the map
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("The year 1066", editor.Notes.Find(HistoryNotes.BeforeFirstDate).Text);
            Assert.Equal(steps + 1, editor.History.UndoCount);

            // The map's Ctrl+Z takes the text back, and the panel shows it.
            editor.Undo();
            Assert.Equal("", panel.Box.Current.Text);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void A_map_undo_from_elsewhere_never_loses_the_typing()
    {
        MainWindow window = OpenWindow(new PretendFiles());
        try
        {
            MapEditor editor = window.Session!.Editor;
            window.ShowHistoryPanel(true);
            HistoryPanel panel = FocusText(window);
            window.KeyTextInput("Not lost");
            Dispatcher.UIThread.RunJobs();

            // Ctrl+Z in another window undoes the map while the cursor is still in the text:
            // the typing goes in first, and is the step taken back; Redo brings it again.
            Assert.Equal("Write history", editor.Undo());
            Assert.Equal("", panel.Box.Current.Text);
            Assert.Equal("Write history", editor.Redo());
            Assert.Equal("Not lost", panel.Box.Current.Text);
            Assert.Equal("Not lost", editor.Notes.Find(HistoryNotes.BeforeFirstDate).Text);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Windows_line_ends_and_AltGr_letters_are_plain_typing()
    {
        MainWindow window = OpenWindow(new PretendFiles());
        try
        {
            window.ShowHistoryPanel(true);
            HistoryPanel panel = FocusText(window);
            panel.Box.Editor.Document.Insert(0, "• one\r\n• two\rthree");  // as a paste from Windows
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("• one\n• two\nthree", panel.Box.Editor.Document.Text);
            Assert.Equal(panel.Box.Editor.Document.Text, panel.Box.Current.Text);

            // Enter types "\n" alone; AltGr (Ctrl+Alt) is never a shortcut of the text.
            panel.Box.Editor.CaretOffset = 5;
            Assert.True(panel.Box.HandleKey(Key.Enter, KeyModifiers.None));
            Assert.Equal("• one\n• \n• two\nthree", panel.Box.Current.Text);
            Assert.False(panel.Box.HandleKey(Key.Z, KeyModifiers.Control | KeyModifiers.Alt));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Bold_and_automatic_bullets_work_as_in_a_word_processor()
    {
        MainWindow window = OpenWindow(new PretendFiles());
        try
        {
            window.ShowHistoryPanel(true);
            HistoryPanel panel = FocusText(window);
            window.KeyTextInput("War ");
            window.KeyPressQwerty(PhysicalKey.B, RawInputModifiers.Control);  // bold for what comes next
            Assert.Equal(TextStyle.Bold, panel.ButtonsShown);
            window.KeyTextInput("begins");
            window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            window.KeyPressQwerty(PhysicalKey.B, RawInputModifiers.Control);  // bold off again
            window.KeyTextInput("- ");
            window.KeyTextInput("Riots");
            window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            window.KeyTextInput("Fires");
            Dispatcher.UIThread.RunJobs();

            RichText text = panel.Box.Current;
            Assert.Equal("War begins\n• Riots\n• Fires", text.Text.Replace("\r", ""));
            Assert.Equal(TextStyle.Bold, text.StyleAt(4));
            Assert.Equal(TextStyle.None, text.StyleAt(text.Text.Length - 1));

            // The B button on a selection: "War" becomes bold too.
            panel.Box.Editor.Select(0, 3);
            panel.Box.ToggleStyle(TextStyle.Bold);
            Assert.True(RichTextEditing.HasStyleEverywhere(panel.Box.Current, 0, 3, TextStyle.Bold));

            // A picture for people (artifacts/visual-tests/history-panel.png).
            window.Width = 1280;
            window.Height = 800;
            Dispatcher.UIThread.RunJobs();
            RenderingTests.MapImages.Save(window.CaptureRenderedFrame()!, "history-panel.png");
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Each_date_has_its_own_text_and_saving_takes_the_typing()
    {
        PretendFiles files = new PretendFiles();
        MainWindow window = OpenWindow(files);
        try
        {
            MapEditor editor = window.Session!.Editor;
            Assert.True(window.AddDate("Year 1066", 1066).WasDone);
            string date1066 = editor.ShownDateId!;
            window.ShowHistoryPanel(true);
            HistoryPanel panel = FocusText(window);
            window.KeyTextInput("The Crossing.");

            // Showing another date hands the typing to its own date first.
            Assert.True(window.AddDate("Year 1100", 1100).WasDone);
            Assert.Equal("The Crossing.", editor.Notes.Find(date1066).Text);
            Assert.Equal("", panel.Box.Current.Text);
            FocusText(window);
            window.KeyTextInput("Peace.");
            Dispatcher.UIThread.RunJobs();

            // Saving takes the typing still in the box.
            Assert.True(window.SaveToFileAsync("/maps/history.map.json").GetAwaiter().GetResult());
            Assert.Equal("Peace.", files.Saved["/maps/history.map.json"].Map.Notes.Find(editor.ShownDateId!).Text);

            // "All dates": every date in order, the shown one marked; a click shows the map at a date.
            panel.ShowsAllDates = true;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new[] { HistoryPanel.BeforeFirstDateName, "Year 1066", "Year 1100" }, panel.Chronicle.Headings.ToArray());
            Button year1066 = panel.Chronicle.GetVisualDescendants().OfType<Button>().First(b => (b.Content as TextBlock)?.Text == "Year 1066");
            year1066.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            Assert.Equal(date1066, editor.ShownDateId);
        }
        finally
        {
            window.Close();
        }
    }
}
