// StableIds.cs
//
// WHAT: makes the IDs of points, borders and provinces, such as
// "bd-7k2m9q4x1c0z", and (since step 7) of attributes and their choices,
// and of group families' levels and groups, and (since step 7b) of rivers
// and cities, and (format 1.13) of characters and marriages, and (format 1.19) of
// relations between states, their kinds and leagues, and (format 1.31) of
// the drawings of the Cartography layer.
//
// WHY RANDOM: design document, section 5: "random stable IDs, so two friends'
// copies can be merged later without collisions". A counter (1, 2, 3...) would
// give the same numbers to different provinces in two friends' copies.
//
// WHY THIS SHAPE: a short prefix says what kind of thing the ID names (handy
// when reading a file), then 12 random characters. Each character is one of 32
// symbols, so there are 32^12 (about 1.2 x 10^18) possible IDs. Two maps of
// 100,000 elements each, merged, have roughly a 1 in 50 million chance that
// any two IDs are the same ("birthday problem" estimate n^2 / 2N with
// n = 200,000; inferred). The 32 symbols are
// Douglas Crockford's base-32 alphabet, which leaves out i, l, o and u so IDs
// are hard to misread.
//
// The random numbers come from the operating system's secure generator,
// because an ordinary generator started from the clock could repeat itself
// on two computers.

using System.Security.Cryptography;
using System.Text;

namespace Worldbuilder.Model.Geometry;

/// <summary>Creates random, stable IDs for map elements.</summary>
public static class StableIds
{
    /// <summary>Prefix of point IDs: "pt-".</summary>
    public const string PointPrefix = "pt-";

    /// <summary>Prefix of border IDs: "bd-".</summary>
    public const string BorderPrefix = "bd-";

    /// <summary>Prefix of province IDs: "pv-".</summary>
    public const string ProvincePrefix = "pv-";

    /// <summary>Prefix of attribute IDs (step 7): "at-".</summary>
    public const string AttributePrefix = "at-";

    /// <summary>Prefix of the IDs of a category attribute's choices (step 7): "ch-".</summary>
    public const string ChoicePrefix = "ch-";

    /// <summary>Prefix of the IDs of a group family's levels (step 7 part B): "lv-".</summary>
    public const string LevelPrefix = "lv-";

    /// <summary>Prefix of province group IDs (step 7 part B): "gr-".</summary>
    public const string GroupPrefix = "gr-";

    /// <summary>The start of every folder ID (format 1.30).</summary>
    public const string FolderPrefix = "fd-";

    /// <summary>Prefix of history date IDs (step 9): "dt-".</summary>
    public const string DatePrefix = "dt-";

    /// <summary>The start of IDs of drawings of the Cartography layer.</summary>
    public const string DrawingPrefix = "dw-";

    /// <summary>Prefix of state IDs (format 1.12): "st-".</summary>
    public const string StatePrefix = "st-";

    /// <summary>Prefix of the IDs of the kinds of link between states (format 1.12): "lk-".</summary>
    public const string LinkKindPrefix = "lk-";

    /// <summary>Prefix of character IDs (format 1.13): "ch-".</summary>
    public const string CharacterPrefix = "ch-";

    /// <summary>Prefix of marriage IDs (format 1.13): "mg-".</summary>
    public const string MarriagePrefix = "mg-";

    /// <summary>Prefix of lineage IDs (dynasties and houses, format 1.14): "ln-".</summary>
    public const string LineagePrefix = "ln-";

    /// <summary>Prefix of a state function's ID (format 1.15), for example "fn-3f9k2m7q0x1z".</summary>
    public const string FunctionPrefix = "fn-";

    /// <summary>Prefix of a holding's ID (format 1.15): a character holding a function.</summary>
    public const string HoldingPrefix = "hd-";

    /// <summary>Prefix of a claim's ID (format 1.39): a character claiming a function.</summary>
    public const string ClaimPrefix = "cl-";

    /// <summary>Prefix of a kind of relation between states (format 1.19), for example "rk-3f9k2m7q0x1z" (alliance, war...).</summary>
    public const string RelationKindPrefix = "rk-";

    /// <summary>Prefix of a relation between two states (format 1.19): "rl-".</summary>
    public const string RelationPrefix = "rl-";

