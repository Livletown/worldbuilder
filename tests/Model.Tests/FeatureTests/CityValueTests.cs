// CityValueTests.cs
//
// WHAT: tests of attribute values on cities (step 10c): a city takes a
// value of any attribute except a group family, in one undo step; a value
// set while a date is shown holds from that date on; a missing city is
// refused; and the saved picture keeps the values of existing cities only.
//
// WHY: cities share the provinces' attributes, with their values in the
// same book (SetCityValueCommand.cs), so every rule of province values
// must hold for them too.

using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Tests.AttributeTests;
using Worldbuilder.Model.Time;
using Xunit;
using Map = Worldbuilder.Model.MapDocument.MapDocument;

namespace Worldbuilder.Model.Tests.FeatureTests;

public sealed class CityValueTests
{
    private static readonly AttributeValue Breton = AttributeValue.FromChoice("ch-breton");
    private static readonly AttributeValue Norman = AttributeValue.FromChoice("ch-norman");

    // An editor with the culture attribute and two cities.
    private static MapEditor TwoCities()
    {
        MapEditor editor = new MapEditor();
        Assert.True(editor.Execute(new CreateAttributeCommand(AttributeBookTests.Culture())).WasDone);
        Assert.True(editor.Execute(new AddCityCommand(new City("ct-kemper", "Kemper", new Position(10, 20)))).WasDone);
        Assert.True(editor.Execute(new AddCityCommand(new City("ct-brest", "Brest", new Position(30, 20)))).WasDone);
        return editor;
    }

    private static SetCityValueCommand Set(MapEditor editor, AttributeValue? value, params string[] cityIds)
    {
        return new SetCityValueCommand("at-culture", cityIds, value, editor.Features);
    }

    [Fact]
    public void Several_cities_take_one_value_in_one_undo_step()
    {
        MapEditor editor = TwoCities();
        int steps = editor.History.UndoCount;

        CommandResult result = editor.Execute(Set(editor, Breton, "ct-kemper", "ct-brest"));

        Assert.True(result.WasDone);
        Assert.Equal("Set city value", result.CommandName);
        Assert.Equal(steps + 1, editor.History.UndoCount);
        Assert.Equal(Breton, editor.Attributes.ValueOf("at-culture", "ct-kemper"));
        Assert.Equal(Breton, editor.Attributes.ValueOf("at-culture", "ct-brest"));
        editor.Undo();
        Assert.Null(editor.Attributes.ValueOf("at-culture", "ct-kemper"));
        editor.Redo();
        Assert.True(editor.Execute(Set(editor, null, "ct-brest")).WasDone);
        Assert.Null(editor.Attributes.ValueOf("at-culture", "ct-brest"));
        Assert.Equal(Breton, editor.Attributes.ValueOf("at-culture", "ct-kemper"));
    }

    [Fact]
    public void A_value_set_at_a_date_holds_from_then_on()
    {
        MapEditor editor = TwoCities();
        Assert.True(editor.Execute(Set(editor, Breton, "ct-kemper")).WasDone);
        Assert.True(editor.Execute(new AddDateCommand(new HistoryDate("dt-1066", "Year 1066", 1066))).WasDone);
        editor.ShowDate("dt-1066");

        Assert.True(editor.Execute(Set(editor, Norman, "ct-kemper")).WasDone);

        Assert.Equal(Norman, editor.Attributes.ValueOf("at-culture", "ct-kemper"));
        editor.ShowDate(null);
        Assert.Equal(Breton, editor.Attributes.ValueOf("at-culture", "ct-kemper"));
        Map saved = editor.ToDocument();
        Assert.Equal(Norman, saved.Time.StateAt("dt-1066").ValueOf("at-culture", "ct-kemper"));
    }

