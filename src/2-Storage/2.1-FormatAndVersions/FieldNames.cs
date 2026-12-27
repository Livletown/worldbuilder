// FieldNames.cs
//
// WHAT: the names of every field in a map file, written once.
//
// WHY: the reader and the writer must use exactly the same names. Writing each
// name once here means a typo cannot make the writer save "boders" while the
// reader looks for "borders". The full file layout is described in
// docs/file-format.md.

using System.Collections.Generic;

namespace Worldbuilder.Storage.FormatAndVersions;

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
    public const string Background = "background";
    public const string OtherBackgrounds = "otherBackgrounds";
    public const string BackgroundAngles = "backgroundAngles";
    public const string Attributes = "attributes";
    public const string Rivers = "rivers";
    public const string Cities = "cities";
    public const string Dates = "dates";
    public const string BorderStyles = "borderStyles";
    public const string Look = "look";
    public const string Characters = "characters";
    public const string Marriages = "marriages";
    public const string Lineages = "lineages";

    /// <summary>Top-level list of the functions of states (format 1.15, optional): "functions".</summary>
    public const string Functions = "functions";

    /// <summary>Top-level list of who holds which function, and when (format 1.15, optional): "holdings".</summary>
    public const string Holdings = "holdings";

    /// <summary>Top-level list of who claims a function without holding it (format 1.38, optional): "claims".</summary>
    public const string Claims = "claims";

    /// <summary>Top-level list of the attributes of characters (format 1.16, optional): "characterAttributes".</summary>
    public const string CharacterAttributes = "characterAttributes";

    /// <summary>Top-level list of the attributes of states (format 1.18, optional): "stateAttributes".</summary>
    public const string StateAttributes = "stateAttributes";

    /// <summary>Top-level list of the states' dated values of them (format 1.18, optional): "stateValues".</summary>
    public const string StateValues = "stateValues";

    /// <summary>Top-level list of the kinds of relation between states (format 1.19, optional): "relationKinds".</summary>
    public const string RelationKinds = "relationKinds";

    /// <summary>Top-level list of the relations between two states (format 1.19, optional): "relations".</summary>
    public const string Relations = "relations";

    /// <summary>Top-level list of the leagues of states (format 1.19, optional): "leagues".</summary>
    public const string Leagues = "leagues";

    /// <summary>Top-level list of the flags of states (format 1.20, optional): "flags".</summary>
    public const string Flags = "flags";

    /// <summary>Top-level object of the history texts, one per date (format 1.25, optional): "historyNotes".</summary>
    public const string HistoryNotes = "historyNotes";

    /// <summary>Top-level object of the timeline: periods and events (format 1.26, optional): "timeline".</summary>
    public const string Timeline = "timeline";

    /// <summary>Top-level true/false: the map is in view mode, it can be looked at but not changed (format 1.27, optional, written only when true): "viewMode".</summary>
    public const string ViewMode = "viewMode";

    /// <summary>Top-level list: the folders of the lists of objects (format 1.30, optional): "listFolders".</summary>
    public const string ListFolders = "listFolders";

    /// <summary>Top-level object: the Cartography layer (format 1.31, optional): "cartography".</summary>
    public const string Cartography = "cartography";

    /// <summary>Top-level list: the countries of the election simulator (format 1.37, optional): "societies".</summary>
    public const string Societies = "societies";

    // A custom border style (format 1.6, step 6c).
    public const string Version = "version";
    public const string DisplayName = "displayName";
    public const string Big = "big";
    public const string Small = "small";
    public const string Shape = "shape";
    public const string PieceLength = "pieceLength";
    public const string MaxDistance = "maxDistance";
    public const string CornerVariety = "cornerVariety";
    public const string AcuteShare = "acuteShare";
    public const string WidestTurn = "widestTurn";
    public const string RoundCorners = "roundCorners";
    public const string Twist = "twist";
    public const string ChangeAlongRiver = "changeAlongRiver";
    public const string ChangeBetweenRivers = "changeBetweenRivers";
    public const string Fjords = "fjords";
    public const string Chance = "chance";
    public const string StartsFrom = "startsFrom";
    public const string Length = "length";
    public const string MouthWidth = "mouthWidth";
    public const string Bend = "bend";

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
    public const string Values = "values";
    public const string History = "history";

    // An attribute (step 7, format 1.2). "id" and "name" are shared above.
    public const string Kind = "kind";
    public const string Choices = "choices";
    public const string Colour = "colour";
    public const string Low = "low";
    public const string High = "high";
    public const string LowColour = "lowColour";
    public const string HighColour = "highColour";
    public const string YesColour = "yesColour";
    public const string NoColour = "noColour";
    public const string Levels = "levels";
    public const string Groups = "groups";
    public const string Level = "level";
    public const string Parent = "parent";
    public const string Favourite = "favourite";
    public const string LastUsed = "lastUsed";
    public const string NameList = "nameList";  // 1.17: a choice's or a lineage's list of names

    /// <summary>A group's other larger groups (format 1.11, overlapping families).</summary>
    public const string OtherParents = "otherParents";

    /// <summary>A group's dated moves to other larger groups (format 1.11).</summary>
    public const string ParentChanges = "parentChanges";

    /// <summary>A group family's switch: groups may lie in several larger groups (format 1.11).</summary>
    public const string Overlapping = "overlapping";

    /// <summary>The tags of an attribute or a group (format 1.11).</summary>
    public const string Tags = "tags";

    /// <summary>True when an attribute or a group is hidden from the lists (format 1.11).</summary>
    public const string Hidden = "hidden";

    /// <summary>A States attribute's kinds of link between states (format 1.12).</summary>
    public const string LinkKinds = "linkKinds";

    /// <summary>A States attribute's states (format 1.12).</summary>
    public const string States = "states";

    /// <summary>The state a state lies under (format 1.12).</summary>
    public const string Upper = "upper";

    /// <summary>The kind of a state's link to its upper state (format 1.12).</summary>
    public const string Link = "link";

    /// <summary>A kind of link's switch: lower states drawn in the upper state's colour (format 1.12).</summary>
    public const string DrawnInUpperColour = "drawnInUpperColour";

    /// <summary>A kind of link's other ways to colour a lower state: "stripes" or "shade" (format 1.33).</summary>
    public const string LowerColour = "lowerColour";

    /// <summary>A kind of link's switch: lower states named in italic with their upper state (format 1.33).</summary>
    public const string NamedWithUpper = "namedWithUpper";

    /// <summary>What a state's long name puts before its short one, such as "Kingdom of" (format 1.34).</summary>
    public const string StateTitle = "title";

    /// <summary>A state's long name written by hand (format 1.34).</summary>
    public const string LongName = "longName";

    /// <summary>A state's dated link changes (format 1.12).</summary>
    public const string LinkChanges = "linkChanges";

    // A river (step 7b, format 1.4). "id", "name", "line" and "recipe" are shared above.
    public const string Magnet = "magnet";
    public const string Split = "split";
    public const string Channel = "channel";
    public const string ChannelWidth = "channelWidth";

    // A history date and a dated change (step 9, format 1.5). "id" is shared above.
    public const string Label = "label";
    public const string Order = "order";
    public const string Date = "date";
    public const string Value = "value";

    // The values of "kind".
    public const string KindCategory = "category";
    public const string KindNumber = "number";
    public const string KindText = "text";
    public const string KindYesNo = "yesNo";
    public const string KindGroups = "groups";
    public const string KindStates = "states";
