// MusicTrack.cs (subset 3.6 Music)
//
// WHAT: one piece of music of the app: its file, title, author, mood, length.
//
// WHY A LOUDNESS NUMBER: the pieces were not recorded equally loud. Without
// it, a quiet piece followed by a loud one would startle the listener.

using System;

namespace Worldbuilder.Presentation.Music;

/// <summary>One piece of music that comes with the app.</summary>
/// <param name="FileName">The file in the "music" folder, for example "ethereal-relaxation.mp3". Also used to remember the track.</param>
/// <param name="Title">The title given by the author.</param>
/// <param name="Author">Who made it, and how to credit them.</param>
/// <param name="Mood">The heading it is listed under, for example "Calm".</param>
/// <param name="Length">How long it lasts.</param>
/// <param name="Loudness">Multiplies the sound so that all tracks are about equally loud: 1 = as in the file, 0.5 = half.</param>
public sealed record MusicTrack(string FileName, string Title, MusicAuthor Author, string Mood, TimeSpan Length, double Loudness)
{
    /// <summary>The credit in the author's words, for example "\"Angevin\" Kevin MacLeod (incompetech.com)".</summary>
    public string Credit
    {
        get { return string.Format(System.Globalization.CultureInfo.InvariantCulture, Author.CreditPattern, Title); }
    }
}
