// LawWords.cs (subset 3.3 Interface)
//
// WHAT: the words of a law of succession (SuccessionLaw.cs, subset 1.9), shared by
// every window that shows or asks for one: the lists of choices, and a whole
// law on one line, "Eldest child, men first".

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Presentation.Interface;

/// <summary>A law of succession in words (see the file header).</summary>
internal static class LawWords
{
    /// <summary>The rules, in the order of SuccessionRule.</summary>
    public static readonly string[] Rules =
    {
        "Eldest child", "Youngest child", "Closest relative", "Brothers and sisters first",
        "Eldest of the dynasty", "Elected in the dynasty", "Elected among everyone", "Someone new",
    };

    /// <summary>Who counts, in the order of SuccessionSexes.</summary>
    public static readonly string[] Sexes = { "Men and women alike", "Men first", "Men only", "Women first", "Women only" };

    /// <summary>The whole law on one line. Example: "Eldest child, men first, from 14 years old".</summary>
    /// <param name="law">The law.</param>
    /// <returns>The words, without a full stop.</returns>
    public static string Of(SuccessionLaw law)
    {
        ArgumentNullException.ThrowIfNull(law);
        List<string> parts = new List<string> { Rules[(int)law.Rule] };
        if (law.Rule != SuccessionRule.Stranger)
        {
            parts.Add(Sexes[(int)law.Sexes].ToLowerInvariant());
        }

        if (law.YoungestAge > 0)
        {
            parts.Add("from " + law.YoungestAge + " years old");
        }

        if (law.OutOfWedlock && (law.FollowsBlood || law.FollowsDynasty))
        {
            parts.Add("born out of wedlock too");
        }

        if (!law.Adopted && law.FollowsBlood)
        {
            parts.Add("without adopted children");
        }

        return string.Join(", ", parts);
    }
}
