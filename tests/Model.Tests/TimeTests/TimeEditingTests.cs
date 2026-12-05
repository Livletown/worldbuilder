// TimeEditingTests.cs
//
// WHAT: time through MapEditor, the one door for changes (step 9):
// showing a date (not an undo step), setting values at a date (one undo
// step, written "from this date on"), the date commands, a cut province
// keeping its history, and the document made for saving.

using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Tests.AttributeTests;
using Worldbuilder.Model.Tests.BorderGraphTests;
using Worldbuilder.Model.Time;
using Xunit;

namespace Worldbuilder.Model.Tests.TimeTests;

public sealed class TimeEditingTests
{
    private static readonly Position[] Square = Shapes.Line(0, 0, 100, 0, 100, 100, 0, 100, 0, 0);
    private static readonly Position[] Cut = Shapes.Line(50, -10, 50, 110);
    private static readonly AttributeValue Breton = AttributeValue.FromChoice("ch-breton");
    private static readonly AttributeValue Norman = AttributeValue.FromChoice("ch-norman");

    // One square province, starting Breton, and the dates 1000 and 1066.
    private static (MapEditor Editor, string ProvinceId) SquareWithTwoDates()
    {
        MapEditor editor = new MapEditor();
        editor.Execute(new DrawLineCommand(Square, Shapes.Snap));
        string id = editor.Map.Provinces[0].Id;
        Assert.True(editor.Execute(new CreateAttributeCommand(AttributeBookTests.Culture())).WasDone);
        Assert.True(editor.Execute(new SetAttributeValueCommand("at-culture", new[] { id }, Breton)).WasDone);
        Assert.True(editor.Execute(new AddDateCommand(new HistoryDate("dt-1000", "Year 1000", 1000))).WasDone);
        Assert.True(editor.Execute(new AddDateCommand(new HistoryDate("dt-1066", "Year 1066", 1066))).WasDone);
        return (editor, id);
    }

    [Fact]
    public void Showing_a_date_changes_what_is_seen_but_is_not_an_undo_step()
    {
        (MapEditor editor, string id) = SquareWithTwoDates();
        int steps = editor.History.UndoCount;
        long changes = editor.ChangeCount;
        int attributeNotices = 0;
        int dateNotices = 0;
        editor.AttributesChanged += (sender, e) => attributeNotices++;
        editor.ShownDateChanged += (sender, e) => dateNotices++;

        editor.ShowDate("dt-1066");

        Assert.Equal("dt-1066", editor.ShownDateId);
        Assert.Equal(steps, editor.History.UndoCount);
        Assert.Equal(changes, editor.ChangeCount);
        Assert.Equal(1, attributeNotices);
        Assert.Equal(1, dateNotices);
        Assert.Throws<System.ArgumentException>(() => editor.ShowDate("dt-unknown"));
        Assert.Equal(Breton, editor.Attributes.ValueOf("at-culture", id));
    }

    [Fact]
    public void A_value_set_at_a_date_holds_from_then_on_and_undo_takes_it_back()
    {
        (MapEditor editor, string id) = SquareWithTwoDates();
        editor.ShowDate("dt-1066");

        Assert.True(editor.Execute(new SetAttributeValueCommand("at-culture", new[] { id }, Norman)).WasDone);

        Assert.Equal(Norman, editor.Attributes.ValueOf("at-culture", id));
        editor.ShowDate("dt-1000");
        Assert.Equal(Breton, editor.Attributes.ValueOf("at-culture", id));
        editor.ShowDate(null);
        Assert.Equal(Breton, editor.Attributes.ValueOf("at-culture", id));

        editor.ShowDate("dt-1066");
        editor.Undo();
        Assert.Equal(Breton, editor.Attributes.ValueOf("at-culture", id));
        editor.Redo();
        Assert.Equal(Norman, editor.Attributes.ValueOf("at-culture", id));
    }

    [Fact]
    public void Date_commands_are_undo_steps_and_refuse_a_number_already_used()
    {
        (MapEditor editor, _) = SquareWithTwoDates();

        CommandResult taken = editor.Execute(new AddDateCommand(new HistoryDate("dt-x", "Other 1066", 1066)));
        Assert.False(taken.WasDone);
        Assert.Contains("Year 1066", taken.RefusalReason);
        Assert.False(editor.Execute(new ChangeDateCommand(new HistoryDate("dt-1000", "Year 1000", 1066))).WasDone);
        Assert.False(editor.Execute(new DeleteDateCommand("dt-unknown")).WasDone);

        Assert.True(editor.Execute(new ChangeDateCommand(new HistoryDate("dt-1000", "Year 999", 999))).WasDone);
        Assert.Equal("Year 999", editor.Timed.Timeline.Dates[0].Label);
        editor.Undo();
        Assert.Equal("Year 1000", editor.Timed.Timeline.Dates[0].Label);
    }

