// ViewModeTests.cs
//
// WHAT: view mode of the map editor (format 1.27): while it is on, every
// kind of change is refused with the same plain reason (map, feature,
// attribute, date, character, history text, look, background, undo and
// redo), nothing changes, and unticking it allows changes again.
// WHY: the editor is the one door for changes, so these tests are the
// guarantee that a map in view mode cannot be changed by any window.

using System.Collections.Generic;
using System.Reflection;
using Worldbuilder.Model.Cartography;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Chronicle;
using Worldbuilder.Model.ElectionRuns;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.ListFolders;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.MapElections;
using Worldbuilder.Model.Tests.BorderGraphTests;
using Worldbuilder.Model.Time;
using Xunit;

namespace Worldbuilder.Model.Tests.EditingTests;

public sealed class ViewModeTests
{
    private static readonly Position[] Square = Shapes.Line(0, 0, 100, 0, 100, 100, 0, 100, 0, 0);

    [Fact]
    public void Ticking_view_mode_counts_as_a_change_and_is_kept_in_the_document()
    {
        MapEditor editor = new MapEditor();
        int notices = 0;
        editor.ViewModeChanged += (sender, e) => notices++;

        editor.SetViewMode(true);
        editor.SetViewMode(true);  // the same again: nothing happens
        Assert.True(editor.ViewMode);
        Assert.Equal(1, editor.ChangeCount);
        Assert.Equal(1, notices);
        Assert.False(editor.History.CanUndo);  // not an undo step

        MapEditor reopened = new MapEditor(editor.ToDocument());
        Assert.True(reopened.ViewMode);
        Assert.Equal(0, reopened.ChangeCount);
    }

    [Fact]
    public void Every_kind_of_change_is_refused_in_view_mode()
    {
        MapEditor editor = new MapEditor();
        Assert.True(editor.Execute(new DrawLineCommand(Square, 1)).WasDone);
        editor.SetViewMode(true);
        long countBefore = editor.ChangeCount;
        int refusals = 0;
        editor.EditRefused += (sender, e) => refusals++;

        Society country = ReadySocieties.Make(3, "Kemper", 1900, 1910, 1);
        CommandResult[] results =
        {
            editor.Execute(new DrawLineCommand(Shapes.Line(50, -10, 50, 110), 1)),
            editor.Execute(new AddCityCommand(new City("ct-1", "Kemper", new Position(50, 50)))),
            editor.Execute(new AddDateCommand(new HistoryDate("dt-1066", "Year 1066", 1066))),
            editor.Execute(new AddCharacterCommand(new Character("ch-1", "Robert"))),
            editor.Execute(new SetHistoryNoteCommand(HistoryNotes.BeforeFirstDate, new RichText("Before."))),
            editor.HideOrShowTag("draft", true),
            editor.Execute(new DeleteAttributeCommand("at-any")),
            editor.Execute(new RemoveFromTimelineCommand("te-any")),
            editor.Execute(new AddFolderCommand(new ListFolder("fd-1", FolderLists.Characters, "Dukes"), new List<string>())),
            editor.Execute(new ChangeDrawingsCommand("Draw", new[] { new DrawnSymbol("dw-1", "tree", new Position(1, 1), 5, 0, false, ExtraFields.None) })),
            editor.Execute(new ImportSharedPartsCommand(MapDocument.MapDocument.CreateEmpty(), null)),
            editor.Execute(new PutSocietyCommand("Add country", country)),
            editor.Execute(new PutResultsCommand(ElectionRun.Of(country, TestContext.Current.CancellationToken), new ResultsChoice(), null)),
        };
        foreach (CommandResult result in results)
        {
            Assert.False(result.WasDone);
            Assert.Equal(MapEditor.ViewModeRefusal, result.RefusalReason);
        }

        editor.SetLook(editor.Look with { ShowNames = !editor.Look.ShowNames });
        editor.SetBackground(new BackgroundImage("europe.png", new BoundingBox(0, 0, 200, 100)));
        editor.SetBackgrounds(new BackgroundImage("asia.png", new BoundingBox(0, 0, 200, 100)), new List<BackgroundImage>());
        editor.SetCartographyLook(editor.Cartography.Look with { Shown = true });
        Assert.Null(editor.Undo());
        Assert.Null(editor.Redo());

        Assert.Equal(results.Length + 6, refusals);
        Assert.Equal(countBefore, editor.ChangeCount);
        Assert.Single(editor.Map.Provinces);
        Assert.Null(editor.Background);
        Assert.True(editor.Cartography.IsDefault);
        Assert.True(editor.History.CanUndo);  // the square is still there to undo later
    }

    // The test above tries one command of each kind of Execute. A new kind
    // added later must be added there too (and guarded in its Execute):
    // this count then fails as a reminder.
    [Fact]
    public void Every_kind_of_command_is_tried_above()
    {
        int executeMethods = 0;
        foreach (MethodInfo method in typeof(MapEditor).GetMethods(BindingFlags.Public | BindingFlags.Instance))
        {
            if (method.Name == nameof(MapEditor.Execute))
            {
                executeMethods++;
            }
        }

        Assert.Equal(12, executeMethods);
    }

    [Fact]
    public void Unticking_view_mode_allows_changes_again()
    {
        MapEditor editor = new MapEditor();
        editor.SetViewMode(true);
        Assert.False(editor.Execute(new DrawLineCommand(Square, 1)).WasDone);

        editor.SetViewMode(false);
        Assert.True(editor.Execute(new DrawLineCommand(Square, 1)).WasDone);
        Assert.Equal("Draw line", editor.Undo());
    }
}
