// FamilySetFounders.cs
//
// WHAT: another part of the FamilySetGenerator class ("partial class": one
// class written in several files to keep each file short): the founding
// couple, lineage, name and character values of each family.
//
// THE NAME OF A FAMILY: a lineage name from the name list its founder would
// use (the list of the family's culture, else the default one), that no
// lineage of the map bears yet. When the list has none left, the family is
// named after its founder ("House of Aldric"), and a note says so.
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
        HashSet<string> namesTaken = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (Lineage lineage in book.Lineages)
        {
            namesTaken.Add(lineage.Name);
        }

        List<Couple> couples = new List<Couple>();
        int count = Math.Clamp(request.Families, FamilySetRequest.FewestFamilies, FamilySetRequest.MostFamilies);
        int spread = (settings.MarriageAgeMax - settings.MarriageAgeMin) / 2;
        Sex founderSex = request.Rule == LineageRule.Mother ? Sex.Female : Sex.Male;
        Sex spouseSex = founderSex == Sex.Male ? Sex.Female : Sex.Male;
        for (int index = 0; index < count; index++)
        {
            double married = request.Start + random.Between(0, spread);
            string lineageId = StableIds.NewLineageId();
            List<CharacterValue> values = DrawValues();
            valuesByLineage[lineageId] = values;
            Character founder = people.MakeGrownUp(book, founderSex, married, null, values);
            Lineage lineage = new Lineage(lineageId, LineageNameFor(founder, namesTaken), ColourOf(index))
            {
                Label = request.Label,
                Rule = request.Rule,
                Founded = new CharacterDate(married, ""),
            };
            founder = founder with { LineageId = lineageId };
            Character spouse = people.MakeGrownUp(book, spouseSex, married, null, values);
            families.Add(new FamilyOfSet(lineage, founder.Id));
            Add(founder);
            Add(spouse);
            couples.Add(AddMarriage(founder, spouse, married, out _));
        }

        // The lineages join the book first: the founders name them.
        List<Lineage> lineages = new List<Lineage>();
        foreach (FamilyOfSet family in families)
        {
            lineages.Add(family.Lineage);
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

    // A lineage name nobody bears yet (see the file header); it is then taken.
    private string LineageNameFor(Character founder, HashSet<string> namesTaken)
    {
        NameListPick pick = request.PickedList != null
            ? NameListChoice.PickedByHand(request.PickedList)
            : NameListChoice.ForCharacter(request.Names, book, founder, BirthOf(founder));
        List<string> free = new List<string>();
        if (pick.List != null)
        {
            foreach (string listed in pick.List.Names(NameKind.LineageName))
            {
                if (!namesTaken.Contains(listed))
                {
                    free.Add(listed);
                }
            }
        }

        string name;
        if (free.Count > 0)
        {
            name = free[random.NextBelow(free.Count)];
        }
        else
        {
            people.AddNote(pick.List == null
                ? "The families have no name of their own: " + pick.Reason
                : "Some families are named after their founder: their name list has no unused lineage name.");
            string first = founder.Name.Length > 0 ? founder.Name : "the founder";
            if (request.Label.Length > 0)
            {
                first = "of " + first;  // "House of Aldric", but "Aldric" alone when no word stands before it
            }

            name = first;
            for (int number = 2; namesTaken.Contains(name); number++)
            {
                name = first + " (" + number.ToString(System.Globalization.CultureInfo.InvariantCulture) + ")";
            }
        }

        namesTaken.Add(name);
        return name;
    }

    // The colour of the family founded at this place in the order.
    private MapColour ColourOf(int index)
    {
        return request.Colours.Count > 0
            ? request.Colours[index % request.Colours.Count]
            : CharacterColours.Of("family " + index.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }
}
