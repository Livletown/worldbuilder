// KinshipTests.cs
//
// WHAT: how closely two people are related (subset 1.9, Kinship.cs):
// brother and sister 1, first cousins and uncle and niece 2, second
// cousins 3, strangers null; adoptive parents count; the nearest shared
// ancestor wins; ancestors above the limit are not seen.

using System.Collections.Generic;
using Worldbuilder.Model.Characters;
using Xunit;

namespace Worldbuilder.Model.Tests.CharacterTests;

public sealed class KinshipTests
{
    // root -> a, b (brothers); a -> a1 -> a2; b -> b1 -> b2; "adopted" was adopted by a; "stranger" has nobody.
    private static CharacterBook Book()
    {
        return CharacterBook.Empty.WithMany(
            new List<Character>
            {
                new Character("root", "Root"),
                new Character("a", "A") { FatherId = "root" },
                new Character("b", "B") { FatherId = "root" },
                new Character("a1", "A1") { FatherId = "a" },
                new Character("b1", "B1") { MotherId = "b" },
                new Character("a2", "A2") { FatherId = "a1" },
                new Character("b2", "B2") { FatherId = "b1" },
                new Character("adopted", "Adopted") { AdoptiveParentIds = new[] { "a" } },
                new Character("stranger", "Stranger"),
                new Character("both", "Both") { FatherId = "a1", MotherId = "b1" },
                new Character("half", "Half") { FatherId = "a1" },
            },
            new List<Marriage>());
    }

    private static int? Shared(string first, string second, int generations = 10)
    {
        CharacterBook book = Book();
        return Kinship.SharedAncestor(Kinship.AncestorsOf(book, first, generations), Kinship.AncestorsOf(book, second, generations));
    }

    [Theory]
    [InlineData("a", "b", 1)]
    [InlineData("root", "a", 1)]
    [InlineData("a1", "b1", 2)]
    [InlineData("a", "b1", 2)]
    [InlineData("a2", "b2", 3)]
    [InlineData("a1", "adopted", 1)]
    [InlineData("both", "half", 1)]
    public void The_nearest_shared_ancestor_is_counted_in_generations(string first, string second, int expected)
    {
        Assert.Equal(expected, Shared(first, second));
        Assert.Equal(expected, Shared(second, first));
    }

    [Fact]
    public void Strangers_share_nobody_and_the_limit_hides_far_ancestors()
    {
        Assert.Null(Shared("a2", "stranger"));
        Assert.Null(Shared("a2", "b2", 2));
        Assert.Equal(3, Shared("a2", "b2", 3));
    }

    [Theory]
    [InlineData("root", "a2", true)]   // a forebear
    [InlineData("a", "b", true)]       // brothers
    [InlineData("a", "b2", true)]      // a great-uncle
    [InlineData("a1", "b1", false)]    // first cousins
    [InlineData("a1", "b2", false)]    // cousins one generation apart
    [InlineData("a", "stranger", false)]
    public void Close_kin_are_forebears_siblings_and_uncles(string first, string second, bool close)
    {
        CharacterBook book = Book();
        Dictionary<string, int> one = Kinship.AncestorsOf(book, first, int.MaxValue);
        Dictionary<string, int> other = Kinship.AncestorsOf(book, second, int.MaxValue);
        Assert.Equal(close, Kinship.AreCloseKin(one, other));
        Assert.Equal(close, Kinship.AreCloseKin(other, one));
    }
}
