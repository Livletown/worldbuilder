// MapValidatorAttributes.cs
//
// WHAT: the part of MapValidator ("partial class": one class written in
// several files) that checks the attributes of a map (step 7):
//   - attribute, choice, level and group IDs are non-empty and unique in the whole map
//     (docs/file-format.md: "every ID must be unique in the whole file");
//   - their extra fields (from newer versions) are valid and do not reuse
//     the name of a known field.
// The values themselves are checked while reading (ProvinceValuesJson.cs),
// and the model never accepts a value that does not fit its attribute.

using System.Collections.Generic;

using FantasyMap.Model.Attributes;

namespace FantasyMap.Storage.FormatAndVersions;

/// <summary>Attribute checks of <see cref="MapValidator"/> (see the file header).</summary>
public static partial class MapValidator
{
    private static void CheckAttributes(AttributeBook book, Dictionary<string, string> placeOfId, List<string> problems)
    {
        for (int i = 0; i < book.Attributes.Count; i++)
        {
            AttributeDefinition attribute = book.Attributes[i];
            string where = Place(FieldNames.Attributes, i, attribute.Id);
            CheckId(attribute.Id, where, placeOfId, problems);
            CheckExtras(attribute.Extras, FieldNames.KnownInAttribute, where, problems);
            for (int c = 0; c < attribute.Choices.Count; c++)
            {
                CategoryChoice choice = attribute.Choices[c];
                string choiceWhere = where + ", " + Place(FieldNames.Choices, c, choice.Id);
                CheckId(choice.Id, choiceWhere, placeOfId, problems);
                CheckExtras(choice.Extras, FieldNames.KnownInChoice, choiceWhere, problems);
            }

            for (int l = 0; l < attribute.Levels.Count; l++)
            {
                GroupLevel level = attribute.Levels[l];
                string levelWhere = where + ", " + Place(FieldNames.Levels, l, level.Id);
                CheckId(level.Id, levelWhere, placeOfId, problems);
                CheckExtras(level.Extras, FieldNames.KnownInLevel, levelWhere, problems);
            }

            for (int g = 0; g < attribute.Groups.Count; g++)
            {
                ProvinceGroup group = attribute.Groups[g];
                string groupWhere = where + ", " + Place(FieldNames.Groups, g, group.Id);
                CheckId(group.Id, groupWhere, placeOfId, problems);
                CheckExtras(group.Extras, FieldNames.KnownInGroup, groupWhere, problems);
            }
        }
    }
}