    /// <summary>Prefix of a league of states (format 1.19): "lg-".</summary>
    public const string LeaguePrefix = "lg-";

    /// <summary>How many random characters follow the prefix.</summary>
    public const int RandomLength = 12;

    // Crockford's base-32 alphabet (see the file header).
    private const string Alphabet = "0123456789abcdefghjkmnpqrstvwxyz";

    /// <summary>Makes a new point ID. Example: "pt-3f9k2m7q0x1z".</summary>
    /// <returns>A new ID, different from every earlier one (with near certainty).</returns>
    public static string NewPointId()
    {
        return NewId(PointPrefix);
    }

    /// <summary>Makes a new border ID. Example: "bd-0a1b2c3d4e5f".</summary>
    /// <returns>A new ID.</returns>
    public static string NewBorderId()
    {
        return NewId(BorderPrefix);
    }

    /// <summary>Makes a new province ID. Example: "pv-zz9y8x7w6v5t".</summary>
    /// <returns>A new ID.</returns>
    public static string NewProvinceId()
    {
        return NewId(ProvincePrefix);
    }

    /// <summary>Makes a new attribute ID (step 7). Example: "at-4n8q2w6e0r1t".</summary>
    /// <returns>A new ID.</returns>
    public static string NewAttributeId()
    {
        return NewId(AttributePrefix);
    }

    /// <summary>Makes a new ID for one choice of a category attribute (step 7). Example: "ch-9m3k7p1x5v2b".</summary>
    /// <returns>A new ID.</returns>
    public static string NewChoiceId()
    {
        return NewId(ChoicePrefix);
    }

    /// <summary>Makes a new ID for a level of a group family (step 7 part B). Example: "lv-2c4e6g8j0k1m".</summary>
    /// <returns>A new ID.</returns>
    public static string NewLevelId()
    {
        return NewId(LevelPrefix);
    }

    /// <summary>The start of every river ID (step 7b).</summary>
    public const string RiverPrefix = "rv-";

    /// <summary>The start of every city ID (step 7b).</summary>
    public const string CityPrefix = "ct-";

    /// <summary>The start of every custom border style's name (step 6c).</summary>
    public const string CustomStylePrefix = "custom-";

    /// <summary>Makes a new custom border style name (step 6c). Example: "custom-7k2m9q4x1c0z".</summary>
    /// <returns>A new name, never used before (with near certainty), so a deleted style's name is never given to another one.</returns>
    public static string NewCustomStyleId()
    {
        return NewId(CustomStylePrefix);
    }

    /// <summary>Makes a new river ID (step 7b). Example: "rv-7k2m9q4x1c0z".</summary>
    /// <returns>A new ID.</returns>
    public static string NewRiverId()
    {
        return NewId(RiverPrefix);
    }

    /// <summary>Makes a new city ID (step 7b). Example: "ct-7k2m9q4x1c0z".</summary>
    /// <returns>A new ID.</returns>
    public static string NewCityId()
    {
        return NewId(CityPrefix);
    }

    /// <summary>Makes a new province group ID (step 7 part B). Example: "gr-5d7f9h1k3m5p".</summary>
    /// <returns>A new ID.</returns>
    public static string NewGroupId()
    {
        return NewId(GroupPrefix);
    }

    /// <summary>Makes a new state ID (format 1.12). Example: "st-3f9k2m7q0x1z".</summary>
    /// <returns>A new ID, different from every earlier one (with near certainty).</returns>
    public static string NewStateId()
    {
        return NewId(StatePrefix);
    }

    /// <summary>Makes a new ID for a kind of link between states (format 1.12). Example: "lk-3f9k2m7q0x1z".</summary>
    /// <returns>A new ID, different from every earlier one (with near certainty).</returns>
    public static string NewLinkKindId()
    {
        return NewId(LinkKindPrefix);
    }

    /// <summary>Makes a new character ID (format 1.13). Example: "ch-3f9k2m7q0x1z".</summary>
    /// <returns>A new ID, different from every earlier one (with near certainty).</returns>
    public static string NewCharacterId()
    {
        return NewId(CharacterPrefix);
    }

