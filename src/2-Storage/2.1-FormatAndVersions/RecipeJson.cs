// RecipeJson.cs
//
// WHAT: reads and writes a "recipe" (how a line was generated from a rough
// line drawn by the user: guide, style, style version, roughness, seed;
// decision 8b), for a border and (since step 7b, format 1.4) for a river.
//
// WHY A SEPARATE FILE: borders and rivers write their recipes exactly the
// same way, so the code is written once, here.

using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;

using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Storage.FormatAndVersions;

/// <summary>Reads and writes recipes (see the file header).</summary>
internal static class RecipeJson
{
    /// <summary>
    /// Reads the optional "recipe" of a border or (step 7b) of a river.
    /// </summary>
    /// <param name="item">The border or river.</param>
    /// <param name="ownerId">The border's or river's ID.</param>
    /// <param name="problems">Where problems are added.</param>
    /// <returns>The recipe, or null when there is none.</returns>
    public static BorderRecipe? Read(JsonFieldReader item, string ownerId, List<string> problems)
    {
        JsonObject? recipeObject = item.OptionalObject(FieldNames.Recipe);
        if (recipeObject == null)
        {
            return null;
        }

        JsonFieldReader recipe = new JsonFieldReader(recipeObject, JsonFieldReader.Join(item.Path, FieldNames.Recipe), problems);
        return new BorderRecipe(
            ownerId,
            recipe.Positions(FieldNames.Guide),
            recipe.Text(FieldNames.Style),
            recipe.WholeNumber(FieldNames.StyleVersion),
            recipe.Number(FieldNames.Roughness),
            recipe.WholeNumber(FieldNames.Seed),
            recipe.Extras(FieldNames.KnownInRecipe));
    }

    /// <summary>Writes the "recipe" of a border or (step 7b) of a river; nothing when null.</summary>
    /// <param name="writer">The JSON writer, inside the border or river.</param>
    /// <param name="recipe">The recipe, or null.</param>
    public static void Write(Utf8JsonWriter writer, BorderRecipe? recipe)
    {
        if (recipe == null)
        {
            return;
        }

        writer.WriteStartObject(FieldNames.Recipe);
        MapJsonWriter.WritePositions(writer, FieldNames.Guide, recipe.Guide);
        writer.WriteString(FieldNames.Style, recipe.StyleName);
        writer.WriteNumber(FieldNames.StyleVersion, recipe.StyleVersion);
        writer.WriteNumber(FieldNames.Roughness, recipe.Roughness);
        writer.WriteNumber(FieldNames.Seed, recipe.Seed);
        MapJsonWriter.WriteExtras(writer, recipe.Extras);
        writer.WriteEndObject();
    }
}
