// MapValidatorFeatures.cs
//
// WHAT: the part of MapValidator ("partial class": one class written in
// several files) that checks the rivers and cities of a map (step 7b):
//   - their IDs are non-empty and unique in the whole map;
//   - their positions are real, finite numbers;
//   - a river's recipe follows the same rules as a border's;
//   - their extra fields (from newer versions) are valid and do not reuse
//     the name of a known field.
// A river's line length and channel width are already guaranteed by the
// model (River.cs refuses wrong ones).

using System.Collections.Generic;

using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Storage.FormatAndVersions;

/// <summary>River and city checks of <see cref="MapValidator"/> (see the file header).</summary>
public static partial class MapValidator
{
    private static void CheckFeatures(MapFeatures features, Dictionary<string, string> placeOfId, List<string> problems)
    {
        for (int i = 0; i < features.Rivers.Count; i++)
        {
            River river = features.Rivers[i];
            string where = Place(FieldNames.Rivers, i, river.Id);
            CheckId(river.Id, where, placeOfId, problems);
            foreach (Position position in river.Line)
            {
                CheckFinite(position, where, problems);
            }

            if (river.Recipe != null)
            {
                CheckRecipe(river.Recipe, where + ", recipe", problems);
                CheckExtras(river.Recipe.Extras, FieldNames.KnownInRecipe, where + ", recipe", problems);
            }

            CheckExtras(river.Extras, FieldNames.KnownInRiver, where, problems);
        }

        for (int i = 0; i < features.Cities.Count; i++)
        {
            City city = features.Cities[i];
            string where = Place(FieldNames.Cities, i, city.Id);
            CheckId(city.Id, where, placeOfId, problems);
            CheckFinite(city.Position, where, problems);
            CheckExtras(city.Extras, FieldNames.KnownInCity, where, problems);
        }
    }
}
