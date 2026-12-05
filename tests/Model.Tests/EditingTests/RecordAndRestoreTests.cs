// RecordAndRestoreTests.cs
//
// WHAT: tests of ProvinceMap's recording and restoring (ProvinceMapUndo.cs),
// the base of undo and redo.
//
// WHY: undo that gives back an ALMOST identical map would slowly corrupt
// maps. So these tests compare the whole map, element by element
// (MapFingerprint), after many random edits undone and redone, and also
// check the map's internal lookup tables against a freshly built map.

using System;
using System.Collections.Generic;
using System.Diagnostics;

using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.Tests.BorderGraphTests;
using Worldbuilder.Model.Tests.ProvinceMapTests;
using Worldbuilder.Tests.Shared;
using Xunit;

using static Worldbuilder.Model.Tests.ProvinceMapTests.ProvinceChecks;

namespace Worldbuilder.Model.Tests.EditingTests;

public sealed class RecordAndRestoreTests
{
    [Fact]
    public void Drawing_a_square_then_restoring_gives_an_empty_map_and_back()
    {
        ProvinceMap map = new ProvinceMap();
        map.StartRecording();
        map.AddLine(Shapes.Line(0, 0, 10, 0, 10, 10, 0, 10, 0, 0), Shapes.Snap);
        ElementStates before = map.StopRecording();
        ElementStates after = map.CurrentStatesOf(before);
        string drawn = MapFingerprint.Of(map);

        // Before the edit, none of the touched elements existed.
        Assert.Single(before.Provinces);
        foreach (Province? province in before.Provinces.Values)
        {
            Assert.Null(province);
        }

        ProvinceChanges undo = map.RestoreStates(before);
        Assert.Equal(0, map.ProvinceCount);
        Assert.Empty(map.Borders);
        Assert.Empty(map.Points);
        Assert.Single(undo.RemovedProvinceIds);

        ProvinceChanges redo = map.RestoreStates(after);
        Assert.Equal(drawn, MapFingerprint.Of(map));
        Assert.Single(redo.AddedProvinceIds);
        AssertConsistent(map, Shapes.Snap, true);
    }

    [Fact]
    public void Recording_twice_at_once_is_refused()
    {
        ProvinceMap map = new ProvinceMap();
        map.StartRecording();
        Assert.Throws<InvalidOperationException>(() => map.StartRecording());
        map.StopRecording();
        Assert.Throws<InvalidOperationException>(() => map.StopRecording());
    }

    [Fact]
    public void A_refused_line_records_no_change()
    {
        ProvinceMap map = Square(100);
        map.StartRecording();

        // A line of two identical positions has zero length: nothing to add.
        map.AddLine(Shapes.Line(50, 50, 50, 50), Shapes.Snap);
        ElementStates before = map.StopRecording();
        Assert.True(ElementStates.AreSame(before, map.CurrentStatesOf(before)));
    }

    [Theory]
    [InlineData(11)]
    [InlineData(12)]
    [InlineData(13)]
    public void Random_edits_undone_and_redone_give_back_exactly_the_same_maps(int seed)
    {
        Random random = new Random(seed);
        ProvinceMap map = Square(100);
        List<string> fingerprints = new List<string> { MapFingerprint.Of(map) };
        List<ElementStates> befores = new List<ElementStates>();
        List<ElementStates> afters = new List<ElementStates>();

        // 20 random edits: mostly lines, sometimes a merge.
        for (int n = 0; n < 20; n++)
        {
            map.StartRecording();
            RandomEdit(map, random);
            ElementStates before = map.StopRecording();
            befores.Add(before);
            afters.Add(map.CurrentStatesOf(before));
            fingerprints.Add(MapFingerprint.Of(map));
        }

        // Undo all, newest first: each step gives back the map before it.
        for (int n = befores.Count - 1; n >= 0; n--)
        {
            map.RestoreStates(befores[n]);
            Assert.Equal(fingerprints[n], MapFingerprint.Of(map));
            AssertLookupsMatchAFreshMap(map, random);
        }

        // Redo all, oldest first.
        for (int n = 0; n < afters.Count; n++)
        {
            map.RestoreStates(afters[n]);
            Assert.Equal(fingerprints[n + 1], MapFingerprint.Of(map));
        }

        AssertConsistent(map, 1, true);
        AssertLookupsMatchAFreshMap(map, random);
    }

    [Fact]
    public void Undo_on_a_map_of_5000_provinces_is_fast()
    {
        using IDisposable speedLock = SpeedTestLock.Take();
        ProvinceMap map = ProvinceStressTests.GridMap(72);
        string original = MapFingerprint.Of(map);
        map.StartRecording();
        map.AddLine(Shapes.Line(5, 5, 300, 305, 600, 5), 1);
        ElementStates before = map.StopRecording();

        Stopwatch watch = Stopwatch.StartNew();
        map.RestoreStates(before);
        watch.Stop();

        Assert.Equal(original, MapFingerprint.Of(map));

        // Measured about 1 ms in the cloud test machine; the edit itself
        // walks the whole map (tens of milliseconds). 200 ms leaves room
        // for slow CI machines.
        Assert.True(watch.ElapsedMilliseconds < 200, $"Took {watch.ElapsedMilliseconds} ms");
    }

    // Draws a random line, or merges a random province with a neighbour.
    private static void RandomEdit(ProvinceMap map, Random random)
    {
        if (random.Next(4) == 0 && map.ProvinceCount > 1)
        {
            IReadOnlyList<Province> provinces = map.Provinces;
            Province chosen = provinces[random.Next(provinces.Count)];
            BorderStep side = chosen.Rings[0].Steps[random.Next(chosen.Rings[0].Steps.Count)];
            string? neighbour = map.ProvinceOnLeftOf(new BorderStep(side.BorderId, !side.Reversed));
            if (neighbour != null && neighbour != chosen.Id)
            {
                map.MergeProvinces(chosen.Id, neighbour);
                return;
            }
        }

        int count = random.Next(2, 6);
        List<Position> line = new List<Position>();
        for (int i = 0; i < count; i++)
        {
            line.Add(new Position(random.NextDouble() * 120 - 10, random.NextDouble() * 120 - 10));
        }

        map.AddLine(line, 1);
    }

    // The map's own lookups (which province is where, which is on which
    // side of a border) must agree with a map built afresh from its elements.
    private static void AssertLookupsMatchAFreshMap(ProvinceMap map, Random random)
    {
        ProvinceMap fresh = new ProvinceMap(map.Points, map.Borders, map.Provinces);
        for (int i = 0; i < 100; i++)
        {
            Position probe = new Position(random.NextDouble() * 120 - 10, random.NextDouble() * 120 - 10);
            Assert.Equal(fresh.FindProvinceAt(probe), map.FindProvinceAt(probe));
        }

        foreach (Border border in map.Borders)
        {
            foreach (bool reversed in new[] { false, true })
            {
                BorderStep step = new BorderStep(border.Id, reversed);
                Assert.Equal(fresh.ProvinceOnLeftOf(step), map.ProvinceOnLeftOf(step));
            }
        }
    }
}
