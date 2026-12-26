// DateListTests.cs
//
// WHAT: history dates in the real main window (step 9): adding dates fills
// the date list in order and shows the new date; a value set at a date
// colours the map from that date on and not before; Previous/Next and the
// Page Up/Page Down keys step through the dates; the province's history
// is listed; the typed-date rules (DateDraft) and history lines.
//
// WHY: the project owner's choice (decision card, 5 December 2026): a date
// list with previous/next buttons and keys. This checks the whole chain:
// list -> editor -> map mode -> pixels.

using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Time;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Rendering;
using Worldbuilder.Presentation.Tests.RenderingTests;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class DateListTests
{
    [AvaloniaFact]
    public void A_value_set_at_a_date_colours_the_map_from_that_date_on()
    {
        MainWindow window = AttributePanelTests.OpenWithOneSelectedProvince();
        try
        {
            AttributePanel panel = window.FindControl<AttributePanel>("AttributeSidePanel")!;
            MapView view = window.FindControl<MapView>("MapArea")!;
            AttributeDraft draft = new AttributeDraft { Name = "Owner" };
            ChoiceDraft ash = draft.AddChoice();
            ash.Name = "Realm of Ash";
            ash.ColourText = "#c81e1e";
            Assert.True(panel.CreateAttribute(draft)!.WasDone);

            // Dates added out of order are listed in order; the new one is shown.
            Assert.True(window.AddDate("Year 1204", 1204).WasDone);
            Assert.True(window.AddDate("Year 1066", 1066).WasDone);
            Assert.False(window.AddDate("Also 1066", 1066).WasDone);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new[] { DateDraft.StartingName, "Year 1066  (1066)", "Year 1204  (1204)" }, window.DateNames);
            ComboBox dates = window.FindControl<ComboBox>("DateBox")!;
            Assert.Equal(1, dates.SelectedIndex);
            Assert.Contains("from Year 1066 on", window.FindControl<TextBlock>("DateHint")!.Text);

            // Owner from 1066: the province is red at 1066 and 1204, grey before.
            Assert.True(panel.SetValueForSelection(draft.Id, AttributeValue.FromChoice(ash.Id))!.WasDone);
            Dispatcher.UIThread.RunJobs();
            Color red = Color.FromRgb(0xC8, 0x1E, 0x1E);
            Assert.True(MapImages.Near(red, AttributePanelTests.PixelAtCentre(window, view)));

            window.KeyPressQwerty(PhysicalKey.PageDown, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(2, dates.SelectedIndex);
            Assert.True(MapImages.Near(red, AttributePanelTests.PixelAtCentre(window, view)));

            window.ShowPreviousDate();
            window.ShowPreviousDate();
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(0, dates.SelectedIndex);
            Assert.Null(window.Session!.Editor.ShownDateId);
            Assert.True(MapImages.Near(view.Painter.NoValueColour!.Value, AttributePanelTests.PixelAtCentre(window, view)));

            // Picking a date in the list shows it.
            dates.SelectedIndex = 1;
            Dispatcher.UIThread.RunJobs();
            Assert.NotNull(window.Session.Editor.ShownDateId);
            Assert.True(MapImages.Near(red, AttributePanelTests.PixelAtCentre(window, view)));

            // The province's history is listed in the panel.
            List<string> lines = HistoryLines.For(window.Session.Editor.Timed, window.Session.Selection.Selected[0]);
            Assert.Equal(new[] { "Owner, from Year 1066  (1066): Realm of Ash" }, lines);
        }
        finally
        {
            window.Close();
        }
    }

    [Fact]
    public void Typed_dates_need_a_label_and_a_number_with_a_point_or_a_comma()
    {
        Assert.Null(DateDraft.Check("Year 1066", " 1066,5 ", out double order));
        Assert.Equal(1066.5, order);
        Assert.Null(DateDraft.Check("Before the Kings", "-250", out order));
        Assert.Equal(-250, order);
        Assert.NotNull(DateDraft.Check("  ", "1066", out _));
        Assert.NotNull(DateDraft.Check("Year 1066", "soon", out _));
        Assert.NotNull(DateDraft.Check("Year 1066", "", out _));
        Assert.NotNull(DateDraft.Check("Year 1066", "1,066", out _)); // unclear: refused, not read as 1.066
        Assert.Equal("Year 1066  (1066.5)", DateDraft.Describe(new HistoryDate("dt-1", "Year 1066", 1066.5)));
    }

    [Fact]
    public void History_lines_show_no_value_changes_too()
    {
        AttributeDefinition notes = AttributeDefinition.MakeText("at-notes", "Notes");
        AttributeBook starting = AttributeBook.Empty.WithNewAttribute(notes);
        Timeline timeline = Timeline.From(new[] { new HistoryDate("dt-2", "Two", 2), new HistoryDate("dt-1", "One", 1) });
        ChangeLog log = ChangeLog.Empty
            .WithChange("at-notes", "pv-1", new ValueChange("dt-2", null))
            .WithChange("at-notes", "pv-1", new ValueChange("dt-1", AttributeValue.FromText("A fort is built.")));

        List<string> lines = HistoryLines.For(new TimedAttributes(starting, timeline, log), "pv-1");

        Assert.Equal(new[] { "Notes, from One  (1): A fort is built.", "Notes, from Two  (2): (none)" }, lines);
    }
}
