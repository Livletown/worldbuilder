// PutAgainTests.cs (tests of subset 1.20 MapElections)
//
// WHAT: the harder cases of "Put on the map": what the user changed since the
// last time, a party removed, two reforms in one year, two elections for one
// office. Each one once crashed or lost something.

using System;
using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.ElectionRuns;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.Examples;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.MapElections;
using Xunit;

namespace Worldbuilder.Model.Tests.ElectionTests;

/// <summary>Tests of results put on the map again (see the file header).</summary>
public sealed class PutAgainTests
{
    /// <summary>A person whose name or birth the user changed stays; the untouched ones are replaced.</summary>
    [Fact]
    public void People_the_user_changed_are_kept()
    {
        (MapEditor editor, Society society) = World();
        Put(editor, society);
        List<Character> elected = Elected(editor, society);
        editor.Execute(new ChangeCharacterCommand(elected[0] with { Name = "Maud the Loud" }));
        editor.Execute(new ChangeCharacterCommand(elected[1] with { Birth = new CharacterDate(elected[1].Birth.Number - 1, "") }));
        Put(editor, society);
        Assert.Equal("Maud the Loud", editor.Characters.Find(elected[0].Id)?.Name);
        Assert.NotNull(editor.Characters.Find(elected[1].Id));
        Assert.Null(editor.Characters.Find(elected[2].Id));
        Assert.Equal(elected.Count + 2, Elected(editor, society).Count);
    }

    /// <summary>Somebody of the user's own has a party that is removed: the party stays a choice of the attribute.</summary>
    [Fact]
    public void A_removed_party_that_someone_has_stays_a_choice()
    {
        (MapEditor editor, Society society) = World();
        Put(editor, society);
        string attribute = "at-" + society.Id + "-party";
        string party = society.Parties[0].Id;
        editor.Execute(new AddCharacterCommand(new Character("ch-mine", "Mine") { Values = new[] { new CharacterValue(attribute, null, AttributeValue.FromChoice(party)) } }));
        Put(editor, SocietyEditing.WithoutParty(society, party));
        Assert.Equal(party, editor.Characters.Find("ch-mine")!.ValueAt(attribute, 0)?.ChoiceId);
    }

    /// <summary>Two reforms with the same year: two events.</summary>
    [Fact]
    public void Two_reforms_of_one_year_are_two_events()
    {
        (MapEditor editor, Society society) = World();
        ElectionLaw law = society.Elections[0].Laws[0];
        ElectionLaw[] laws = { law, law with { From = 1120 }, law with { From = 1120, Threshold = 4 } };
        society = society with { Elections = new[] { society.Elections[0] with { Laws = laws } } };
        Put(editor, society);
        Assert.Equal(2, editor.TimelineBook.Events.Count(one => one.Title.Contains("reform", StringComparison.Ordinal)));
    }

    /// <summary>A second election for the same office finds no free seat; two offices do not get the same people.</summary>
    [Fact]
    public void Offices_are_never_overfull_and_luck_differs()
    {
        (MapEditor editor, Society society) = World();
        OfficeElection first = society.Elections[0];
        Put(editor, society with { Elections = new[] { first, first with { Id = "el-again", Governs = false } } });
        Assert.All(editor.Characters.Holdings.Where(one => one.FunctionId == "fn-senate"), one => Assert.True(editor.Characters.HoldersAt("fn-senate", one.Start!.Value).Count <= 30));

        editor.Execute(new AddFunctionCommand(new StateFunction("fn-diet", "st-estval", "Diet") { Seats = 30 }));
        Put(editor, society with { Elections = new[] { first, first with { Id = "el-diet", Governs = false, OfficeId = "fn-diet" } } });
        double[] senate = editor.Characters.HoldersAt("fn-senate", 1158).Select(one => one.Birth.Number!.Value).ToArray();
        double[] diet = editor.Characters.HoldersAt("fn-diet", 1158).Select(one => one.Birth.Number!.Value).ToArray();
        Assert.Equal(30, diet.Length);
        Assert.NotEqual(senate, diet);
    }

    private static (MapEditor Editor, Society Society) World()
    {
        MapEditor editor = ExampleWorld.Build();
        editor.Execute(new AddFunctionCommand(new StateFunction("fn-senate", "st-estval", "Senate") { Seats = 30 }));
        Society society = ReadySocieties.Make(0, "Estval", 1100, 1160, 5) with { StateId = "st-estval" };
        return (editor, society with { Elections = new[] { society.Elections[0] with { OfficeId = "fn-senate" } } });
    }

    private static void Put(MapEditor editor, Society society)
    {
        ElectionHistory history = ElectionRun.Of(LinkedOffices.WithTheirSeats(society, editor.Characters), TestContext.Current.CancellationToken);
        CommandResult result = editor.Execute(new PutResultsCommand(history, new ResultsChoice { Provinces = true }, null));
        Assert.True(result.WasDone, result.RefusalReason);
    }

    private static List<Character> Elected(MapEditor editor, Society society)
    {
        return editor.Characters.Characters.Where(one => one.Id.StartsWith("ch-" + society.Id + "-", StringComparison.Ordinal)).ToList();
    }
}