#pragma warning restore CS1591

    // The fields this version understands, per kind of object. Any other
    // field is kept as an ExtraField; an ExtraField may never reuse one of
    // these names (the file would then hold the same field twice).

    /// <summary>Fields known at the top of the file.</summary>
    public static readonly IReadOnlyList<string> KnownAtTop = new[] { Format, FormatVersion, Points, Borders, Provinces, Background, OtherBackgrounds, BackgroundAngles, Attributes, Rivers, Cities, Dates, BorderStyles, Look, Characters, Marriages, Lineages, Functions, Holdings, Claims, CharacterAttributes, StateAttributes, StateValues,
        RelationKinds, Relations, Leagues, Flags, HistoryNotes, Timeline, ViewMode, ListFolders, Cartography, Societies };

    /// <summary>Fields known in a point.</summary>
    public static readonly IReadOnlyList<string> KnownInPoint = new[] { Id, X, Y };

    /// <summary>Fields known in a border.</summary>
    public static readonly IReadOnlyList<string> KnownInBorder = new[] { Id, Start, End, Line, Recipe };

    /// <summary>Fields known in a recipe.</summary>
    public static readonly IReadOnlyList<string> KnownInRecipe = new[] { Guide, Style, StyleVersion, Roughness, Seed };

    /// <summary>Fields known in a province.</summary>
    public static readonly IReadOnlyList<string> KnownInProvince = new[] { Id, Name, Rings, Values, History };

    /// <summary>
    /// Fields known in an attribute, whatever its kind. A field of another
    /// kind (for example "choices" in a number attribute) is refused, not kept.
    /// </summary>
    public static readonly IReadOnlyList<string> KnownInAttribute = new[]
    {
        Id, Name, Kind, Choices, Low, High, LowColour, HighColour, YesColour, NoColour, Levels, Groups, Overlapping, Tags, Hidden,
        LinkKinds, States,
    };

    /// <summary>Fields known in a choice of a category attribute.</summary>
    public static readonly IReadOnlyList<string> KnownInChoice = new[] { Id, Name, Colour, Favourite, NameList };

    /// <summary>Fields known in a dated move of a group (format 1.11).</summary>
    public static readonly IReadOnlyList<string> KnownInParentChange = new[] { Date, Parent, OtherParents };

    /// <summary>Fields known in a level of a group family (step 7 part B).</summary>
    public static readonly IReadOnlyList<string> KnownInLevel = new[] { Id, Name };

    /// <summary>Fields known in a group of a group family (step 7 part B; "favourite" and "lastUsed" since 1.9).</summary>
    public static readonly IReadOnlyList<string> KnownInGroup = new[] { Id, Name, Colour, Level, Parent, Favourite, LastUsed, OtherParents, Tags, Hidden, ParentChanges };

    /// <summary>Fields known in a kind of link between states (format 1.12).</summary>
    public static readonly IReadOnlyList<string> KnownInLinkKind = new[] { Id, Name, DrawnInUpperColour, NamedWithUpper };

    /// <summary>Fields known in a state (format 1.12).</summary>
    public static readonly IReadOnlyList<string> KnownInState = new[] { Id, Name, StateTitle, LongName, Colour, Upper, Link, Favourite, LastUsed, Tags, Hidden, LinkChanges };

    /// <summary>Fields known in a state's dated link change (format 1.12).</summary>
    public static readonly IReadOnlyList<string> KnownInLinkChange = new[] { Date, Upper, Link };

    /// <summary>Fields known in a river (step 7b, format 1.4).</summary>
    public static readonly IReadOnlyList<string> KnownInRiver = new[] { Id, Name, Line, Recipe, Magnet, Split, Channel, ChannelWidth };

    /// <summary>Fields known in a history date (step 9, format 1.5).</summary>
    public static readonly IReadOnlyList<string> KnownInDate = new[] { Id, Label, Order };

    /// <summary>Fields known in one dated change of a province's history (step 9, format 1.5).</summary>
    public static readonly IReadOnlyList<string> KnownInChange = new[] { Date, Value };

    /// <summary>Fields known in a city (step 7b, format 1.4; "values" and "history" since format 1.7).</summary>
    public static readonly IReadOnlyList<string> KnownInCity = new[] { Id, Name, X, Y, Values, History };
}
