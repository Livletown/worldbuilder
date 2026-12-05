// MapDocument.cs
//
// WHAT: one whole map: its points, borders, border recipes and provinces,
// (since step 6) where its background image is, and (since step 7) its
// attributes and the provinces' values, (since step 7b) its rivers and
// cities, and (since step 9) its history: dates and dated values.
//
// WHY ONE CLASS: everything else in the app (drawing, saving, editing) needs
// "the map" as one thing it can be handed.
//
// WHY IT HAS NO "CHANGE" METHODS: the rules say a map changes ONLY through
// commands (named, undoable actions). Editing happens in MapEditor
// (MapEditor.cs), which makes a new MapDocument whenever one is needed (for
// saving). A document is built once, in full, and is then only read. Lists given to the constructor are copied, so nobody can
// change the map behind its back.
//
// What this class checks: only that every recipe belongs to an existing
// border (one recipe at most per border), and that attribute values belong
// to existing provinces. The full checks (unique IDs, rings
// that close, and so on) are done by the file format's validator (subset 2.1),
// which reports precise messages to the user.

using System;
using System.Collections.Generic;

using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.TerrainStyles;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Model.MapDocument;

/// <summary>
/// One map. Example: <c>MapDocument.CreateEmpty()</c> gives a map with nothing on it.
/// </summary>
public sealed class MapDocument
{
    // Recipes by border ID, for quick lookup ("which recipe made border X?").
    private readonly Dictionary<string, BorderRecipe> recipesByBorderId;

    /// <summary>Creates a map from its parts (all lists are copied).</summary>
    /// <param name="points">Junction points.</param>
    /// <param name="borders">Borders between those points.</param>
    /// <param name="recipes">Recipes, at most one per border. Borders without a recipe are allowed.</param>
    /// <param name="provinces">Provinces, each described by rings of borders.</param>
    /// <param name="extras">Map-level fields from newer file versions (null means none).</param>
    /// <param name="background">The background image to trace over, or null for none.</param>
    /// <param name="attributes">The attributes and the provinces' values, or null for none.</param>
    /// <param name="features">The rivers and cities, or null for none.</param>
    /// <param name="timeline">The history's dates (step 9), or null for none.</param>
    /// <param name="changes">The dated changes of the values (step 9), or null for none.</param>
    /// <exception cref="ArgumentException">
    /// A recipe names a border that does not exist, two recipes name the same border,
    /// a value or a dated change belongs to a province or city that does not exist, or a
    /// dated change names an unknown date or attribute.
    /// </exception>
    public MapDocument(IEnumerable<MapPoint> points, IEnumerable<Border> borders, IEnumerable<BorderRecipe> recipes,
        IEnumerable<Province> provinces, ExtraFields? extras = null, BackgroundImage? background = null,
        AttributeBook? attributes = null, MapFeatures? features = null, Timeline? timeline = null, ChangeLog? changes = null)
    {
        ArgumentNullException.ThrowIfNull(points);
        ArgumentNullException.ThrowIfNull(borders);
        ArgumentNullException.ThrowIfNull(recipes);
        ArgumentNullException.ThrowIfNull(provinces);

        Points = new List<MapPoint>(points);
        Borders = new List<Border>(borders);
        Recipes = new List<BorderRecipe>(recipes);
        Provinces = new List<Province>(provinces);
        Extras = extras ?? ExtraFields.None;
        Background = background;
        Attributes = attributes ?? AttributeBook.Empty;
        Features = features ?? MapFeatures.Empty;
        Time = new TimedAttributes(Attributes, timeline ?? Timeline.Empty, changes ?? ChangeLog.Empty);
        CheckValuesBelongToProvinces();

        HashSet<string> borderIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (Border border in Borders)
        {
            borderIds.Add(border.Id);
        }

        recipesByBorderId = new Dictionary<string, BorderRecipe>(StringComparer.Ordinal);
        foreach (BorderRecipe recipe in Recipes)
        {
            if (!borderIds.Contains(recipe.BorderId))
            {
                throw new ArgumentException("A recipe names border '" + recipe.BorderId + "', which does not exist.", nameof(recipes));
            }

            if (recipesByBorderId.ContainsKey(recipe.BorderId))
            {
                throw new ArgumentException("Border '" + recipe.BorderId + "' has two recipes.", nameof(recipes));
            }

            recipesByBorderId.Add(recipe.BorderId, recipe);
        }
    }

