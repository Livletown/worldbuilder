// ClaimTests.cs
//
// WHAT: claims on offices (Claim.cs) in the book and through their commands (ClaimCommands.cs), and
// two commands for several people at once: holders of one seat (HoldingDates.StartsForNewHolders)
// and members of a dynasty (JoinLineageCommand).

using System;
using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.MapDocument;
using Xunit;

namespace Worldbuilder.Model.Tests.CharacterTests;

public sealed class ClaimTests
{
    private static CharacterBook Book()
    {
        Character father = new Character("ch-f", "Osric") { Birth = new CharacterDate(1000, ""), Death = new CharacterDate(1050, "") };
        Character son = new Character("ch-s", "Edwin") { FatherId = "ch-f", Birth = new CharacterDate(1030, ""), Death = new CharacterDate(1070, "") };
        Character other = new Character("ch-o", "Hugh") { Birth = new CharacterDate(1010, "") };
        return CharacterBook.Empty.WithFunction(new StateFunction("fn", "st", "King")).WithMany(new[] { father, son, other }, new List<Marriage>());
    }

    private static CharacterBook Done(ICharacterCommand command, CharacterBook book)
    {
        CharacterEdit edit = command.Apply(book);
        Assert.Null(edit.RefusalReason);
        return edit.Book!;
    }

    [Fact]
    public void Claims_are_added_changed_and_removed()
    {
        Claim first = new Claim("cl-1", "ch-s", "fn") { Start = 1050, IsLawful = true };
        CharacterBook book = Done(new AddClaimsCommand(new[] { first, new Claim("cl-2", "ch-o", "fn") { Start = 1040 } }), Book());
        Assert.Equal(new[] { "cl-2", "cl-1" }, book.ClaimsOn("fn").Select(claim => claim.Id));  // earliest first
        Assert.Empty(book.Holdings);  // a claimant rules nothing
        Assert.Equal(1070, first.LastNumber(book.Find("ch-s")!));

        book = Done(new ChangeClaimCommand(first with { End = 1060 }), book);
        Assert.Equal(1060, book.Claims.Single(claim => claim.Id == "cl-1").End);
        Assert.NotNull(new ChangeClaimCommand(first with { End = 1020 }).Apply(book).RefusalReason);  // ends before it starts
        Assert.NotNull(new ChangeClaimCommand(new Claim("cl-9", "ch-s", "fn")).Apply(book).RefusalReason);
        Assert.Single(Done(new RemoveClaimCommand("cl-1"), book).Claims);
        Assert.NotNull(new AddClaimsCommand(new[] { new Claim("cl-3", "ch-gone", "fn") }).Apply(book).RefusalReason);
    }

    [Fact]
    public void A_claim_goes_with_its_person_or_its_office()
    {
        CharacterBook book = Book().WithClaims(new[] { new Claim("cl-1", "ch-s", "fn"), new Claim("cl-2", "ch-o", "fn") });
        Assert.Single(Done(new RemoveCharacterCommand("ch-s"), book).Claims);
        Assert.Empty(Done(new RemoveFunctionCommand("fn"), book).Claims);
    }

    [Fact]
    public void Holders_added_together_follow_each_other_only_when_there_is_one_seat()
    {
        CharacterBook book = Book();
        Assert.Equal(new (string, double?)[] { ("ch-f", 1020), ("ch-o", 1050), ("ch-s", 1050) },
            HoldingDates.StartsForNewHolders(book, "fn", 1020, new[] { "ch-s", "ch-o", "ch-f" }));  // nobody knows when ch-o dies
        CharacterBook council = book.WithFunctionChanged(book.FindFunction("fn")! with { Seats = 5 });
        Assert.All(HoldingDates.StartsForNewHolders(council, "fn", 1020, new[] { "ch-s", "ch-f" }), start => Assert.Equal(1020, start.Start));
    }

    [Fact]
    public void Several_people_join_a_dynasty_with_their_descendants()
    {
        CharacterBook book = Book().WithLineage(new Lineage("ln", "Alding", new MapColour(1, 2, 3)));
        book = Done(new JoinLineageCommand(new[] { "ch-f", "ch-o" }, "ln", DescendantsChoice.Follow), book);
        Assert.Equal(3, book.MembersOf("ln").Count);
        Assert.Throws<ArgumentException>(() => new JoinLineageCommand(new[] { "" }, "ln", DescendantsChoice.Stay));
    }
}
