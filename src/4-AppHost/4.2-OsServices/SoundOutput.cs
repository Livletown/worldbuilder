// SoundOutput.cs (subset 4.2 OS services)
//
// WHAT: plays the music files through the computer's loudspeakers, for the
// music player of subset 3.6. The only file that uses the SoundFlow library
// (https://github.com/LSXPrime/SoundFlow, MIT licence).
//
// WHY A QUEUE: opening the loudspeakers and a file takes about a tenth of a
// second [measured], long enough to be felt while drawing. So each request
// (play, pause, seek...) is put in a queue and carried out one after the
// other on a background thread; the window never waits. When a request
// fails, the player is told in words and the app goes on without music.
//
// THE THREADS, in one place:
//   - the window's thread calls the public methods;
//   - the queue's thread touches engine, device and sound, and nobody else does
//     (except Position, which only reads a number);
//   - the library's own thread tells when a track ends; that is only passed
//     on to the window's thread.

using System;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Threading;
using SoundFlow.Abstracts.Devices;
using SoundFlow.Backends.MiniAudio;
using SoundFlow.Components;
using SoundFlow.Providers;
using SoundFlow.Structs;
using Worldbuilder.Presentation.Music;

namespace Worldbuilder.AppHost.OsServices;

/// <summary>Plays the app's music through the loudspeakers (see the file header).</summary>
public sealed class SoundOutput : ISoundOutput, IDisposable
{
    // 48,000 samples per second, stereo: what most loudspeakers use.
    private static readonly AudioFormat Format = AudioFormat.DvdHq;

    // How long closing the app may wait for the queue to end.
    private static readonly TimeSpan LongestWaitAtClose = TimeSpan.FromSeconds(2);

    private readonly string folder;

    // The queue: each request starts when the task before it has ended.
    private Task lastRequest = Task.CompletedTask;

    // Which "Play" is the latest one. A track that ends just as another is
    // chosen is recognised by its older number, and ignored.
    // "volatile": the queue's thread reads it too, and must see the newest value.
    private volatile int latestPlay;

    private MiniAudioEngine? engine;
    private AudioPlaybackDevice? device;
    private volatile OpenSound? sound;
    private float volume = 1;

    /// <summary>Prepares the output; the loudspeakers are opened by the first <see cref="Play"/>.</summary>
    /// <param name="folder">The folder of the music files.</param>
    public SoundOutput(string folder)
    {
        ArgumentException.ThrowIfNullOrEmpty(folder);
        this.folder = folder;
    }

    /// <inheritdoc/>
    public event Action? Finished;

    /// <inheritdoc/>
    public event Action<string>? Failed;

    /// <inheritdoc/>
    public TimeSpan Position
    {
        get
        {
            OpenSound? open = sound;  // read once: the queue may replace it meanwhile
            bool isLatest = open != null && open.PlayNumber == latestPlay;
            return isLatest ? TimeSpan.FromSeconds(open!.Player.Time) : TimeSpan.Zero;
        }
    }

    /// <inheritdoc/>
    public void Play(string fileName)
    {
        latestPlay++;
        int playNumber = latestPlay;
        AddRequest(() =>
        {
            if (playNumber != latestPlay)
            {
                return;  // "Next" was clicked several times: only the last track is opened
            }

            CloseSound();
            OpenDevice();
            sound = Open(fileName, playNumber);
            device!.MasterMixer.AddComponent(sound.Player);
            device.Start();
            sound.Player.Play();
        });
    }

    /// <inheritdoc/>
    public void Pause()
    {
        AddRequest(() =>
        {
            sound?.Player.Pause();
            device?.Stop();  // paused music uses no processor time at all
        });
    }

    /// <inheritdoc/>
    public void Resume()
    {
        AddRequest(() =>
        {
            device?.Start();
            sound?.Player.Play();
        });
    }

    /// <inheritdoc/>
    public void Seek(TimeSpan position)
    {
        AddRequest(() => sound?.Player.Seek(position));
    }