    /// <summary>All junction points, in file order.</summary>
    public IReadOnlyList<MapPoint> Points { get; }

    /// <summary>All borders, in file order.</summary>
    public IReadOnlyList<Border> Borders { get; }

    /// <summary>All border recipes, in file order.</summary>
    public IReadOnlyList<BorderRecipe> Recipes { get; }

    /// <summary>All provinces, in file order.</summary>
    public IReadOnlyList<Province> Provinces { get; }

    /// <summary>Map-level fields written by a newer version of the app, kept unchanged.</summary>
    public ExtraFields Extras { get; }

    /// <summary>The background image to trace over (its file name and place), or null for none.</summary>
    public BackgroundImage? Background { get; }

    /// <summary>The attributes the user created and the provinces' starting values (step 7): the values before the first date.</summary>
    public AttributeBook Attributes { get; }

    /// <summary>
    /// The attributes through time (step 9): the starting values (the same
    /// book as <see cref="Attributes"/>), the dates, and the dated changes.
    /// </summary>
    public TimedAttributes Time { get; }

    /// <summary>The rivers and cities (step 7b).</summary>
    public MapFeatures Features { get; }

    /// <summary>
    /// A copy of this map with another background image (the elements are shared,
    /// not copied again: a document is never changed, so sharing is safe).
    /// </summary>
    /// <param name="background">The new background, or null for none.</param>
    /// <returns>The new document.</returns>
    public MapDocument WithBackground(BackgroundImage? background)
    {
        return new MapDocument(Points, Borders, Recipes, Provinces, Extras, background, Attributes, Features, Time.Timeline, Time.Log);
    }

    /// <summary>Creates a map with nothing on it.</summary>
    /// <returns>An empty map.</returns>
    public static MapDocument CreateEmpty()
    {
        return new MapDocument(new List<MapPoint>(), new List<Border>(), new List<BorderRecipe>(), new List<Province>());
    }

    /// <summary>Finds the recipe of a border.</summary>
    /// <param name="borderId">The border's ID.</param>
    /// <returns>The recipe, or null if this border has none (for example a line drawn exactly).</returns>
    public BorderRecipe? FindRecipe(string borderId)
    {
        if (recipesByBorderId.TryGetValue(borderId, out BorderRecipe? recipe))
        {
            return recipe;
        }

        return null;
    }

    // Since step 10c a value may also belong to a city (cities have the
    // same attributes as provinces), so both kinds of ID are accepted.
    private void CheckValuesBelongToProvinces()
    {
        // The IDs that may own values: provinces' and cities'.
        HashSet<string> provinceIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (Province province in Provinces)
        {
            provinceIds.Add(province.Id);
        }

        foreach (City city in Features.Cities)
        {
            provinceIds.Add(city.Id);
        }

        foreach (AttributeDefinition attribute in Attributes.Attributes)
        {
            foreach (string provinceId in Attributes.ValuesOf(attribute.Id).Keys)
            {
                if (!provinceIds.Contains(provinceId))
                {
                    throw new ArgumentException("A value of attribute '" + attribute.Name + "' belongs to province or city '" + provinceId + "', which does not exist.");
                }
            }

            foreach (string provinceId in Time.Log.ChangesOf(attribute.Id).Keys)
            {
                if (!provinceIds.Contains(provinceId))
                {
                    throw new ArgumentException("A dated value of attribute '" + attribute.Name + "' belongs to province or city '" + provinceId + "', which does not exist.");
                }
            }
        }
    }
}
