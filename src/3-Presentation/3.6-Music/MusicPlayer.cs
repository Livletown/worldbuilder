// MusicPlayer.cs (subset 3.6 Music)
//
// WHAT: the rules of the music player: what plays, what comes next, what is
// remembered. The buttons (3.3, MusicControl.cs) call these methods and
// redraw themselves on Changed; the sound comes from ISoundOutput.
//
// THE RULES
//   - Music plays by itself when the app starts, unless it was paused the
//     last time (the project owner's request).
//   - The first track is the last one played, from its beginning.
//   - After the last track of the list comes the first one again.
//   - "Previous" goes back to the start of the track; within its first 3
//     seconds it goes to the track before, as most music players do.
//   - With shuffle, the next track is any other one at random, and
//     "Previous" goes back through the tracks really played.
//
// All methods are called on the window's thread.

using System;
using System.Collections.Generic;
using System.Linq;

namespace Worldbuilder.Presentation.Music;

/// <summary>The music player, without its buttons (see the file header).</summary>
public sealed class MusicPlayer
{
    // Later than this in a track, "Previous" returns to its start.
    private static readonly TimeSpan RestartAfter = TimeSpan.FromSeconds(3);

    private readonly ISoundOutput output;
    private readonly IMusicChoicesStore store;
    private readonly Random random;
    private readonly List<MusicTrack> playedBefore = new List<MusicTrack>();  // the way back of "Previous" with shuffle
    private MusicChoices choices;
    private MusicChoices savedChoices;
    private bool isLoaded;  // true once the output has been given the current track

    /// <summary>Prepares the player; no sound before <see cref="Start"/>.</summary>
    /// <param name="tracks">The tracks, in the order they play; at least one.</param>
    /// <param name="output">Makes the sound.</param>
    /// <param name="store">Remembers the choices.</param>
    /// <param name="random">Picks the tracks of shuffle; tests give one with a fixed seed.</param>
    public MusicPlayer(IReadOnlyList<MusicTrack> tracks, ISoundOutput output, IMusicChoicesStore store, Random? random = null)
    {
        ArgumentNullException.ThrowIfNull(tracks);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(store);
        if (tracks.Count == 0)
        {
            throw new ArgumentException("The music player needs at least one track.", nameof(tracks));
        }

        Tracks = tracks;
        this.output = output;
        this.store = store;
        this.random = random ?? new Random();
        choices = store.Load();
        savedChoices = choices;

        // The remembered track may be gone in this version of the app.
        Current = tracks.FirstOrDefault(track => track.FileName == choices.TrackFileName) ?? tracks[0];
        output.Finished += OnFinished;
        output.Failed += OnFailed;
    }

    /// <summary>Something shown by the buttons has changed (not the position, which moves all the time).</summary>
    public event Action? Changed;

    /// <summary>Every track, in the order they play.</summary>
    public IReadOnlyList<MusicTrack> Tracks { get; }

    /// <summary>The track playing, or paused.</summary>
    public MusicTrack Current { get; private set; }

    /// <summary>True while music plays.</summary>
    public bool IsPlaying { get; private set; }

    /// <summary>Why no sound can be played, in words; null when all is well.</summary>
    public string? Problem { get; private set; }

    /// <summary>How far the current track has been played.</summary>
    public TimeSpan Position
    {
        get
        {
            TimeSpan position = isLoaded ? output.Position : TimeSpan.Zero;
            return position < Current.Length ? position : Current.Length;
        }
    }

    /// <summary>True once a track is open: before the first "play" there is nowhere to move.</summary>
    public bool CanSeek
    {
        get { return isLoaded; }
    }

    /// <summary>How loud the music is, from 0 to 1.</summary>
    public double Volume
    {
        get
        {
            return choices.Volume;
        }

        set
        {
            choices = choices with { Volume = Math.Clamp(value, 0, 1) };
            ApplyVolume();
            Changed?.Invoke();
        }
    }

    /// <summary>True: the next track is picked at random.</summary>
    public bool Shuffle
    {
        get
        {
            return choices.Shuffle;
        }

        set
        {
            choices = choices with { Shuffle = value };
            playedBefore.Clear();
            SaveAndTell();
        }
    }

    /// <summary>True: the current track starts again when it ends.</summary>
    public bool RepeatOne
    {
        get
        {
            return choices.RepeatOne;
        }

        set
        {
            choices = choices with { RepeatOne = value };
            SaveAndTell();
        }
    }

    /// <summary>False when another copy of the app is already open, and may be playing.</summary>
    public bool StartsByItself { get; set; } = true;

    /// <summary>Called once when the main window is open: plays, unless music was paused the last time.</summary>
    public void Start()
    {
        if (choices.IsOn && StartsByItself)
        {
            Play();
        }
    }