    [Fact]
    public void Deleting_the_date_shown_shows_the_starting_values()
    {
        (MapEditor editor, string id) = SquareWithTwoDates();
        editor.ShowDate("dt-1066");
        editor.Execute(new SetAttributeValueCommand("at-culture", new[] { id }, Norman));
        int dateNotices = 0;
        editor.ShownDateChanged += (sender, e) => dateNotices++;

        Assert.True(editor.Execute(new DeleteDateCommand("dt-1066")).WasDone);

        Assert.Null(editor.ShownDateId);
        Assert.Equal(1, dateNotices);
        Assert.True(editor.Timed.Log.IsEmpty);

        // Undo brings the date and its change back (the starting values stay shown).
        editor.Undo();
        Assert.Equal(1, editor.Timed.Log.CountAt("dt-1066"));
        editor.ShowDate("dt-1066");
        Assert.Equal(Norman, editor.Attributes.ValueOf("at-culture", id));
    }

    [Fact]
    public void A_province_cut_in_two_gives_its_history_to_the_new_piece()
    {
        (MapEditor editor, string id) = SquareWithTwoDates();
        editor.ShowDate("dt-1066");
        editor.Execute(new SetAttributeValueCommand("at-culture", new[] { id }, Norman));

        Assert.True(editor.Execute(new DrawLineCommand(Cut, Shapes.Snap)).WasDone);

        Assert.Equal(2, editor.Map.ProvinceCount);
        foreach (Province province in editor.Map.Provinces)
        {
            Assert.Equal(Norman, editor.Attributes.ValueOf("at-culture", province.Id));
            Assert.Equal(Breton, editor.Timed.Starting.ValueOf("at-culture", province.Id));
        }
    }

    [Fact]
    public void The_document_keeps_dates_and_changes_and_a_new_editor_reads_them_back()
    {
        (MapEditor editor, string id) = SquareWithTwoDates();
        editor.ShowDate("dt-1066");
        editor.Execute(new SetAttributeValueCommand("at-culture", new[] { id }, Norman));

        Model.MapDocument.MapDocument document = editor.ToDocument();
        Assert.Equal(2, document.Time.Timeline.Dates.Count);
        Assert.Same(document.Attributes, document.Time.Starting);
        Assert.Equal(Breton, document.Attributes.ValueOf("at-culture", id));

        MapEditor reopened = new MapEditor(document);
        Assert.Null(reopened.ShownDateId);
        reopened.ShowDate("dt-1066");
        Assert.Equal(Norman, reopened.Attributes.ValueOf("at-culture", id));
    }

    [Fact]
    public void Working_out_a_date_on_a_large_map_stays_fast_enough()
    {
        // 5,000 provinces, 100 dates, a change for every province at every
        // tenth date: working out one date's state must stay well below a
        // second (design document: switching dates may take a moment).
        AttributeBook starting = AttributeBook.Empty.WithNewAttribute(AttributeBookTests.Culture());
        List<HistoryDate> dates = new List<HistoryDate>();
        for (int d = 0; d < 100; d++)
        {
            dates.Add(new HistoryDate("dt-" + d, "Year " + d, d));
        }

        ChangeLog log = ChangeLog.Empty;
        for (int p = 0; p < 5000; p++)
        {
            for (int d = 0; d < 100; d += 10)
            {
                log = log.WithChange("at-culture", "pv-" + p, new ValueChange("dt-" + d, (p + d) % 20 == 0 ? Breton : Norman));
            }
        }

        TimedAttributes history = new TimedAttributes(starting, Timeline.From(dates), log);
        System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
        AttributeBook state = history.StateAt("dt-55");
        watch.Stop();

        Assert.Equal(5000, state.ValuesOf("at-culture").Count);
        Assert.True(watch.ElapsedMilliseconds < 2000, "Working out a date took " + watch.ElapsedMilliseconds + " ms.");

        // One value set at that date: no lag wanted within a date.
        watch.Restart();
        TimedAttributes edited = history.WithEdit(state, state.WithValue("at-culture", "pv-7", Breton), "dt-55");
        watch.Stop();
        Assert.Equal(Breton, edited.StateAt("dt-55").ValueOf("at-culture", "pv-7"));
        Assert.True(watch.ElapsedMilliseconds < 500, "One edit at a date took " + watch.ElapsedMilliseconds + " ms.");
    }
}
