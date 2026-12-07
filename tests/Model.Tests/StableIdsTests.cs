// StableIdsTests.cs
//
// WHAT: checks the shape and the uniqueness of the IDs made by StableIds.
// WHY: merging two friends' maps later relies on IDs never colliding.

using System.Collections.Generic;

using Worldbuilder.Model.Geometry;
using Xunit;

namespace Worldbuilder.Model.Tests;

public sealed class StableIdsTests
{
    [Fact]
    public void Ids_have_the_right_prefix_and_length()
    {
        Assert.StartsWith("pt-", StableIds.NewPointId());
        Assert.StartsWith("bd-", StableIds.NewBorderId());
        Assert.StartsWith("pv-", StableIds.NewProvinceId());
        Assert.Equal(3 + StableIds.RandomLength, StableIds.NewBorderId().Length);
    }

    [Fact]
    public void Ids_use_only_unambiguous_lowercase_characters()
    {
        string id = StableIds.NewProvinceId();
        foreach (char c in id.Substring(3))
        {
            Assert.Contains(c, "0123456789abcdefghjkmnpqrstvwxyz");
        }
    }

    [Fact]
    public void Ten_thousand_ids_are_all_different()
    {
        HashSet<string> ids = new HashSet<string>();
        for (int i = 0; i < 10000; i++)
        {
            Assert.True(ids.Add(StableIds.NewBorderId()));
        }
    }

    [Fact]
    public void A_new_id_like_another_keeps_its_prefix()
    {
        string id = StableIds.NewIdLike("ch-3f9k2m7q0x1z");
        Assert.StartsWith("ch-", id);
        Assert.Equal(15, id.Length);
        Assert.NotEqual("ch-3f9k2m7q0x1z", id);
        Assert.StartsWith("odd-", StableIds.NewIdLike("odd"));
    }
}