    /// <inheritdoc/>
    public void SetVolume(double factor)
    {
        AddRequest(() =>
        {
            volume = (float)factor;
            if (sound != null)
            {
                sound.Player.Volume = volume;
            }
        });
    }

    /// <summary>Stops the music and gives the loudspeakers back.</summary>
    public void Dispose()
    {
        latestPlay++;  // nothing said by the track being closed matters any more
        AddRequest(CloseEverything);
        lastRequest.Wait(LongestWaitAtClose);
    }

    // Puts a request at the end of the queue. Called on the window's thread only.
    private void AddRequest(Action request)
    {
        int playNumber = latestPlay;
        lastRequest = lastRequest.ContinueWith(ended => CarryOut(request, playNumber), TaskScheduler.Default);
    }

    private void CarryOut(Action request, int playNumber)
    {
        try
        {
            request();
        }
        catch (Exception problem)
        {
            // Every kind of error, on purpose: no loudspeaker, a missing file,
            // a sound driver at fault... Music must never stop the map work.
            // All is closed, so that the next "Play" starts afresh.
            CloseAfterProblem();
            TellWindow(playNumber, () => Failed?.Invoke(problem.Message));
        }
    }

    private void CloseAfterProblem()
    {
        try
        {
            CloseEverything();
        }
        catch (Exception)
        {
            // What failed may refuse to close as well; the first problem is
            // the one worth telling.
            sound = null;
            device = null;
            engine = null;
        }
    }

    // Says something to the player, unless another track was chosen since.
    private void TellWindow(int playNumber, Action tell)
    {
        Dispatcher.UIThread.Post(() =>
        {
            if (playNumber == latestPlay)
            {
                tell();
            }
        });
    }

    private void OpenDevice()
    {
        try
        {
            engine ??= new MiniAudioEngine();

            // "null" asks for the system's default output, so the music
            // follows when the user plugs in headphones [inferred from the
            // library's documentation, not tried on every system].
            device ??= engine.InitializePlaybackDevice(null, Format);
        }
        catch (InvalidOperationException problem)
        {
            // The library's own words mean nothing to most users.
            throw new IOException("no loudspeakers or headphones could be opened.", problem);
        }
    }

    private OpenSound Open(string fileName, int playNumber)
    {
        FileStream file = File.OpenRead(Path.Combine(folder, fileName));
        try
        {
            StreamDataProvider reader = OpenReader(engine!, file);
            SoundPlayer player = new SoundPlayer(engine!, Format, reader) { Volume = volume };
            player.PlaybackEnded += (sender, e) => TellWindow(playNumber, () => Finished?.Invoke());
            return new OpenSound(file, reader, player, playNumber);
        }
        catch
        {
            file.Dispose();
            throw;
        }
    }

    /// <summary>
    /// Opens a music file for reading, converted to the loudspeakers' rate.
    /// The rate must be given: without it, a file recorded at 44,100 samples
    /// per second (most music) would play 9% too fast and too high.
    /// </summary>
    /// <param name="engine">The sound library.</param>
    /// <param name="file">The MP3 file.</param>
    /// <returns>What gives the samples, 48,000 per second for each ear.</returns>
    internal static StreamDataProvider OpenReader(MiniAudioEngine engine, Stream file)
    {
        return new StreamDataProvider(engine, Format, file);
    }

    private void CloseSound()
    {
        OpenSound? open = sound;
        sound = null;
        if (open != null)
        {
            device?.MasterMixer.RemoveComponent(open.Player);
            open.Player.Dispose();
            open.Reader.Dispose();
            open.File.Dispose();
        }
    }

    private void CloseEverything()
    {
        CloseSound();
        device?.Dispose();
        device = null;
        engine?.Dispose();
        engine = null;
    }

    // One open music file, and the parts of the library that read it.
    private sealed record OpenSound(FileStream File, StreamDataProvider Reader, SoundPlayer Player, int PlayNumber);
}
