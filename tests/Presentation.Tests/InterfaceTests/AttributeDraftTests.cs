// AttributeDraftTests.cs
//
// WHAT: the checks of the attribute window (AttributeDraft): a name is
// needed, colours must be "#rrggbb", a number scale needs two numbers with
// the high end above the low end; editing keeps the attribute's and the
// choices' IDs (so provinces keep their values) and their extra fields.

using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Presentation.Interface;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class AttributeDraftTests
{
    [Fact]
    public void A_new_category_gets_palette_colours_and_builds()
    {
        AttributeDraft draft = new AttributeDraft { Name = "  Culture " };
        draft.AddChoice().Name = "Breton";
        draft.AddChoice().Name = "Norman";
        Assert.NotEqual(draft.Choices[0].ColourText, draft.Choices[1].ColourText);
        Assert.Null(draft.FindProblem());

        AttributeDefinition built = draft.Build(null);
        Assert.Equal("Culture", built.Name);
        Assert.Equal(AttributeKind.Category, built.Kind);
        Assert.StartsWith(StableIds.AttributePrefix, built.Id);
        Assert.StartsWith(StableIds.ChoicePrefix, built.Choices[0].Id);
        Assert.Equal("Norman", built.Choices[1].Name);
    }

    [Fact]
    public void Mistakes_are_explained()
    {
        AttributeDraft draft = new AttributeDraft { Name = " " };
        Assert.Equal("Give the attribute a name.", draft.FindProblem());

        draft.Name = "Culture";
        draft.AddChoice().ColourText = "blue";
        Assert.Contains("is not a colour", draft.FindProblem());
        Assert.Throws<System.InvalidOperationException>(() => draft.Build(null));

        draft.Kind = AttributeKind.Number;
        draft.LowText = "100";
        draft.HighText = "10";
        Assert.Equal("The high end must be above the low end.", draft.FindProblem());
        draft.HighText = "lots";
        Assert.Contains("must be numbers", draft.FindProblem());
        draft.HighText = "1000,5";
        Assert.Null(draft.FindProblem());
        Assert.Equal(1000.5, draft.Build(null).Scale!.High);

        draft.Kind = AttributeKind.YesNo;
        draft.NoColourText = "#12345";
        Assert.Contains("no colour", draft.FindProblem());

        draft.Kind = AttributeKind.Text;
        Assert.Null(draft.FindProblem());
    }

    [Fact]
    public void Editing_keeps_ids_and_extra_fields()
    {
        ExtraFields extras = new ExtraFields(new[] { new System.Collections.Generic.KeyValuePair<string, string>("icon", "\"star\"") });
        AttributeDefinition culture = AttributeDefinition.MakeCategory("at-c", "Culture", new[]
        {
            new CategoryChoice("ch-b", "Breton", new MapColour(1, 2, 3), extras),
        }, extras);

        AttributeDraft draft = AttributeDraft.From(culture);
        Assert.True(draft.IsEditing);
        Assert.Equal("#010203", draft.Choices[0].ColourText);
        draft.Choices[0].Name = "Brezhoneg";
        draft.AddChoice().Name = "Gallo";

        AttributeDefinition changed = draft.Build(culture);
        Assert.Equal("at-c", changed.Id);
        Assert.Equal("ch-b", changed.Choices[0].Id);
        Assert.Equal("Brezhoneg", changed.Choices[0].Name);
        Assert.Same(extras, changed.Extras);
        Assert.Same(extras, changed.Choices[0].Extras);
        Assert.Equal(2, changed.Choices.Count);
    }
}
