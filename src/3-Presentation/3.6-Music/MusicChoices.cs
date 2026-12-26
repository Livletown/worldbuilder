// MusicChoices.cs (subset 3.6 Music)
//
// WHAT: what the app remembers about the music between two starts, and the
// description of the place where it is kept.
//
// WHY AN INTERFACE: set 3 never writes files; the app host (subset 4.3)
// keeps the choices in the app's folder. Tests keep them in memory.

namespace Worldbuilder.Presentation.Music;

/// <summary>
/// The user's choices about the music. The values written here ("= true"...)
/// are those of a new computer: music plays, not loud, in the order of the
/// list. They also stand in for what is missing in a settings file.
/// </summary>
/// <param name="IsOn">Whether music plays; false after a pause, so the next start is silent too.</param>
/// <param name="Volume">From 0 (silent) to 1 (loudest).</param>
/// <param name="TrackFileName">The last track played, or "" for none yet.</param>
/// <param name="Shuffle">True: the next track is picked at random.</param>
/// <param name="RepeatOne">True: the same track plays again and again.</param>
public sealed record MusicChoices(
    bool IsOn = true, double Volume = 0.6, string TrackFileName = "", bool Shuffle = false, bool RepeatOne = false)
{
    /// <summary>The choices on a new computer.</summary>
    public static readonly MusicChoices Starting = new MusicChoices();
}

/// <summary>Keeps the music choices of this computer.</summary>
public interface IMusicChoicesStore
{
    /// <summary>Reads the choices.</summary>
    /// <returns>The saved choices, or <see cref="MusicChoices.Starting"/> when there are none.</returns>
    MusicChoices Load();

    /// <summary>Saves the choices. A failure is not reported: losing a volume setting is no reason to disturb the user.</summary>
    /// <param name="choices">The choices.</param>
    void Save(MusicChoices choices);
}
