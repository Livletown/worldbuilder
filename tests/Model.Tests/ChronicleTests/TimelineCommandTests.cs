// TimelineCommandTests.cs
//
// WHAT: the timeline of a map open for editing (subset 1.5,
// MapEditorTimeline.cs): each command is one undo step that changes only
// the timeline and raises TimelineChanged; a command that changes nothing
// is refused; ToDocument and a new editor carry the timeline.

using Worldbuilder.Model.Chronicle;
using Worldbuilder.Model.MapDocument;
using Xunit;

namespace Worldbuilder.Model.Tests.ChronicleTests;

public sealed class TimelineCommandTests
{
    private static readonly TimelinePeriod Reign = new TimelinePeriod("tp-1", "Old reign", new TimelineDate(1000), new TimelineDate(1066));
    private static readonly TimelineEvent Battle = new TimelineEvent("te-1", "Battle", new TimelineDate(1066, 10, 14));

    [Fact]
    public void Adding_moving_and_removing_are_undo_steps()
    {
        MapEditor editor = new MapEditor();
        int notices = 0;
        editor.TimelineChanged += (sender, e) => notices++;

        Assert.Equal("New period", editor.Execute(new PutPeriodCommand(Reign, "New period")).CommandName);
        editor.Execute(new PutEventCommand(Battle));
        TimelineEvent moved = Battle.WithDates(new TimelineDate(1067), null);
        Assert.True(editor.Execute(new PutEventCommand(moved, "Move event")).WasDone);
        Assert.Equal("Remove period", editor.Execute(new RemoveFromTimelineCommand("tp-1")).CommandName);
        Assert.Equal(4, notices);
        Assert.Empty(editor.TimelineBook.Periods);

        Assert.Equal("Remove period", editor.Undo());
        Assert.NotNull(editor.TimelineBook.FindPeriod("tp-1"));
        Assert.Equal("Move event", editor.Undo());
        Assert.Equal(Battle.At, editor.TimelineBook.FindEvent("te-1")!.At);
        editor.Redo();
        Assert.Equal(new TimelineDate(1067), editor.TimelineBook.FindEvent("te-1")!.At);
        Assert.Equal(7, notices);  // 4 commands, 2 undos, 1 redo
    }

    [Fact]
    public void A_command_that_changes_nothing_is_refused()
    {
        MapEditor editor = new MapEditor();
        Assert.False(editor.Execute(new RemoveFromTimelineCommand("te-none")).WasDone);
        Assert.False(editor.Execute(new SetRulersRowCommand(null)).WasDone);
        editor.Execute(new PutEventCommand(Battle));
        Assert.False(editor.Execute(new PutEventCommand(Battle)).WasDone);
        Assert.Equal("Remove event", new RemoveFromTimelineCommand("te-1").Name);
        Assert.Equal(1, editor.ChangeCount);
    }

    [Fact]
    public void The_rulers_row_and_the_timeline_are_carried_to_a_new_editor()
    {
        MapEditor editor = new MapEditor();
        editor.Execute(new SetRulersRowCommand("st-1"));
        editor.Execute(new PutPeriodCommand(Reign));
        MapEditor reopened = new MapEditor(editor.ToDocument());
        Assert.Equal("st-1", reopened.TimelineBook.RulersStateId);
        Assert.NotNull(reopened.TimelineBook.FindPeriod("tp-1"));
    }
}