    /// <summary>Makes a new marriage ID (format 1.13). Example: "mg-3f9k2m7q0x1z".</summary>
    /// <returns>A new ID, different from every earlier one (with near certainty).</returns>
    public static string NewMarriageId()
    {
        return NewId(MarriagePrefix);
    }

    /// <summary>Makes a new lineage ID (format 1.14). Example: "ln-3f9k2m7q0x1z".</summary>
    /// <returns>A new ID, different from every earlier one (with near certainty).</returns>
    public static string NewLineageId()
    {
        return NewId(LineagePrefix);
    }

    /// <summary>Makes a new state function ID (format 1.15). Example: "fn-3f9k2m7q0x1z".</summary>
    /// <returns>A new ID, different from every earlier one (with near certainty).</returns>
    public static string NewFunctionId()
    {
        return NewId(FunctionPrefix);
    }

    /// <summary>Makes a new holding ID (format 1.15). Example: "hd-3f9k2m7q0x1z".</summary>
    /// <returns>A new ID, different from every earlier one (with near certainty).</returns>
    public static string NewHoldingId()
    {
        return NewId(HoldingPrefix);
    }

    /// <summary>Makes a new claim ID (format 1.39). Example: "cl-3f9k2m7q0x1z".</summary>
    /// <returns>A new ID, different from every earlier one (with near certainty).</returns>
    public static string NewClaimId()
    {
        return NewId(ClaimPrefix);
    }

    /// <summary>Makes a new ID for a kind of relation between states (format 1.19). Example: "rk-3f9k2m7q0x1z".</summary>
    /// <returns>A new ID, different from every earlier one (with near certainty).</returns>
    public static string NewRelationKindId()
    {
        return NewId(RelationKindPrefix);
    }

    /// <summary>Makes a new ID for a relation between two states (format 1.19). Example: "rl-3f9k2m7q0x1z".</summary>
    /// <returns>A new ID, different from every earlier one (with near certainty).</returns>
    public static string NewRelationId()
    {
        return NewId(RelationPrefix);
    }

    /// <summary>Makes a new league ID (format 1.19). Example: "lg-3f9k2m7q0x1z".</summary>
    /// <returns>A new ID, different from every earlier one (with near certainty).</returns>
    public static string NewLeagueId()
    {
        return NewId(LeaguePrefix);
    }

    /// <summary>Makes a new ID for a folder of a list (format 1.30). Example: "fd-3f9k2m7q0x1z".</summary>
    /// <returns>A new ID, different from every earlier one (with near certainty).</returns>
    public static string NewFolderId()
    {
        return NewId(FolderPrefix);
    }

    /// <summary>Makes a new history date ID (step 9). Example: "dt-8b2d4f6h8k0m".</summary>
    /// <returns>A new ID.</returns>
    public static string NewDateId()
    {
        return NewId(DatePrefix);
    }

    /// <summary>Makes a new ID for a drawing of the Cartography layer. Example: "dw-8b2d4f6h8k0m".</summary>
    /// <returns>A new ID.</returns>
    public static string NewDrawingId()
    {
        return NewId(DrawingPrefix);
    }

    /// <summary>
    /// Makes a new ID of the same kind as another one: the same prefix (the
    /// letters up to and including the first "-"), new random characters.
    /// Used when characters and states are copied into another map, where
    /// the copies need IDs of their own. Example: "ch-3f9k2m7q0x1z" gives
    /// "ch-" and 12 new characters.
    /// </summary>
    /// <param name="oldId">An existing ID.</param>
    /// <returns>A new ID with the same prefix (with no "-" in the old ID, the whole old ID is the prefix, followed by "-").</returns>
    public static string NewIdLike(string oldId)
    {
        System.ArgumentNullException.ThrowIfNull(oldId);
        int dash = oldId.IndexOf('-');
        string prefix = dash < 0 ? oldId + "-" : oldId.Substring(0, dash + 1);
        return NewId(prefix);
    }

    private static string NewId(string prefix)
    {
        StringBuilder id = new StringBuilder(prefix);
        for (int i = 0; i < RandomLength; i++)
        {
            int index = RandomNumberGenerator.GetInt32(Alphabet.Length);
            id.Append(Alphabet[index]);
        }

        return id.ToString();
    }
}
