// DynastyFollowersTests.cs
//
// WHAT: who follows a person into a dynasty (DynastyFollowers, subset 1.9),
// the command that does it with its undo (JoinLineageCommand, subset 1.5),
// and the same rule when the family generator founds a dynasty.
//
// THE FAMILY OF THE TESTS:
//   robert (Capet) -> hugh (Capet) -> anna (none) -> odo (none)
//                  -> clara (Iso)  -> ivo (none), only through Clara
//                  -> paul (Capet), adopted

using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MapDocument;
using Xunit;

namespace Worldbuilder.Model.Tests.CharacterTests;

public sealed class DynastyFollowersTests
{
    private static readonly MapColour Blue = new MapColour(20, 60, 200);

    [Fact]
    public void Descendants_with_no_dynasty_or_the_same_one_follow_and_another_dynasty_stops_the_walk()
    {
        List<string> found = DynastyFollowers.Of(Family(), "robert", "ln-valois", DescendantsChoice.Follow);
        Assert.Equal("robert", found[0]);
        Assert.Equal(Sorted("robert", "hugh", "anna", "odo", "paul"), Sorted(found.ToArray()));
    }

    [Fact]
    public void Every_descendant_or_nobody_follows_when_the_user_says_so()
    {
        Assert.Equal(7, DynastyFollowers.Of(Family(), "robert", "ln-valois", DescendantsChoice.FollowFromAnyDynasty).Count);
        Assert.Equal(new[] { "robert" }, DynastyFollowers.Of(Family(), "robert", "ln-valois", DescendantsChoice.Stay));
        Assert.Empty(DynastyFollowers.Of(Family(), "nobody", "ln-valois", DescendantsChoice.Follow));
    }

    [Fact]
    public void The_walk_goes_on_through_someone_already_in_the_dynasty_joined()
    {
        // Clara is in Iso already: when Robert joins Iso, her son Ivo follows too.
        Assert.Contains("ivo", DynastyFollowers.Of(Family(), "robert", "ln-iso", DescendantsChoice.Follow));
    }

    [Fact]
    public void The_child_of_two_cousins_is_found_once()
    {
        CharacterBook book = CharacterBook.Empty.WithMany(
            new[]
            {
                new Character("a", "A"),
                new Character("b", "B") { FatherId = "a" },
                new Character("c", "C") { FatherId = "a" },
                new Character("d", "D") { FatherId = "b", MotherId = "c" },
            },
            new List<Marriage>());
        Assert.Equal(4, DynastyFollowers.Of(book, "a", null, DescendantsChoice.Follow).Count);
    }

    [Fact]
    public void Joining_a_dynasty_is_one_undo_step()
    {
        MapEditor editor = EditorWithFamily();
        Assert.True(editor.Execute(new JoinLineageCommand("hugh", "ln-valois", DescendantsChoice.Follow)).WasDone);
        Assert.Equal("ln-valois", editor.Characters.Find("odo")!.LineageId);
        Assert.Equal("ln-capet", editor.Characters.Find("robert")!.LineageId);  // his father stays
        Assert.False(editor.Execute(new JoinLineageCommand("hugh", "ln-valois", DescendantsChoice.Follow)).WasDone);  // nothing left to change

        editor.Undo();
        Assert.Equal("ln-capet", editor.Characters.Find("hugh")!.LineageId);
        Assert.Null(editor.Characters.Find("odo")!.LineageId);
    }

    [Fact]
    public void Joining_is_refused_without_the_person_or_the_dynasty()
    {
        MapEditor editor = EditorWithFamily();
        Assert.Contains("character", editor.Execute(new JoinLineageCommand("nobody", "ln-iso", DescendantsChoice.Follow)).RefusalReason);
        Assert.Contains("dynasty", editor.Execute(new JoinLineageCommand("hugh", "ln-ghost", DescendantsChoice.Follow)).RefusalReason);
    }

    [Fact]
    public void Descendants_follow_an_ancestor_whose_dynasty_the_generator_founds()
    {
        CharacterBook book = CharacterBook.Empty.WithMany(
            new[] { new Character("a", "A"), new Character("b", "B") { FatherId = "a" }, new Character("c", "C") { FatherId = "b" } },
            new List<Marriage>());

        // A and B both found one: C goes with the nearer founder, whatever the order.
        FoundedDynasty first = new FoundedDynasty("a", new Lineage("ln-a", "Of A", Blue));
        FoundedDynasty second = new FoundedDynasty("b", new Lineage("ln-b", "Of B", Blue));
        foreach (FoundedDynasty[] order in new[] { new[] { first, second }, new[] { second, first } })
        {
            CharacterBook after = FoundedDynasty.AddTo(book, order);
            Assert.Equal("ln-a", after.Find("a")!.LineageId);
            Assert.Equal("ln-b", after.Find("b")!.LineageId);
            Assert.Equal("ln-b", after.Find("c")!.LineageId);
        }
    }

    private static string[] Sorted(params string[] ids)
    {
        System.Array.Sort(ids, System.StringComparer.Ordinal);
        return ids;
    }

    private static CharacterBook Family()
    {
        return new CharacterBook(People(), new List<Marriage>(), Dynasties());
    }

    private static MapEditor EditorWithFamily()
    {
        MapEditor editor = new MapEditor();
        foreach (Lineage dynasty in Dynasties())
        {
            Assert.True(editor.Execute(new AddLineageCommand(dynasty)).WasDone);
        }

        foreach (Character person in People())
        {
            Assert.True(editor.Execute(new AddCharacterCommand(person)).WasDone);
        }

        return editor;
    }

    private static Lineage[] Dynasties()
    {
        return new[] { new Lineage("ln-capet", "Capet", Blue), new Lineage("ln-iso", "Iso", Blue), new Lineage("ln-valois", "Valois", Blue) };
    }

    private static Character[] People()
    {
        return new[]
        {
            new Character("robert", "Robert") { LineageId = "ln-capet" },
            new Character("hugh", "Hugh") { FatherId = "robert", LineageId = "ln-capet" },
            new Character("anna", "Anna") { FatherId = "hugh" },
            new Character("odo", "Odo") { MotherId = "anna" },
            new Character("clara", "Clara") { FatherId = "robert", LineageId = "ln-iso" },
            new Character("ivo", "Ivo") { MotherId = "clara" },
            new Character("paul", "Paul") { AdoptiveParentIds = new[] { "robert" }, LineageId = "ln-capet" },
        };
    }
}
