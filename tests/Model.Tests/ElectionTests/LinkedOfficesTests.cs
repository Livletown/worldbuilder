// LinkedOfficesTests.cs
//
// WHAT: elections and the offices of a state: the office gives the name and the
// seats; missing offices are made with the country, in one undo step.

using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.Examples;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.MapElections;
using Xunit;

namespace Worldbuilder.Model.Tests.ElectionTests;

/// <summary>Tests of LinkedOffices and CreateOfficesCommand (see the file header).</summary>
public sealed class LinkedOfficesTests
{
    /// <summary>A linked election has the name and the seats of its office, whatever is written in it.</summary>
    [Fact]
    public void The_office_gives_the_name_and_the_seats()
    {
        MapEditor editor = ExampleWorld.Build();
        Society society = ReadySocieties.Make(0, "Valmere", 1900, 1950, 3);
        society = society with { Elections = new[] { society.Elections[0] with { OfficeId = "fn-council" }, society.Elections[1] } };
        Society read = LinkedOffices.WithTheirSeats(society, editor.Characters);
        Assert.Equal(("Great Council", 40), (read.Elections[0].Name, read.Elections[0].Laws[0].Seats));
        Assert.Equal(society.Elections[1].Name, read.Elections[1].Name);
        Assert.Equal(new[] { society.Elections[1].Id }, LinkedOffices.WithoutOffice(society, editor.Characters).ConvertAll(one => one.Id));
        Assert.Equal(new[] { "fn-king" }, LinkedOffices.FreeOffices(society, editor.Characters, "st-valmere").ConvertAll(one => one.Id));
    }

    /// <summary>The offices and the links are one undo step; one who is elected alone where nobody rules is the ruler.</summary>
    [Fact]
    public void Missing_offices_are_made_in_one_step()
    {
        MapEditor editor = ExampleWorld.Build();
        editor.Execute(new RemoveFunctionsCommand(new[] { "fn-prince" }));
        int offices = editor.Characters.Functions.Count;
        Society society = ReadySocieties.Make(0, "Estval", 1900, 1950, 3) with { StateId = "st-estval" };
        Assert.True(editor.Execute(new CreateOfficesCommand("Add country", society, society.Elections.Select(one => one.Id))).WasDone);
        List<StateFunction> made = editor.Characters.FunctionsOf("st-estval");
        Assert.Equal(new[] { ("Parliament", 300, false), ("President", 1, true) }, made.ConvertAll(one => (one.Name, one.Seats, one.IsHeadOfState)));
        Assert.Equal(made.ConvertAll(one => (string?)one.Id), editor.Societies.Societies[0].Elections.Select(one => one.OfficeId));
        editor.Undo();
        Assert.Equal(offices, editor.Characters.Functions.Count);
        Assert.Empty(editor.Societies.Societies);
        editor.Redo();
        Assert.Equal(offices + 2, editor.Characters.Functions.Count);
        Assert.Single(editor.Societies.Societies);
    }

    /// <summary>A country given to a state: elections find the offices with their name, and leave those of another state.</summary>
    [Fact]
    public void Offices_of_the_same_name_are_found()
    {
        MapEditor editor = ExampleWorld.Build();
        editor.Execute(new AddFunctionCommand(new StateFunction("fn-parliament", "st-estval", "parliament") { Seats = 30 }));
        Society society = ReadySocieties.Make(0, "Estval", 1900, 1950, 3);
        Society moved = LinkedOffices.InState(society, editor.Characters, "st-estval");
        Assert.Equal(new[] { "fn-parliament", null }, moved.Elections.Select(one => one.OfficeId));
        Assert.All(LinkedOffices.InState(moved, editor.Characters, "st-valmere").Elections, one => Assert.Null(one.OfficeId));
        Assert.All(LinkedOffices.InState(moved, editor.Characters, null).Elections, one => Assert.Null(one.OfficeId));
    }

    /// <summary>The new election of an office: its seats, the same voters as the others.</summary>
    [Fact]
    public void An_office_gets_an_election_that_can_run()
    {
        Society society = ReadySocieties.Make(0, "Estval", 1900, 1950, 3);
        OfficeElection mayor = LinkedOffices.ElectionFor(society, new StateFunction("fn-mayor", "st-estval", "Mayor"));
        Assert.Equal(("Mayor", "fn-mayor", false), (mayor.Name, mayor.OfficeId, mayor.Governs));
        Assert.True(mayor.Laws[0].HasOneWinner);
        Assert.Equal(society.Elections[^1].Laws[^1].WhoVotes, mayor.Laws[0].WhoVotes);
        Assert.Empty(SocietyCheck.Problems(SocietyEditing.WithElection(society, mayor)));
        Assert.True(LinkedOffices.IsUsuallyElected(new StateFunction("fn-1", "st-1", "President of the Republic")));
        Assert.False(LinkedOffices.IsUsuallyElected(new StateFunction("fn-1", "st-1", "King")));
    }
}