    /// <summary>Plays the current track, or continues it after a pause.</summary>
    public void Play()
    {
        if (isLoaded)
        {
            output.Resume();
            IsPlaying = true;
            RememberIsOn(true);
        }
        else
        {
            PlayFromStart(Current);
        }
    }

    /// <summary>Stops the sound, and remembers it for the next start of the app.</summary>
    public void Pause()
    {
        output.Pause();
        IsPlaying = false;
        RememberIsOn(false);
    }

    /// <summary>Plays when paused, pauses when playing.</summary>
    public void PlayOrPause()
    {
        if (IsPlaying)
        {
            Pause();
        }
        else
        {
            Play();
        }
    }

    /// <summary>Plays a track chosen in the list, from its start.</summary>
    /// <param name="track">One of <see cref="Tracks"/>.</param>
    public void PlayTrack(MusicTrack track)
    {
        ArgumentNullException.ThrowIfNull(track);
        if (choices.Shuffle && track != Current)
        {
            playedBefore.Add(Current);
        }

        PlayFromStart(track);
    }

    /// <summary>Plays the next track (see the file header).</summary>
    public void Next()
    {
        PlayTrack(choices.Shuffle ? AnyOtherTrack() : TrackAt(IndexOfCurrent() + 1));
    }

    /// <summary>Goes back to the start of the track, or to the one before (see the file header).</summary>
    public void Previous()
    {
        if (Position > RestartAfter)
        {
            PlayFromStart(Current);
        }
        else if (choices.Shuffle && playedBefore.Count > 0)
        {
            MusicTrack before = playedBefore[playedBefore.Count - 1];
            playedBefore.RemoveAt(playedBefore.Count - 1);
            PlayFromStart(before);
        }
        else
        {
            PlayFromStart(TrackAt(IndexOfCurrent() - 1));
        }
    }

    /// <summary>Moves inside the current track. A paused track stays paused.</summary>
    /// <param name="position">The time from the track's start; kept inside the track.</param>
    public void SeekTo(TimeSpan position)
    {
        if (!isLoaded)
        {
            return;
        }

        long ticks = Math.Clamp(position.Ticks, 0, Current.Length.Ticks);
        output.Seek(TimeSpan.FromTicks(ticks));
    }

    /// <summary>
    /// Saves the choices when they changed. The volume is not saved at each
    /// step of the slider: whoever changes it calls this at the end.
    /// </summary>
    public void Save()
    {
        if (choices != savedChoices)
        {
            store.Save(choices);
            savedChoices = choices;
        }
    }

    private void PlayFromStart(MusicTrack track)
    {
        Current = track;
        Problem = null;
        isLoaded = true;
        IsPlaying = true;
        ApplyVolume();
        output.Play(track.FileName);
        choices = choices with { TrackFileName = track.FileName };
        RememberIsOn(true);
    }

    private void OnFinished()
    {
        if (!IsPlaying)
        {
            // Paused in the very last moment: silence was asked for, so the
            // track is only made ready to play again.
            isLoaded = false;
            Changed?.Invoke();
        }
        else if (choices.RepeatOne)
        {
            PlayFromStart(Current);
        }
        else
        {
            Next();
        }
    }

    // No loudspeaker, for example. The choice "music on" is kept, so music
    // comes back by itself the next time the app starts.
    private void OnFailed(string reason)
    {
        Problem = "The music cannot play: " + reason;
        isLoaded = false;
        IsPlaying = false;
        Changed?.Invoke();
    }

    private void RememberIsOn(bool isOn)
    {
        choices = choices with { IsOn = isOn };
        SaveAndTell();
    }

    private void SaveAndTell()
    {
        Save();
        Changed?.Invoke();
    }

    // The ear hears loudness roughly on a curved scale: with the slider's
    // number used as it is, nearly all the change would be felt in the
    // slider's first quarter. Its square feels even [a common rule of thumb].
    private void ApplyVolume()
    {
        output.SetVolume(choices.Volume * choices.Volume * Current.Loudness);
    }

    private int IndexOfCurrent()
    {
        for (int i = 0; i < Tracks.Count; i++)
        {
            if (Tracks[i] == Current)
            {
                return i;
            }
        }

        return 0;
    }

    // The track at a place in the list; past the end comes the first one, before the first the last one.
    private MusicTrack TrackAt(int index)
    {
        return Tracks[(index + Tracks.Count) % Tracks.Count];
    }

    private MusicTrack AnyOtherTrack()
    {
        MusicTrack[] others = Tracks.Where(track => track != Current).ToArray();
        return others.Length == 0 ? Current : others[random.Next(others.Length)];
    }
}
