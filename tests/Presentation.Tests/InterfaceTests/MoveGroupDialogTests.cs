// MoveGroupDialogTests.cs
//
// WHAT: the window "Move group" (format 1.10): its choices give the right
// command, a dated move shows in the window with a button to take it away,
// and the side panel runs the command as one undo step.

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Time;
using Worldbuilder.Presentation.Interface;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class MoveGroupDialogTests
{
    private static readonly MapColour Red = new MapColour(200, 0, 0);

    private static MapEditor EditorWithTwoFamilies(MainWindow window)
    {
        window.StartEmptyMap();
        MapEditor editor = window.Session!.Editor;
        editor.Execute(new CreateAttributeCommand(AttributeDefinition.MakeGroups("at-geo", "Geography",
            new[] { new GroupLevel("lv-area", "Area"), new GroupLevel("lv-region", "Region") },
            new[]
            {
                new ProvinceGroup("gr-leon", "Léon", Red, "lv-area", "gr-brittany"),
                new ProvinceGroup("gr-brittany", "Brittany", Red, "lv-region", null),
                new ProvinceGroup("gr-normandy", "Normandy", Red, "lv-region", null),
            })));
        editor.Execute(new CreateAttributeCommand(AttributeDefinition.MakeGroups("at-church", "Church",
            new[] { new GroupLevel("lv-diocese", "Diocese") }, new ProvinceGroup[0])));
        editor.Execute(new AddDateCommand(new HistoryDate("dt-1204", "Year 1204", 1204)));
        return editor;
    }

    [AvaloniaFact]
    public void The_window_gives_a_dated_move_and_the_panel_runs_it_as_one_undo_step()
    {
        MainWindow window = new MainWindow();
        window.Show();
        try
        {
            MapEditor editor = EditorWithTwoFamilies(window);
            MoveGroupDialog dialog = new MoveGroupDialog(editor.Timed, editor.Timed.Starting.Find("at-geo")!,
                editor.Timed.Starting.Find("at-geo")!.FindGroup("gr-leon")!, "dt-1204");

            // Larger groups sorted by name: (none), Brittany, Normandy. Dates: the start, 1204.
            dialog.Choose(true, 2, 0, 0, 1);
            ITimeCommand command = dialog.ChoiceNow()!;
            Assert.IsType<MoveGroupUnderCommand>(command);
            AttributePanel panel = window.FindControl<AttributePanel>("AttributeSidePanel")!;
            Assert.True(panel.RunGroupMove(command)!.WasDone);
            Assert.Equal("gr-normandy", editor.Timed.StateAt("dt-1204").Find("at-geo")!.FindGroup("gr-leon")!.ParentId);
            Assert.Equal("gr-brittany", editor.Timed.StateAt(null).Find("at-geo")!.FindGroup("gr-leon")!.ParentId);

            editor.Undo();
            Assert.Empty(editor.Timed.Starting.Find("at-geo")!.FindGroup("gr-leon")!.ParentChanges);

            // Into the other family, from the start: only once "remove the old groups" is ticked.
            dialog.Choose(false, 0, 0, 0, 0);
            Assert.Null(dialog.ChoiceNow());
            dialog.Choose(false, 0, 0, 0, 0, removeOld: true);
            Assert.IsType<MoveGroupToFamilyCommand>(dialog.ChoiceNow());

            // A fresh window preselects the larger group of the date shown (Brittany).
            MoveGroupDialog fresh = new MoveGroupDialog(editor.Timed, editor.Timed.Starting.Find("at-geo")!,
                editor.Timed.Starting.Find("at-geo")!.FindGroup("gr-leon")!, null);
            Assert.Equal("Nothing changes: the group already lies there at that date.",
                fresh.ChoiceNow()!.Apply(editor.Timed).RefusalReason);
        }
        finally
        {
            window.Close();
        }
    }
}
