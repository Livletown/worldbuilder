// GridIndexTests.cs
//
// WHAT: checks the spatial index used for picking and for drawing only
// the visible provinces.
// WHY: a shape missing from an answer would be invisible on screen or
// impossible to click; the tests compare the index with a plain check of
// every box.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Xunit;

namespace Worldbuilder.Model.Tests;

/// <summary>Tests of GridIndex.</summary>
public sealed class GridIndexTests
{
    [Fact]
    public void Finds_a_box_by_a_position_inside_it()
    {
        GridIndex index = new GridIndex(10);
        index.Set("a", new BoundingBox(0, 0, 25, 5));
        index.Set("b", new BoundingBox(30, 30, 31, 31));
        Assert.Equal(new[] { "a" }, index.FindAt(new Position(22, 3)));
        Assert.Empty(index.FindAt(new Position(28, 3)));
    }

    [Fact]
    public void Negative_positions_work()
    {
        GridIndex index = new GridIndex(10);
        index.Set("a", new BoundingBox(-15, -15, -5, -5));
        Assert.Equal(new[] { "a" }, index.FindAt(new Position(-10, -10)));
        Assert.Empty(index.FindAt(new Position(5, 5)));
    }

    [Fact]
    public void Set_again_moves_the_box_and_remove_forgets_it()
    {
        GridIndex index = new GridIndex(10);
        index.Set("a", new BoundingBox(0, 0, 5, 5));
        index.Set("a", new BoundingBox(100, 100, 105, 105));
        Assert.Empty(index.FindAt(new Position(2, 2)));
        Assert.Equal(new[] { "a" }, index.FindAt(new Position(102, 102)));
        index.Remove("a");
        index.Remove("never there");
        Assert.Equal(0, index.Count);
        Assert.Empty(index.FindAt(new Position(102, 102)));
    }

    [Fact]
    public void Random_boxes_give_the_same_answers_as_checking_every_box()
    {
        Random random = new Random(11);
        GridIndex index = new GridIndex(7.5);
        Dictionary<string, BoundingBox> all = new Dictionary<string, BoundingBox>();
        for (int i = 0; i < 400; i++)
        {
            double x = (random.NextDouble() * 200) - 100;
            double y = (random.NextDouble() * 200) - 100;
            BoundingBox box = new BoundingBox(x, y, x + (random.NextDouble() * 30), y + (random.NextDouble() * 30));
            all[$"s{i}"] = box;
            index.Set($"s{i}", box);
        }

        for (int i = 0; i < 300; i++)
        {
            Position p = new Position((random.NextDouble() * 240) - 120, (random.NextDouble() * 240) - 120);
            Assert.Equal(Plain(all, b => b.Contains(p)), index.FindAt(p));

            double x = (random.NextDouble() * 240) - 120;
            double y = (random.NextDouble() * 240) - 120;
            double size = random.NextDouble() * (i % 10 == 0 ? 400 : 40);
            BoundingBox area = new BoundingBox(x, y, x + size, y + size);
            Assert.Equal(Plain(all, b => b.Touches(area)), index.FindTouching(area));
        }
    }

    [Fact]
    public void Cell_size_must_be_positive()
    {
        Assert.Throws<ArgumentException>(() => new GridIndex(0));
        Assert.Throws<ArgumentException>(() => new GridIndex(double.NaN));
    }

    private static List<string> Plain(Dictionary<string, BoundingBox> all, Func<BoundingBox, bool> test)
    {
        List<string> found = new List<string>();
        foreach (KeyValuePair<string, BoundingBox> entry in all)
        {
            if (test(entry.Value))
            {
                found.Add(entry.Key);
            }
        }

        found.Sort(string.CompareOrdinal);
        return found;
    }
}
