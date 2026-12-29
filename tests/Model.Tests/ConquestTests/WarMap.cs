// WarMap.cs (for the tests)
//
// WHAT: a grid of square provinces, 100 wide, "pv-column-row", with a few
// states and the dates 1000, 1100, 1200 and 1300. Red holds the left columns,
// Blue the others, so that a front between them is a straight line.

using System;
using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Conquests;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Time;
using Xunit;

namespace Worldbuilder.Model.Tests.ConquestTests;

/// <summary>A map whose history a test writes, and reads through the Conquests view.</summary>
internal sealed class WarMap
{
    public const string States = "at-states";

    /// <summary>Builds the grid; Red holds the columns before "redColumns" from the start, Blue the others.</summary>
    public WarMap(int columns, int rows, int redColumns)
    {
        Editor = new MapEditor(Grid(columns, rows));
        LinkKind[] links = { new LinkKind("lk-sub", "Substate", true), new LinkKind("lk-vassal", "Vassal", false) };
        PoliticalState[] states =
        {
            State("red", 200, 0, 0), State("blue", 0, 0, 200), State("green", 0, 200, 0), State("grey", 90, 90, 90),
        };
        Do(Editor.Execute(new CreateAttributeCommand(AttributeDefinition.MakeStates(States, "States", links, states))));
        foreach (int year in new[] { 1000, 1100, 1200, 1300 })
        {
            AddYear(year);
        }

        Do(Editor.Execute(new AddRelationKindCommand(new RelationKind("rk-war", "War", new MapColour(200, 50, 50)))));
        Give("red", null, Columns(0, redColumns, rows));
        Give("blue", null, Columns(redColumns, columns, rows));
    }

    public MapEditor Editor { get; }

    public static string[] Columns(int from, int to, int rows)
    {
        return Enumerable.Range(from, to - from).SelectMany(column => Enumerable.Range(0, rows).Select(row => $"pv-{column}-{row}")).ToArray();
    }

    public void AddYear(int year)
    {
        Do(Editor.Execute(new AddDateCommand(new HistoryDate("dt-" + year, "Year " + year, year))));
    }

    /// <summary>Provinces pass to a state ("" for nobody) from a year on (null: from the start).</summary>
    public void Give(string state, int? year, params string[] provinceIds)
    {
        if (provinceIds.Length > 0)
        {
            Editor.ShowDate(year == null ? null : "dt-" + year);
            Do(Editor.Execute(new SetAttributeValueCommand(States, provinceIds, state.Length == 0 ? null : AttributeValue.FromState("st-" + state))));
        }
    }

    public void Link(string state, string? upper, int? year)
    {
        Do(Editor.Execute(new SetStateLinkCommand(States, "st-" + state, upper == null ? null : "st-" + upper, upper == null ? null : "lk-vassal", year == null ? null : "dt-" + year)));
    }

    public void War(string one, string other, double? start, double? end)
    {
        Do(Editor.Execute(new AddStateRelationCommand(new StateRelation("sr-" + Editor.Characters.Relations.Count, "rk-war", "st-" + one, "st-" + other) { Span = new DatedSpan(start, end) })));
    }

    /// <summary>The view between two years (null: the start), with "War" ticked.</summary>
    public ConquestView Compare(int? from, int? to, Func<ConquestChoices, ConquestChoices>? change = null)
    {
        ConquestChoices choices = new ConquestChoices(States, from == null ? null : "dt-" + from) { WarKindIds = new[] { "rk-war" } };
        return ConquestView.Of(Editor.Map, Editor.Timed, Editor.Characters, to == null ? null : "dt-" + to, change == null ? choices : change(choices));
    }

    private static void Do(CommandResult result)
    {
        Assert.True(result.WasDone, result.RefusalReason);
    }

    private static PoliticalState State(string name, byte red, byte green, byte blue)
    {
        return new PoliticalState("st-" + name, char.ToUpperInvariant(name[0]) + name.Substring(1), new MapColour(red, green, blue), null, null);
    }

    private static ProvinceMap Grid(int columns, int rows)
    {
        List<MapPoint> points = new List<MapPoint>();
        List<Border> borders = new List<Border>();
        List<Province> provinces = new List<Province>();
        for (int row = 0; row <= rows; row++)
        {
            for (int column = 0; column <= columns; column++)
            {
                points.Add(new MapPoint($"pt-{column}-{row}", new Position(column * 100, row * 100)));
                if (column < columns)
                {
                    borders.Add(new Border($"bd-h-{column}-{row}", $"pt-{column}-{row}", $"pt-{column + 1}-{row}", Array.Empty<Position>()));
                }

                if (row < rows)
                {
                    borders.Add(new Border($"bd-v-{column}-{row}", $"pt-{column}-{row}", $"pt-{column}-{row + 1}", Array.Empty<Position>()));
                }

                if (column < columns && row < rows)
                {
                    BorderStep[] round =
                    {
                        new BorderStep($"bd-h-{column}-{row}", false), new BorderStep($"bd-v-{column + 1}-{row}", false),
                        new BorderStep($"bd-h-{column}-{row + 1}", true), new BorderStep($"bd-v-{column}-{row}", true),
                    };
                    provinces.Add(new Province($"pv-{column}-{row}", $"P{column}{row}", new[] { new ProvinceRing(round) }));
                }
            }
        }

        return new ProvinceMap(points, borders, provinces);
    }
}
