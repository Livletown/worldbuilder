// FamilySetFounders.cs
//
// WHAT: another part of the FamilySetGenerator class ("partial class": one
// class written in several files to keep each file short): the founding
// couple, lineage and character values of each NEW family (the families of
// chosen ancestors: FamilySetAncestors.cs). Names: LineageNamer.cs.
//
// THE FIRST WEDDINGS are spread over half the span of the marriage ages
// (inferred): all on the same day would look odd, but families that begin
// too far apart would have no grown-up children at the same time to marry.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Generators;

/// <summary>Makes several families that marry into each other (see FamilySetGenerator.cs).</summary>
public sealed partial class FamilySetGenerator
{
    // Step 1 of FamilySetGenerator.cs: one founding couple for each family.
    private List<Couple> MakeFoundingCouples()
    {
        LineageNamer namer = new LineageNamer(request, random);
        List<Couple> couples = new List<Couple>();
        List<Lineage> lineages = new List<Lineage>();
        int count = Math.Clamp(request.Families, 0, FamilySetRequest.MostFamilies - families.Count);  // beside the ancestors' families
        int coloursUsed = families.Count;  // the ancestors' new dynasties took the first ones (AncestorCouples.cs)
        int spread = (settings.MarriageAgeMax - settings.MarriageAgeMin) / 2;
        Sex founderSex = request.Rule == LineageRule.Mother ? Sex.Female : Sex.Male;
        Sex spouseSex = founderSex == Sex.Male ? Sex.Female : Sex.Male;
        for (int index = 0; index < count; index++)
        {
            double married = request.Start + random.Between(0, spread);
            string lineageId = StableIds.NewLineageId();
            List<CharacterValue> values = DrawValues();
            Character founder = people.MakeGrownUp(book, founderSex, married, null, values);
            Lineage lineage = new Lineage(lineageId, namer.NameFor(book, founder, BirthOf(founder)), LineageNamer.ColourOf(request.Colours, coloursUsed + index))
            {
                Label = request.Label,
                Rule = request.Rule,
                Founded = new CharacterDate(married, ""),
            };
            founder = founder with { LineageId = lineageId };
            Character spouse = people.MakeGrownUp(book, spouseSex, married, null, values);
            BeginFamily(new FamilyOfSet(lineage, founder.Id, true), values);
            lineages.Add(lineage);
            Add(founder);
            Add(spouse);
            couples.Add(AddMarriage(founder, spouse, married, out _));
        }

        // The lineages join the book first: the founders name them.
        if (namer.Note.Length > 0)
        {
            people.AddNote(namer.Note);
        }

        book = book.WithMany(new List<Character>(), new List<Marriage>(), lineages);
        return couples;
    }

    // The values of one family: the choices picked, or one drawn at random.
    // A value whose attribute or choice is no longer in the map is left out.
    private List<CharacterValue> DrawValues()
    {
        List<CharacterValue> values = new List<CharacterValue>();
        foreach (FamilySetValue wanted in request.Values)
        {
            AttributeDefinition? attribute = book.FindCharacterAttribute(wanted.AttributeId);
            if (attribute == null || attribute.Choices.Count == 0)
            {
                continue;
            }

            string choiceId = wanted.ChoiceId ?? attribute.Choices[random.NextBelow(attribute.Choices.Count)].Id;
            if (attribute.FindChoice(choiceId) != null)
            {
                values.Add(new CharacterValue(attribute.Id, null, AttributeValue.FromChoice(choiceId)));
            }
        }

        return values;
    }
}
