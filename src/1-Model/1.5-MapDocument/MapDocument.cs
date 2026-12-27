// MapDocument.cs
//
// WHAT: one whole map: its points, borders, border recipes and provinces,
// (since step 6) where its background image is, and (since step 7) its
// attributes and the provinces' values, (since step 7b) its rivers and
// cities, (since step 9) its history: dates and dated values, (since
// format 1.8) its other background images, kept but not shown, and (since
// format 1.10) how names and borders look on it (MapLook, subset 1.8),
// and (since format 1.13) its characters and marriages (subset 1.9),
// and (since format 1.25) its history texts, one per date, and (since
// format 1.26) its timeline: periods and events (subset 1.12), and
// (since format 1.27) whether it is in view mode (MapEditorViewMode.cs).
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
using Worldbuilder.Model.Cartography;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Chronicle;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.ListFolders;
using Worldbuilder.Model.Labels;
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
    /// <param name="otherBackgrounds">The other background images (format 1.8), not shown; null for none. Only allowed with a background.</param>
    /// <param name="look">How names and borders look (format 1.10), or null for the default look.</param>
    /// <param name="characters">The characters and marriages (format 1.13), or null for none.</param>
    /// <param name="notes">The history texts (format 1.25), or null for none.</param>
    /// <param name="timelineBook">The timeline's periods and events (format 1.26), or null for none.</param>
    /// <param name="viewMode">True when the map is saved in view mode (format 1.27): it opens unchangeable until unticked.</param>
    /// <param name="folders">The folders of the lists of objects (format 1.30), or null for none.</param>
    /// <param name="cartography">The Cartography layer (format 1.31), or null for none.</param>
    /// <param name="societies">The countries of the election simulator (format 1.37), or null for none.</param>
    /// <exception cref="ArgumentException">
    /// Other background images without a shown one,
    /// A recipe names a border that does not exist, two recipes name the same border,
    /// a value or a dated change belongs to a province or city that does not exist, or a
    /// dated change names an unknown date or attribute.
    /// </exception>
    public MapDocument(IEnumerable<MapPoint> points, IEnumerable<Border> borders, IEnumerable<BorderRecipe> recipes,
        IEnumerable<Province> provinces, ExtraFields? extras = null, BackgroundImage? background = null,
        AttributeBook? attributes = null, MapFeatures? features = null, Timeline? timeline = null, ChangeLog? changes = null,
        IEnumerable<BackgroundImage>? otherBackgrounds = null, MapLook? look = null, CharacterBook? characters = null,
        HistoryNotes? notes = null, TimelineBook? timelineBook = null, bool viewMode = false,
        FolderBook? folders = null, CartographyBook? cartography = null, SocietyBook? societies = null)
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
        OtherBackgrounds = otherBackgrounds == null ? new List<BackgroundImage>() : new List<BackgroundImage>(otherBackgrounds);
        if (background == null && OtherBackgrounds.Count > 0)
        {
            // An older app reads only "background": a file whose shown image
            // is missing would lose sight of all the others there.
            throw new ArgumentException("Other background images need a shown background image.", nameof(otherBackgrounds));
        }

        Look = look ?? MapLook.Default;
        Characters = characters ?? CharacterBook.Empty;
        Notes = notes ?? HistoryNotes.Empty;
        TimelineBook = timelineBook ?? TimelineBook.Empty;
        ViewMode = viewMode;
        Folders = folders ?? FolderBook.Empty;
        Cartography = cartography ?? CartographyBook.Empty;
        Societies = societies ?? SocietyBook.Empty;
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

    /// <summary>
    /// The other background images (format 1.8, the project owner's choice: several
    /// images are kept, one is shown): kept with the map, not shown. Empty for none.
    /// </summary>
    public IReadOnlyList<BackgroundImage> OtherBackgrounds { get; }

    /// <summary>How names and borders look on this map (format 1.10; the default look for older files).</summary>
    public MapLook Look { get; }

    /// <summary>The attributes the user created and the provinces' starting values (step 7): the values before the first date.</summary>
    public AttributeBook Attributes { get; }

    /// <summary>
    /// The attributes through time (step 9): the starting values (the same
    /// book as <see cref="Attributes"/>), the dates, and the dated changes.
    /// </summary>
    public TimedAttributes Time { get; }

    /// <summary>The characters and marriages (format 1.13); empty for older files.</summary>
    public CharacterBook Characters { get; }

    /// <summary>The history texts, one per date (format 1.25); empty for older files.</summary>
    public HistoryNotes Notes { get; }

    /// <summary>The timeline's periods and events (format 1.26); empty for older files.</summary>
    public TimelineBook TimelineBook { get; }

    /// <summary>The folders of the lists of objects (format 1.30); empty for older files.</summary>
    public FolderBook Folders { get; }

    /// <summary>The Cartography layer (format 1.31); empty for older files.</summary>
    public CartographyBook Cartography { get; }

    /// <summary>The countries of the election simulator (format 1.37); empty for older files.</summary>
    public SocietyBook Societies { get; }

    /// <summary>The names of every small picture file the map uses: flags, portraits, the user's own symbols; each once.</summary>
    /// <returns>A new list.</returns>
    public List<string> PictureFileNames()
    {
        List<string> names = Characters.PictureFileNames();
        foreach (string name in Cartography.PictureFileNames())
        {
            if (!names.Contains(name))
            {
                names.Add(name);
            }
        }

        return names;
    }

    /// <summary>True when the map is in view mode (format 1.27): it can be looked at but not changed until unticked. False for older files.</summary>
    public bool ViewMode { get; }

    /// <summary>The rivers and cities (step 7b).</summary>
    public MapFeatures Features { get; }

    /// <summary>
    /// A copy of this map with another background image (the elements are shared,
    /// not copied again: a document is never changed, so sharing is safe).
    /// </summary>
    /// <param name="background">The new shown background (null only when there are no other images).</param>
    /// <param name="otherBackgrounds">The new other images, or null to keep this map's.</param>
    /// <returns>The new document.</returns>
    public MapDocument WithBackground(BackgroundImage? background, IEnumerable<BackgroundImage>? otherBackgrounds = null)
    {
        return new MapDocument(Points, Borders, Recipes, Provinces, Extras, background, Attributes, Features, Time.Timeline, Time.Log,
            otherBackgrounds ?? OtherBackgrounds, Look, Characters, Notes, TimelineBook, ViewMode, Folders, Cartography, Societies);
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
