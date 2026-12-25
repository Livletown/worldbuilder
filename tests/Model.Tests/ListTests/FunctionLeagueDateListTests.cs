// FunctionLeagueDateListTests.cs
//
// WHAT: what the lists of functions, leagues, dates and name lists do with
// several objects at once (0.59.0): remove and paste, each one undo step,
// what a copy keeps, and the folders of name lists.

using System.Linq;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.ListFolders;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Time;
using Xunit;

namespace Worldbuilder.Model.Tests.ListTests;

public sealed class FunctionLeagueDateListTests
{
    [Fact]
    public void Functions_are_pasted_without_holders_and_one_head_at_most()
    {
        MapEditor editor = new MapEditor();
        editor.Execute(new AddCharacterCommand(new Character("ch-1", "Hugh")));
        editor.Execute(new AddFunctionCommand(new StateFunction("fn-king", "st-a", "King") { IsHeadOfState = true }));
        editor.Execute(new AddFunctionCommand(new StateFunction("fn-peer", "st-a", "Peer") { Seats = 12 }));
        editor.Execute(new AddHoldingCommand(new Holding("hd-1", "ch-1", "fn-king")));
        StateFunction[] copied = editor.Characters.Functions.ToArray();

        PasteFunctionsCommand same = new PasteFunctionsCommand(copied, "st-a");
        Assert.True(editor.Execute(same).WasDone);
        StateFunction copy = editor.Characters.FindFunction(same.NewIds["fn-king"])!;
        Assert.Equal("King (copy)", copy.Name);
        Assert.False(copy.IsHeadOfState);
        Assert.Empty(editor.Characters.HoldingsOf(copy.Id));

        Assert.True(editor.Execute(new PasteFunctionsCommand(copied, "st-b")).WasDone);
        Assert.Equal("King", editor.Characters.HeadOf("st-b")!.Name);
        Assert.Equal(12, editor.Characters.FunctionsOf("st-b")[1].Seats);

        Assert.True(editor.Execute(new RemoveFunctionsCommand(new[] { "fn-king", "fn-peer", "fn-gone" })).WasDone);
        Assert.Empty(editor.Characters.Holdings);
        Assert.False(editor.Execute(new RemoveFunctionsCommand(new[] { "fn-king" })).WasDone);
        editor.Undo();
        Assert.Single(editor.Characters.Holdings);
        Assert.Equal(6, editor.Characters.Functions.Count);
    }

    [Fact]
    public void Leagues_are_pasted_with_the_members_the_map_has()
    {
        RelationKind alliance = new RelationKind("rk-1", "Alliance", new MapColour(1, 2, 3));
        CharacterBook source = CharacterBook.Empty.WithRelationKind(alliance)
            .WithLeague(new League("lg-1", "Hansa", "rk-1", new[] { new LeagueMember("st-a") { Span = new DatedSpan(1200, null) }, new LeagueMember("st-b") }));
        MapEditor editor = new MapEditor();
        PasteLeaguesCommand paste = new PasteLeaguesCommand(new[] { "lg-1", "lg-gone" }, source, new[] { "st-a" });
        Assert.True(editor.Execute(paste).WasDone);
        League copy = Assert.Single(editor.Characters.Leagues);
        Assert.Equal("Hansa", copy.Name);
        Assert.Equal(1200, Assert.Single(copy.Members).Span.Start);
        Assert.Equal("Alliance", editor.Characters.FindRelationKind(copy.KindId)!.Name);  // brought along

        // A map with a kind of the same name uses its own.
        MapEditor other = new MapEditor();
        other.Execute(new AddRelationKindCommand(new RelationKind("rk-9", "alliance", new MapColour(1, 2, 3))));
        other.Execute(new PasteLeaguesCommand(new[] { "lg-1" }, source, new[] { "st-a" }));
        other.Execute(new PasteLeaguesCommand(new[] { "lg-1" }, source, new[] { "st-a" }));
        Assert.Single(other.Characters.RelationKinds);
        Assert.Equal(new[] { "Hansa", "Hansa (copy)" }, other.Characters.Leagues.Select(league => league.Name));
        Assert.All(other.Characters.Leagues, league => Assert.Equal("rk-9", league.KindId));
        Assert.True(other.Execute(new RemoveLeaguesCommand(other.Characters.Leagues.Select(league => league.Id).ToList())).WasDone);
        Assert.Empty(other.Characters.Leagues);
        Assert.Equal("Remove 2 leagues", other.Undo());
        Assert.Equal(2, other.Characters.Leagues.Count);
    }

    [Fact]
    public void Dates_are_pasted_at_the_next_free_number_and_deleted_together()
    {
        MapEditor editor = new MapEditor();
        editor.Execute(new AddDateCommand(new HistoryDate("dt-1", "Year 1066", 1066)));
        editor.Execute(new AddDateCommand(new HistoryDate("dt-2", "Year 1067", 1067)));
        editor.Execute(new AddDateCommand(new HistoryDate("dt-3", "The end", 1e300)));
        PasteDatesCommand paste = new PasteDatesCommand(editor.Timed.Timeline.Dates);
        Assert.True(editor.Execute(paste).WasDone);
        Timeline after = editor.Timed.Timeline;
        Assert.Equal(6, after.Dates.Count);
        Assert.Equal(1068, after.Find(paste.NewIds["dt-1"])!.Order);
        Assert.Equal("Year 1066 (copy)", after.Find(paste.NewIds["dt-1"])!.Label);
        Assert.Equal(1069, after.Find(paste.NewIds["dt-2"])!.Order);

        editor.ShowDate("dt-1");
        Assert.True(editor.Execute(new DeleteDatesCommand(new[] { "dt-1", "dt-2", "dt-gone" })).WasDone);
        Assert.Null(editor.ShownDateId);
        Assert.Equal(4, editor.Timed.Timeline.Dates.Count);
        editor.Undo();
        Assert.Equal(6, editor.Timed.Timeline.Dates.Count);
        Assert.False(editor.Execute(new DeleteDatesCommand(new[] { "dt-gone" })).WasDone);
    }

    [Fact]
    public void A_name_list_stays_in_its_folder_when_renamed()
    {
        FolderBook folders = FolderBook.Empty.WithFolder(new ListFolder("fd-1", FolderLists.NameLists, "North")).WithPlaced(new[] { "Runian" }, "fd-1");
        NameLibrary library = NameLibrary.Empty.WithList(NameList.Empty("Runian")).WithList(NameList.Empty("Elven")).WithFolders(folders);
        NameLibrary renamed = library.WithListRenamed("runian", "Old Runian")!;
        Assert.Equal("fd-1", renamed.Folders.PlaceOf("Old Runian"));
        Assert.Null(renamed.Folders.PlaceOf("Runian"));
        NameLibrary recased = library.WithListRenamed("Runian", "RUNIAN")!;
        Assert.Equal("fd-1", recased.Folders.PlaceOf("RUNIAN"));
        NameLibrary removed = library.WithoutList("runian").WithNameShares(1, 2).WithDefaultList("");
        Assert.Null(removed.Folders.PlaceOf("Runian"));
        Assert.Single(removed.Folders.Folders);
        Assert.Equal(new[] { "Runian", "Elven" }, removed.WithListAt(NameList.Empty("Runian"), 0).ListNames());
    }
}
