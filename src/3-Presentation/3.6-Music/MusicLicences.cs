// MusicLicences.cs (subset 3.6 Music)
//
// WHAT: the two licences of the music, in the words shown in the credits.
//
// WHY ONLY THESE TWO: both allow giving the files away with the app, also
// changed (ours are made smaller) [established: the texts at the addresses
// below]. The first asks for a credit, a link and a word about changes; the
// second asks for nothing.

using System.Collections.Generic;

namespace Worldbuilder.Presentation.Music;

/// <summary>The licences of the music.</summary>
public static class MusicLicences
{
    /// <summary>Free to share and change, with a credit.</summary>
    public const string Attribution =
        "Licensed under Creative Commons: By Attribution 4.0\nhttps://creativecommons.org/licenses/by/4.0/";

    /// <summary>The author gave up all rights.</summary>
    public const string PublicDomain =
        "Public domain (CC0)\nhttps://creativecommons.org/publicdomain/zero/1.0/";

    /// <summary>Which pieces under a licence were changed: the first licence asks to say so.</summary>
    /// <param name="licence">One of the licences.</param>
    /// <returns>One or two sentences.</returns>
    public static string ChangesText(string licence)
    {
        string details = " Details: README.md in the app's music folder.";
        if (licence == Attribution)
        {
            return "Changes: the files were made smaller, and the quietest louder, except Ethereal Relaxation, "
                + "Adventures in Adventureland and Journey To Ascend, whose sound is unchanged." + details;
        }

        return "Changes: most files were made smaller, and the quietest louder." + details;
    }

    /// <summary>Both, in the order of the credits.</summary>
    public static readonly IReadOnlyList<string> All = new[] { Attribution, PublicDomain };
}
