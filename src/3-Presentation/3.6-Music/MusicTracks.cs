// MusicTracks.cs (subset 3.6 Music)
//
// WHAT: the list of the tracks that come with the app, and the credits
// their licence asks for.
//
// THE LICENCE: every piece is by Kevin MacLeod, who offers all his music
// under "Creative Commons By Attribution 4.0" [established: his FAQ,
// https://incompetech.com/music/royalty-free/faq.html, read in December
// 2026]. It allows giving the files away with the app, provided the credit
// is written where people can see it, in the words of CreditsText.
//
// THE LOUDNESS NUMBERS were measured with ffmpeg's "ebur128" filter (the
// broadcasting standard EBU R128): Ethereal Relaxation is at -18.4 LUFS and
// Adventures in Adventureland at -13.0, so 5.4 decibels louder. The factor
// that brings it down is 10 to the power (-5.4 / 20) = 0.54.

using System;
using System.Collections.Generic;
using System.Linq;

namespace Worldbuilder.Presentation.Music;

/// <summary>The tracks that come with the app, in the order they play.</summary>
public static class MusicTracks
{
    private const string KevinMacLeod = "Kevin MacLeod";

    /// <summary>Every track.</summary>
    public static readonly IReadOnlyList<MusicTrack> All = new[]
    {
        new MusicTrack("ethereal-relaxation.mp3", "Ethereal Relaxation", KevinMacLeod, new TimeSpan(0, 28, 6), 1),
        new MusicTrack("adventures-in-adventureland.mp3", "Adventures in Adventureland", KevinMacLeod, new TimeSpan(0, 4, 21), 0.54),
    };

    /// <summary>The credits, in the words the author asks for.</summary>
    public static string CreditsText
    {
        get
        {
            IEnumerable<string> credits = All.Select(track =>
                "\"" + track.Title + "\" " + track.Author + " (incompetech.com)\n"
                + "Licensed under Creative Commons: By Attribution 4.0\n"
                + "https://creativecommons.org/licenses/by/4.0/");
            return string.Join("\n\n", credits);
        }
    }
}
