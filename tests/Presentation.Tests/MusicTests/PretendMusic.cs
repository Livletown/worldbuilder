// PretendMusic.cs
//
// WHAT: a pretend sound output and a pretend settings file for the tests of
// the music player: they only write down what they are asked.

using System;
using System.Collections.Generic;
using Worldbuilder.Presentation.Music;

namespace Worldbuilder.Presentation.Tests.MusicTests;

/// <summary>Writes down each request, for example "play a.mp3" or "pause".</summary>
public sealed class PretendSound : ISoundOutput
{
    public event Action? Finished;

    public event Action<string>? Failed;

    public List<string> Requests { get; } = new List<string>();

    public double VolumeFactor { get; private set; }

    public TimeSpan Position { get; set; }

    public void Play(string fileName)
    {
        Requests.Add("play " + fileName);
        Position = TimeSpan.Zero;
    }

    public void Pause()
    {
        Requests.Add("pause");
    }

    public void Resume()
    {
        Requests.Add("resume");
    }

    public void Seek(TimeSpan position)
    {
        Requests.Add("seek " + position.TotalSeconds);
        Position = position;
    }

    public void SetVolume(double factor)
    {
        VolumeFactor = factor;
    }

    /// <summary>The track has been played to its end.</summary>
    public void Finish()
    {
        Finished?.Invoke();
    }

    /// <summary>The loudspeakers do not work.</summary>
    public void Fail(string reason)
    {
        Failed?.Invoke(reason);
    }
}

/// <summary>Keeps the choices in memory and counts the savings.</summary>
public sealed class PretendMusicStore : IMusicChoicesStore
{
    public MusicChoices Saved { get; set; } = MusicChoices.Starting;

    public int TimesSaved { get; private set; }

    public MusicChoices Load()
    {
        return Saved;
    }

    public void Save(MusicChoices choices)
    {
        Saved = choices;
        TimesSaved++;
    }
}

/// <summary>Three short tracks: a.mp3, b.mp3 (half as loud) and c.mp3.</summary>
public static class PretendTracks
{
    public static readonly MusicTrack[] All =
    {
        new MusicTrack("a.mp3", "A", "Someone", TimeSpan.FromSeconds(60), 1),
        new MusicTrack("b.mp3", "B", "Someone", TimeSpan.FromSeconds(90), 0.5),
        new MusicTrack("c.mp3", "C", "Someone", TimeSpan.FromSeconds(125), 1),
    };
}
