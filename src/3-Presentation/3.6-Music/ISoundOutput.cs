// ISoundOutput.cs (subset 3.6 Music)
//
// WHAT: what the music player needs from the computer's loudspeakers: play
// a file, pause, continue, move, set the volume. Only the description; the
// app host (subset 4.2, SoundOutput.cs) carries it out.
//
// WHY AN INTERFACE: the player's rules can be tested with a pretend output,
// and another sound library could be used without touching them.

using System;

namespace Worldbuilder.Presentation.Music;

/// <summary>Plays one sound file at a time. No call waits for the sound: each returns at once.</summary>
public interface ISoundOutput
{
    /// <summary>The file has been played to its end. Raised on the window's thread.</summary>
    event Action? Finished;

    /// <summary>The sound cannot be played; the text says why. Raised on the window's thread.</summary>
    event Action<string>? Failed;

    /// <summary>How far the file has been played.</summary>
    TimeSpan Position { get; }

    /// <summary>Plays a file from its start, in place of the one playing.</summary>
    /// <param name="fileName">The file's name in the "music" folder.</param>
    void Play(string fileName);

    /// <summary>Stops the sound; <see cref="Resume"/> continues from the same place.</summary>
    void Pause();

    /// <summary>Continues after <see cref="Pause"/>.</summary>
    void Resume();

    /// <summary>Goes to another place of the file.</summary>
    /// <param name="position">The time from the start of the file.</param>
    void Seek(TimeSpan position);

    /// <summary>Sets how loud the sound is, now and for the next files.</summary>
    /// <param name="factor">0 = silent, 1 = as recorded.</param>
    void SetVolume(double factor);
}
