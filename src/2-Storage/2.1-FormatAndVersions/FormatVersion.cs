// FormatVersion.cs
//
// WHAT: the version number of the file format, written "major.minor" (e.g. "1.0").
//
// WHY TWO NUMBERS (design document, section 5):
//   - A MINOR change only ADDS optional fields. An older app can still open
//     the file, and keeps the fields it does not know (see ExtraFields).
//   - A MAJOR change breaks old readers. An older app refuses the file with a
//     message naming the version needed; a newer app upgrades the file step
//     by step through the migration chain (MigrationChain.cs).
// This is the same idea as "semantic versioning" used by many long-lived
// formats and libraries (established practice).

using System;
using System.Globalization;

namespace Worldbuilder.Storage.FormatAndVersions;

/// <summary>
/// A file format version such as 1.0 or 2.3.
/// Example: <c>FormatVersion.TryParse("1.2", out FormatVersion v)</c> gives Major 1, Minor 2.
/// </summary>
/// <param name="Major">Changes when old apps can no longer read the file.</param>
/// <param name="Minor">Changes when optional fields are added.</param>
public readonly record struct FormatVersion(int Major, int Minor)
{
    /// <summary>
    /// The version this app writes: 1.30 (step 6 added the optional
    /// "background" field, step 7 the optional "attributes" and province
    /// "values", step 7 part B the "groups" kind of attribute, step 7b the
    /// optional "rivers" and "cities", step 9 the optional "dates" and
    /// province "history", step 6c (1.6) the optional "borderStyles",
    /// step 10c (1.7) the optional city "values" and "history", 0.17.0
    /// (1.8) the optional "otherBackgrounds", 0.18.0 (1.9) the optional
    /// group "favourite" and "lastUsed", 0.19.0 (1.10) the optional "look":
    /// names of regions on the map and which borders are drawn, 0.20.0
    /// (1.11) the optional choice "favourite", group "otherParents", family
    /// "overlapping", attribute and group "tags" and "hidden", group
    /// "parentChanges", 0.21.0 (1.12) the "states" kind of attribute,
    /// 0.22.0 (1.13) the optional "characters" and "marriages", 0.23.0
    /// (1.14) the optional "lineages" and character "lineage", 0.25.0
    /// (1.15) the optional "functions" and "holdings", 0.26.0 (1.16) the
    /// optional "characterAttributes" and character "values", 0.27.0 (1.17)
    /// the optional choice and lineage "nameList", 0.29.0 (1.18) the
    /// optional "stateAttributes" and "stateValues", 0.31.0 (1.19) the
    /// optional "relationKinds", "relations" and "leagues", 0.32.0 (1.20)
    /// the optional "flags", 0.38.0 (1.21) the optional look "modeOrder",
    /// 0.39.0 (1.22) the optional look fields "statePanel" and
    /// "statePanelAttributes", 0.43.0 (1.23) the optional
    /// "backgroundAngles", 0.44.0 (1.24) the optional function
    /// "parliament" (how its parliament view looks), 0.46.0 (1.25) the
    /// optional "historyNotes" (a text for each date), 0.47.0 (1.26) the
    /// optional "timeline" (periods and events), 0.48.0 (1.27) the
    /// optional "viewMode" (the map opens unchangeable until unticked),
    /// 0.50.0 (1.28) the optional look fields "substates", "substateDepth"
    /// and "substateAttributes" (names of lower states on the map),
    /// 0.57.0 (1.29) the optional character "portrait",
    /// 0.58.0 (1.30) the optional "listFolders" and the "tags" of
    /// characters and lineages, 0.64.0 (1.31) the optional "cartography"
    /// (the layer of drawings in old-map style), 0.67.0 (1.32) the optional
    /// "picture" and "height" of its symbols (the user's own pictures) and
    /// "colour" and "filled" of its lines (the pen), 0.78.0 (1.33) the
    /// optional "lowerColour" and "namedWithUpper" of kinds of link (how
    /// vassals look on the map), 0.79.0 (1.34) the optional "title" and
    /// "longName" of states, and "stateNames" and "overlordNames" of "look",
    /// 0.83.0 (1.35) the optional character "nickname", 0.87.0 (1.36) the
    /// optional function "succession" (its law of succession), 0.90.0 (1.37)
    /// the optional "societies" (the countries of the election simulator),
    /// 0.91.0 (1.38) the optional function "numbersNames" and holding
    /// "regnalNumber" (Harold I, Harold II);
    /// 0.92.0 (1.39) the optional "claims" (who says an office is theirs);
    /// 0.99.0 (1.40) the optional "shortName", "replaces", "tags", "notes" and "luckOf" of the parties of "societies", and rules 2;
    /// 0.100.0 (1.41) in a law of "societies", the systems "regionsFirst", "electors" and "byLot", the sharing "chosen", and the optional "seatsForEach", "seatsOf", "electors" and "parts";
    /// 0.101.0 (1.42) in a law of "societies", the optional "whoCanBeElected" and "likeThemselves";
    /// 0.103.0 (1.43) in a country of "societies", the optional "dated" (settings for later years);
    /// older files are read unchanged).
    /// </summary>
    public static readonly FormatVersion Current = new FormatVersion(1, 43);

    /// <summary>Reads a version written as "major.minor".</summary>
    /// <param name="text">For example "1.0". Both parts must be whole numbers, 0 or more.</param>
    /// <param name="version">The version read, or 0.0 when the text is not valid.</param>
    /// <returns>True when the text is a valid version.</returns>
    public static bool TryParse(string text, out FormatVersion version)
    {
        version = new FormatVersion(0, 0);
        string[] parts = text.Split('.');
        if (parts.Length != 2)
        {
            return false;
        }

        // NumberStyles.None: digits only, no signs, spaces or thousands separators.
        bool majorOk = int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out int major);
        bool minorOk = int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out int minor);
        if (!majorOk || !minorOk)
        {
            return false;
        }

        version = new FormatVersion(major, minor);
        return true;
    }

    /// <summary>Writes the version as "major.minor", for example "1.0".</summary>
    /// <returns>The version as text.</returns>
    public override string ToString()
    {
        return Major.ToString(CultureInfo.InvariantCulture) + "." + Minor.ToString(CultureInfo.InvariantCulture);
    }
}
