// FieldNames.cs
//
// WHAT: the names of every field in a map file, written once.
//
// WHY: the reader and the writer must use exactly the same names. Writing each
// name once here means a typo cannot make the writer save "boders" while the
// reader looks for "borders". The full file layout is described in
// docs/file-format.md.

namespace FantasyMap.Storage.FormatAndVersions;

/// <summary>Field names used in map files (format 1.x).</summary>
public static class FieldNames
{
    /// <summary>The value of the "format" field: marks a file as a map of this app.</summary>
    public const string FormatMarker = "worldbuilder-map";

#pragma warning disable CS1591 // each constant is simply the field name it holds
    // Top of the file.
    public const string Format = "format";
    public const string FormatVersion = "formatVersion";
    public const string Points = "points";
    public const string Borders = "borders";
    public const string Provinces = "provinces";

    // Shared by several elements.
    public const string Id = "id";

    // A point.
    public const string X = "x";
    public const string Y = "y";

    // A border.
    public const string Start = "start";
    public const string End = "end";
    public const string Line = "line";
    public const string Recipe = "recipe";

    // A border's recipe.
    public const string Guide = "guide";
    public const string Style = "style";
    public const string StyleVersion = "styleVersion";
    public const string Roughness = "roughness";
    public const string Seed = "seed";

    // A province.
    public const string Name = "name";
    public const string Rings = "rings";
    public const string Border = "border";
    public const string Reversed = "reversed";
#pragma warning restore CS1591
}
