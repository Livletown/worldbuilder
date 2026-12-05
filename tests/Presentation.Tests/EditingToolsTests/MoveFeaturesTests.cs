// MoveFeaturesTests.cs
//
// WHAT: tests of moving cities, rivers and lone lines with the Select tool
// (after 0.15.0, the project owner's request): a drag that starts on a
// selected city, river or lone line moves the whole selection, as one
// undo step (MoveSelectionCommand), and undo puts everything back.
//
// WHY: before, only provinces could be moved.

using System.Linq;
using Avalonia.Headless.XUnit;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.EditingTools;
using Worldbuilder.Presentation.Rendering;
using Xunit;

namespace Worldbuilder.Presentation.Tests.EditingToolsTests;

public sealed class MoveFeaturesTests
{
    [AvaloniaFact]
    public void A_selected_city_is_dragged_to_a_new_place()
    {
        (SelectTool select, MapEditor editor, string riverId, string cityId) = Scene();
        Click(select, new Position(150, 150), false);
        Assert.Equal(new[] { cityId }, select.SelectedCities);
        int steps = editor.History.UndoCount;

        Drag(select, new Position(150, 150), new Position(200, 160));

        Assert.Equal(new Position(200, 160), editor.Features.FindCity(cityId)!.Position);
        Assert.Equal(steps + 1, editor.History.UndoCount);
        editor.Undo();
        Assert.Equal(new Position(150, 150), editor.Features.FindCity(cityId)!.Position);
        Assert.NotNull(riverId);
    }

    [AvaloniaFact]
    public void A_river_and_a_lone_line_move_together_and_the_line_stays_selected()
    {
        (SelectTool select, MapEditor editor, string riverId, string cityId) = Scene();
        Click(select, new Position(600, 200), false);
        Click(select, new Position(450, 150), true);
        Assert.Single(select.SelectedRivers);
        Assert.Single(select.SelectedLoneLines);

        Drag(select, new Position(600, 200), new Position(620, 250));

        Assert.Equal(new Position(620, 150), editor.Features.FindRiver(riverId)!.Line[0]);
        string line = Assert.Single(editor.Map.FindLoneBorderIds());
        Assert.Equal(new Position(420, 200), editor.Map.FullLine(editor.Map.GetBorder(line)).First());
        Assert.Equal(new[] { line }, select.SelectedLoneLines);
        Assert.Equal(new Position(150, 150), editor.Features.FindCity(cityId)!.Position);

        editor.Undo();
        string back = Assert.Single(editor.Map.FindLoneBorderIds());
        Assert.Equal(new Position(400, 150), editor.Map.FullLine(editor.Map.GetBorder(back)).First());
        Assert.Equal(new Position(600, 100), editor.Features.FindRiver(riverId)!.Line[0]);
    }

    [AvaloniaFact]
    public void A_province_and_a_city_move_together()
    {
        (SelectTool select, MapEditor editor, string riverId, string cityId) = Scene();
        string province = editor.Map.FindProvinceAt(new Position(250, 250))!;
        Click(select, new Position(250, 250), false);
        Click(select, new Position(150, 150), true);
        Assert.Equal(new[] { province }, select.Selected);

        Drag(select, new Position(250, 250), new Position(250, 650));

        Assert.Equal(province, editor.Map.FindProvinceAt(new Position(250, 650)));
        Assert.Equal(new Position(150, 550), editor.Features.FindCity(cityId)!.Position);
        Assert.NotNull(riverId);
    }

    // Two square provinces (100..300 and 700..900 across, 100..300 down), a
    // lone line from (400,150) to (500,150), a river from (600,100) to
    // (600,300), and a city at (150,150).
    private static (SelectTool Select, MapEditor Editor, string RiverId, string CityId) Scene()
    {
        MapView view = new MapView();
        MapEditor editor = new MapEditor();
        view.ShowMap(editor.Map);
        editor.Changed += (sender, changes) => view.ApplyChanges(changes);
        editor.Execute(new DrawLineCommand(Square(100, 100, 200), 1));
        editor.Execute(new DrawLineCommand(Square(700, 100, 200), 1));
        editor.Execute(new DrawLineCommand(new[] { new Position(400, 150), new Position(500, 150) }, 1));
        River river = new River(StableIds.NewRiverId(), "Test river", new[] { new Position(600, 100), new Position(600, 300) },
            null, RiverEffects.None);
        Assert.True(editor.Execute(new AddRiverCommand(river, 1)).WasDone);
        City city = new City(StableIds.NewCityId(), "Kemper", new Position(150, 150));
        editor.Execute(new AddCityCommand(city));
        SelectTool select = new SelectTool(view, editor) { FitToNeighbours = false };
        view.Tool = select;
        return (select, editor, river.Id, city.Id);
    }

    private static void Click(SelectTool select, Position at, bool shift)
    {
        select.Pressed(at, shift);
        select.Released(at);
    }

    private static void Drag(SelectTool select, Position from, Position to)
    {
        select.Pressed(from, false);
        select.Moved(new Position((from.X + to.X) / 2, (from.Y + to.Y) / 2), true);
        select.Moved(to, true);
        select.Released(to);
    }

    private static Position[] Square(double x, double y, double size)
    {
        return new[]
        {
            new Position(x, y), new Position(x + size, y), new Position(x + size, y + size),
            new Position(x, y + size), new Position(x, y),
        };
    }
}
