// MusicFilesTests.cs
//
// WHAT: checks that every track of the list is really beside the program,
// is credited in music/README.md, and can be read by the sound library on
// this kind of computer (the library has a native part for each system).
//
// WHY NO SOUND IS PLAYED: GitHub's build machines may have no loudspeaker.

using System;
using System.IO;
using System.Linq;
using SoundFlow.Backends.MiniAudio;
using SoundFlow.Providers;
using Worldbuilder.AppHost.OsServices;
using Worldbuilder.Presentation.Music;
using Xunit;

namespace Worldbuilder.AppHost.Tests;

/// <summary>Tests of the files in the "music" folder.</summary>
public sealed class MusicFilesTests
{
    [Fact]
    public void Every_file_is_in_the_list_and_every_track_has_its_file()
    {
        string[] files = Directory.GetFiles(AppFolders.Music(), "*.mp3").Select(path => Path.GetFileName(path)!).Order().ToArray();
        string[] listed = MusicTracks.All.Select(track => track.FileName).Order().ToArray();
        Assert.Equal(listed, files);
    }

    [Fact]
    public void Every_track_is_credited()
    {
        string credits = File.ReadAllText(Path.Combine(AppFolders.Music(), "README.md"));
        foreach (MusicTrack track in MusicTracks.All)
        {
            // One line of the table holds the file, the title and the author.
            string line = Assert.Single(credits.Split('\n'), text => text.StartsWith("| `" + track.FileName + "` |", StringComparison.Ordinal));
            Assert.Contains(track.Title, line);
            Assert.Contains(track.Credit.Replace(" (opengameart.org)", string.Empty).Replace(" (cynicmusic.com, pixelsphere.org)", string.Empty), line);

            // The heading above that line names the licence.
            string heading = credits[..credits.IndexOf(line, StringComparison.Ordinal)].Split('\n').Last(text => text.StartsWith("## ", StringComparison.Ordinal));
            Assert.Contains(track.Author.Licence == MusicLicences.Attribution ? "Attribution 4.0" : "CC0", heading);
            Assert.Contains(track.Credit, MusicTracks.CreditsText);
        }
    }

    [Fact]
    public void The_sound_library_reads_every_track()
    {
        MiniAudioEngine engine;
        try
        {
            engine = new MiniAudioEngine();
        }
        catch (InvalidOperationException problem)
        {
            // The library was found and started, but this computer has no
            // sound system at all. A missing library is another exception
            // (DllNotFoundException) and fails the test, as it must.
            Assert.Skip("No sound system here: " + problem.Message);
            return;
        }

        using (engine)
        {
            foreach (MusicTrack track in MusicTracks.All)
            {
                using FileStream file = File.OpenRead(Path.Combine(AppFolders.Music(), track.FileName));
                using StreamDataProvider reader = SoundOutput.OpenReader(engine, file);

                // The whole track is read, as while playing. The loudspeakers
                // take 48,000 samples a second for each ear, so their number
                // tells whether the track would play at the right speed.
                float[] sound = new float[48000 * 2];
                long samples = 0;
                float loudest = 0;
                int read = reader.ReadBytes(sound);
                while (read > 0)
                {
                    samples += read;
                    loudest = Math.Max(loudest, sound.Take(read).Max());
                    read = reader.ReadBytes(sound);
                }

                double seconds = samples / 2.0 / 48000;
                Assert.InRange(seconds, track.Length.TotalSeconds - 1, track.Length.TotalSeconds + 1);
                Assert.True(loudest > 0.1f, track.Title + " is silent");
            }
        }
    }
}