    [Fact]
    public void Missing_cities_group_families_and_wrong_values_are_refused()
    {
        MapEditor editor = TwoCities();
        Assert.True(editor.Execute(new CreateAttributeCommand(GroupFamilyTests.Geography())).WasDone);

        Assert.False(editor.Execute(Set(editor, Breton, "ct-nowhere")).WasDone);
        Assert.False(editor.Execute(Set(editor, AttributeValue.FromNumber(3), "ct-kemper")).WasDone);
        Assert.False(editor.Execute(new SetCityValueCommand("at-missing", new[] { "ct-kemper" }, Breton, editor.Features)).WasDone);
        string familyId = editor.Attributes.Attributes[1].Id;
        Assert.False(editor.Execute(new SetCityValueCommand(familyId, new[] { "ct-kemper" }, null, editor.Features)).WasDone);
        Assert.Throws<System.ArgumentException>(() => new SetCityValueCommand("at-culture", new List<string>(), Breton, editor.Features));
    }

    [Fact]
    public void The_saved_picture_keeps_only_values_of_cities_that_exist()
    {
        MapEditor editor = TwoCities();
        Assert.True(editor.Execute(Set(editor, Breton, "ct-kemper", "ct-brest")).WasDone);
        Assert.True(editor.Execute(new DeleteCityCommand("ct-brest")).WasDone);

        Map saved = editor.ToDocument();
        Assert.Equal(Breton, saved.Attributes.ValueOf("at-culture", "ct-kemper"));
        Assert.Null(saved.Attributes.ValueOf("at-culture", "ct-brest"));

        // Undo brings the city back WITH its value (the book kept it).
        editor.Undo();
        Assert.Equal(Breton, editor.ToDocument().Attributes.ValueOf("at-culture", "ct-brest"));
    }

    [Fact]
    public void Deleting_a_choice_an_attribute_or_a_date_also_clears_city_values()
    {
        MapEditor editor = TwoCities();
        Assert.True(editor.Execute(Set(editor, Breton, "ct-kemper")).WasDone);
        Assert.True(editor.Execute(Set(editor, Norman, "ct-brest")).WasDone);
        Assert.True(editor.Execute(new AddDateCommand(new HistoryDate("dt-1066", "Year 1066", 1066))).WasDone);
        editor.ShowDate("dt-1066");
        Assert.True(editor.Execute(Set(editor, Breton, "ct-brest")).WasDone);
        editor.ShowDate(null);

        // The date goes, with the city's change made at it.
        Assert.True(editor.Execute(new DeleteDateCommand("dt-1066")).WasDone);
        Assert.Equal(0, editor.Timed.Log.CountAt("dt-1066"));

        // The choice "Norman" goes: Brest loses its value.
        AttributeDefinition culture = editor.Attributes.Find("at-culture")!;
        AttributeDefinition onlyBreton = culture.WithChoices(new[] { culture.Choices[0] });
        Assert.True(editor.Execute(new ChangeAttributeCommand(onlyBreton)).WasDone);
        Assert.Null(editor.Attributes.ValueOf("at-culture", "ct-brest"));
        Assert.Equal(Breton, editor.Attributes.ValueOf("at-culture", "ct-kemper"));

        // The attribute goes: no city value is left, and the map still saves.
        Assert.True(editor.Execute(new DeleteAttributeCommand("at-culture")).WasDone);
        Map saved = editor.ToDocument();
        Assert.Empty(saved.Attributes.Attributes);
        editor.Undo();
        Assert.Equal(Breton, editor.ToDocument().Attributes.ValueOf("at-culture", "ct-kemper"));
    }

    [Fact]
    public void A_map_refuses_a_value_of_a_city_that_does_not_exist()
    {
        AttributeBook book = AttributeBook.Empty.WithNewAttribute(AttributeBookTests.Culture()).WithValue("at-culture", "ct-gone", Breton);
        Assert.Throws<System.ArgumentException>(() => new Map(new List<MapPoint>(), new List<Border>(), new List<Model.TerrainStyles.BorderRecipe>(),
            new List<Province>(), null, null, book));

        MapFeatures withCity = MapFeatures.Empty.WithCity(new City("ct-gone", "Back", new Position(0, 0)));
        Map map = new Map(new List<MapPoint>(), new List<Border>(), new List<Model.TerrainStyles.BorderRecipe>(),
            new List<Province>(), null, null, book, withCity);
        Assert.Equal(Breton, map.Attributes.ValueOf("at-culture", "ct-gone"));
    }
}
