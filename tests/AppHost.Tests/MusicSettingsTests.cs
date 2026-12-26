// MusicSettingsTests.cs
//
// WHAT: checks that the music choices come back after a restart, and that a
// damaged settings file never disturbs the user.

using System;
using System.IO;
using Worldbuilder.AppHost.OsServices;
using Worldbuilder.AppHost.Settings;
using Worldbuilder.Presentation.Music;
using Xunit;

namespace Worldbuilder.AppHost.Tests;

/// <summary>Tests of the file music-settings.json.</summary>
public sealed class MusicSettingsTests : IDisposable
{
    // A folder that does not exist yet, as on a new computer.
    private readonly string folder = Path.Combine(Path.GetTempPath(), "worldbuilder-music-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void On_a_new_computer_music_is_on()
    {
        Assert.Equal(MusicChoices.Starting, new MusicSettings(folder).Load());
        Assert.True(MusicChoices.Starting.IsOn);
    }

    [Fact]
    public void Saved_choices_come_back()
    {
        MusicChoices choices = new MusicChoices(false, 0.25, "ethereal-relaxation.mp3", true, true);
        new MusicSettings(folder).Save(choices);
        Assert.Equal(choices, new MusicSettings(folder).Load());
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("null")]
    [InlineData("")]
    [InlineData("{\"Volume\":\"loud\"}")]
    public void A_damaged_file_gives_the_starting_choices(string content)
    {
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, MusicSettings.FileName), content);
        Assert.Equal(MusicChoices.Starting, new MusicSettings(folder).Load());
    }

    [Fact]
    public void What_is_missing_in_the_file_takes_its_starting_value()
    {
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, MusicSettings.FileName), "{\"Shuffle\":true}");
        Assert.Equal(MusicChoices.Starting with { Shuffle = true }, new MusicSettings(folder).Load());
    }

    [Fact]
    public void Only_one_copy_of_the_app_is_the_first()
    {
        FirstCopyMark first = new FirstCopyMark(folder);
        using (FirstCopyMark second = new FirstCopyMark(folder))
        {
            Assert.True(first.IsFirst);
            Assert.False(second.IsFirst);
        }

        first.Dispose();
        using FirstCopyMark later = new FirstCopyMark(folder);
        Assert.True(later.IsFirst);
    }

    [Fact]
    public void Impossible_values_are_corrected()
    {
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, MusicSettings.FileName), "{\"IsOn\":true,\"Volume\":7,\"TrackFileName\":null}");
        MusicChoices read = new MusicSettings(folder).Load();
        Assert.Equal(1, read.Volume);
        Assert.Equal("", read.TrackFileName);
    }
}
