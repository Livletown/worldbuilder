// MapValidatorAttributes.cs
//
// WHAT: the part of MapValidator ("partial class": one class written in
// several files) that checks the attributes of a map (step 7):
//   - attribute and choice IDs are non-empty and unique in the whole map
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
        }
    }
}
