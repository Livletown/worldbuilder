// ExampleWorldTests.cs
//
// WHAT: checks the example world of File > Demo map: it is made without a
// refusal, opens as a fresh map, and is the same each time.
// WHY: it is the first map a new user sees, and the wiki shows it.

using System.Linq;
using Worldbuilder.Model.Cartography;
using Worldbuilder.Model.Examples;
using Worldbuilder.Model.MapDocument;
using Xunit;

namespace Worldbuilder.Model.Tests.ExamplesTests;

public sealed class ExampleWorldTests
{
    [Fact]
    public void The_example_world_is_whole_and_has_nothing_to_undo()
    {
        MapEditor world = ExampleWorld.Build();
        Assert.Null(world.Undo());  // null: there was nothing
        Assert.InRange(world.Map.ProvinceCount, 30, 60);
        Assert.Equal(4, world.Features.Cities.Count);
        Assert.NotNull(world.Attributes.Find(ExampleWorld.StatesId));
        Assert.NotNull(world.Timed.Timeline.Find(ExampleWorld.BestDateId));

        // Everybody is shown under a name of their own: the two kings called
        // Aldric are told apart by their numbers.
        Assert.Equal(world.Characters.Characters.Count, world.Characters.Characters.Select(world.Characters.WholeNameOf).Distinct().Count());
        Assert.Equal("Aldric II", world.Characters.ShortNameOf(world.Characters.Characters.Single(person => person.Id == "ch-3")));

        // The flag drawn here is the one the state names.
        Assert.Equal(StateFlagName(), Assert.Single(world.Characters.Flags).FileName);
    }

    [Fact]
    public void Its_drawings_are_medieval_and_always_the_same()
    {
        MapEditor world = ExampleWorld.Build();
        Assert.True(world.Cartography.Look.Shown);
        DrawnSymbol[] symbols = world.Cartography.Drawings.OfType<DrawnSymbol>().ToArray();
        Assert.True(symbols.Length > 50);
        Assert.All(symbols, symbol => Assert.Equal(SymbolStyle.Medieval, SymbolKind.Find(symbol.Kind)!.Style));

        DrawnSymbol[] again = ExampleWorld.Build().Cartography.Drawings.OfType<DrawnSymbol>().ToArray();
        Assert.Equal(symbols.Select(symbol => (symbol.Kind, symbol.Place)), again.Select(symbol => (symbol.Kind, symbol.Place)));
    }

    private static string StateFlagName()
    {
        return Worldbuilder.Model.Characters.StateFlag.NameFor(ExampleWorld.Flag.ToArray(), ".svg");
    }
}
