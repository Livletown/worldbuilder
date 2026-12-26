// SpanWindowTests.cs
//
// WHAT: "Set a value over dates" in the real main window (step 10): a
// province given to a realm from one date until another is coloured by
// that realm only inside the span; one undo takes it back; the window
// offers sensible first choices and says what will happen; the rules
// behind the window (SpanDraft) work without any window.
//
// WHY: the design document's test for step 10 is a scenario with several
// periods; this builds one (no owner, Realm of Ash from 1066 until 1204,
// back to no owner) and checks the whole chain: panel -> editor -> pixels.

using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Time;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Rendering;
using Worldbuilder.Presentation.Tests.RenderingTests;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class SpanWindowTests
{
    private static readonly Color Red = Color.FromRgb(0xC8, 0x1E, 0x1E);

    [AvaloniaFact]
    public void A_value_set_over_dates_colours_the_map_only_inside_the_span()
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
            Assert.True(window.AddDate("Year 1000", 1000).WasDone);
            Assert.True(window.AddDate("Year 1066", 1066).WasDone);
            Assert.True(window.AddDate("Year 1204", 1204).WasDone);
            Timeline timeline = window.Session!.Editor.Timed.Timeline;
            string date1000 = timeline.Dates[0].Id;
            string date1066 = timeline.Dates[1].Id;
            string date1204 = timeline.Dates[2].Id;

            Assert.True(panel.SetValueOverSpanForSelection(draft.Id, AttributeValue.FromChoice(ash.Id), date1066, date1204)!.WasDone);

            // Three periods: no owner, Realm of Ash, no owner again.
            Assert.True(MapImages.Near(view.Painter.NoValueColour!.Value, ColourAt(window, view, date1000)));
            Assert.True(MapImages.Near(Red, ColourAt(window, view, date1066)));
            Assert.True(MapImages.Near(view.Painter.NoValueColour!.Value, ColourAt(window, view, date1204)));

            // One undo takes the whole span back.
            window.Session.Undo();
            Assert.True(MapImages.Near(view.Painter.NoValueColour!.Value, ColourAt(window, view, date1066)));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void The_window_offers_the_date_shown_and_the_next_date_and_says_what_will_happen()
    {
        AttributeDefinition owner = AttributeDefinition.MakeCategory("at-owner", "Owner", new[]
        {
            new CategoryChoice("ch-ash", "Realm of Ash", new MapColour(200, 30, 30)),
        });
        AttributeBook starting = AttributeBook.Empty.WithNewAttribute(owner);
        Timeline timeline = Timeline.From(new[]
        {
            new HistoryDate("dt-1000", "Year 1000", 1000),
            new HistoryDate("dt-1066", "Year 1066", 1066),
            new HistoryDate("dt-1204", "Year 1204", 1204),
        });
        TimedAttributes history = new TimedAttributes(starting, timeline, ChangeLog.Empty);

        SpanDialog dialog = new SpanDialog(history, new List<string> { "pv-1", "pv-2" }, "dt-1066");

        SpanDialogResult? chosen = dialog.ChoiceNow();
        Assert.NotNull(chosen);
        Assert.Equal("at-owner", chosen.AttributeId);
        Assert.Equal(AttributeValue.FromChoice("ch-ash"), chosen.Value);
        Assert.Equal("dt-1066", chosen.FromDateId);
        Assert.Equal("dt-1204", chosen.UntilDateId);
        Assert.StartsWith("2 provinces get Realm of Ash from Year 1066 (1066) until Year 1204 (1204).", dialog.SummaryShown);

        // From the last date, the only end offered is "no end".
        SpanDialog fromLast = new SpanDialog(history, new List<string> { "pv-1" }, "dt-1204");
        Assert.Null(fromLast.ChoiceNow()!.UntilDateId);
        Assert.EndsWith("on, with no end.", fromLast.SummaryShown);
    }

    [Fact]
    public void The_rules_behind_the_window_work_without_it()
    {
        AttributeDefinition owner = AttributeDefinition.MakeCategory("at-owner", "Owner", new[]
        {
            new CategoryChoice("ch-ash", "Realm of Ash", new MapColour(200, 30, 30)),
        });
        AttributeDefinition population = AttributeDefinition.MakeNumber("at-pop", "Population",
            new NumberScale(0, 100, new MapColour(0, 0, 0), new MapColour(200, 100, 0)));
        AttributeDefinition geography = AttributeDefinition.MakeGroups("at-geo", "Geography",
            new[] { new GroupLevel("lv-area", "Area") }, new ProvinceGroup[0]);
        AttributeBook book = AttributeBook.Empty.WithNewAttribute(owner).WithNewAttribute(population).WithNewAttribute(geography);

        // Group families are not offered.
        List<AttributeDefinition> offered = SpanDraft.Attributes(book);
        Assert.Equal(2, offered.Count);
        Assert.True(ValueChoices.IsPicked(owner));
        Assert.False(ValueChoices.IsPicked(population));
        Assert.Equal(new[] { "(none)", "Realm of Ash" }, NamesOf(ValueChoices.PickedValues(owner)));

        // Typed values: a number, an empty box (no value), a wrong number.
        Assert.Null(ValueChoices.ReadTyped(population, "12", out AttributeValue? value));
        Assert.Equal(AttributeValue.FromNumber(12), value);
        Assert.Null(ValueChoices.ReadTyped(population, " ", out value));
        Assert.Null(value);
        Assert.NotNull(ValueChoices.ReadTyped(population, "many", out _));

        // End dates come after the first date; the sentence counts what is replaced.
        Timeline timeline = Timeline.From(new[]
        {
            new HistoryDate("dt-1", "One", 1), new HistoryDate("dt-2", "Two", 2), new HistoryDate("dt-3", "Three", 3),
        });
        Assert.Equal(new[] { "dt-2", "dt-3" }, IdsOf(SpanDraft.EndDates(timeline, "dt-1")));
        Assert.Empty(SpanDraft.EndDates(timeline, "dt-3"));
        ChangeLog log = ChangeLog.Empty.WithChange("at-owner", "pv-1", new ValueChange("dt-2", null));
        TimedAttributes history = new TimedAttributes(book, timeline, log);
        string sentence = SpanDraft.Summary(history, owner, new[] { "pv-1" }, AttributeValue.FromChoice("ch-ash"), "dt-1", null);
        Assert.Equal("1 province gets Realm of Ash from One (1) on, with no end. 1 planned change from then on will be overwritten.", sentence);
    }

    // Shows a date and reads the colour at the centre of the map.
    private static Color ColourAt(MainWindow window, MapView view, string dateId)
    {
        window.Session!.Editor.ShowDate(dateId);
        Dispatcher.UIThread.RunJobs();
        return AttributePanelTests.PixelAtCentre(window, view);
    }

    private static List<string> NamesOf(List<KeyValuePair<string, AttributeValue?>> entries)
    {
        List<string> names = new List<string>();
        foreach (KeyValuePair<string, AttributeValue?> entry in entries)
        {
            names.Add(entry.Key);
        }

        return names;
    }

    private static List<string> IdsOf(List<HistoryDate> dates)
    {
        List<string> ids = new List<string>();
        foreach (HistoryDate date in dates)
        {
            ids.Add(date.Id);
        }

        return ids;
    }
}
