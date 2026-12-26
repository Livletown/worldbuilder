// MusicPlayerTests.cs
//
// WHAT: tests of the music player's rules (subset 3.6), with a pretend sound.

using System;
using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Presentation.Music;
using Xunit;

namespace Worldbuilder.Presentation.Tests.MusicTests;

public sealed class MusicPlayerTests
{
    [Fact]
    public void Tracks_of_one_mood_follow_each_other()
    {
        // The list writes a heading each time the mood changes: no heading may come twice.
        List<string> headings = new List<string>();
        foreach (MusicTrack track in MusicTracks.All)
        {
            if (headings.Count == 0 || headings[^1] != track.Mood)
            {
                headings.Add(track.Mood);
            }
        }

        Assert.Equal(headings.Distinct(), headings);
    }

    private readonly PretendSound sound = new PretendSound();
    private readonly PretendMusicStore store = new PretendMusicStore();

    private MusicPlayer NewPlayer()
    {
        return new MusicPlayer(PretendTracks.All, sound, store, new Random(1));
    }

    private string LastRequest
    {
        get { return sound.Requests[sound.Requests.Count - 1]; }
    }

    [Fact]
    public void Music_plays_by_itself_the_first_time()
    {
        MusicPlayer player = NewPlayer();
        Assert.Empty(sound.Requests);  // silent until the window is open
        player.Start();
        Assert.True(player.IsPlaying);
        Assert.Equal("play a.mp3", LastRequest);
    }

    [Fact]
    public void A_pause_is_remembered_by_the_next_start()
    {
        MusicPlayer first = NewPlayer();
        first.Start();
        first.PlayOrPause();
        Assert.Equal("pause", LastRequest);
        sound.Requests.Clear();
        MusicPlayer second = NewPlayer();
        second.Start();
        Assert.False(second.IsPlaying);
        Assert.Empty(sound.Requests);
        second.PlayOrPause();
        Assert.Equal("play a.mp3", LastRequest);
    }

    [Fact]
    public void A_pause_in_the_last_moment_of_a_track_stays_a_pause()
    {
        MusicPlayer player = NewPlayer();
        player.Start();
        player.Pause();
        sound.Finish();  // was already on its way
        Assert.False(player.IsPlaying);
        Assert.False(store.Saved.IsOn);
        player.Play();
        Assert.Equal("play a.mp3", LastRequest);
    }

    [Fact]
    public void A_second_copy_of_the_app_does_not_start_music_by_itself()
    {
        MusicPlayer player = NewPlayer();
        player.StartsByItself = false;
        player.Start();
        Assert.Empty(sound.Requests);
        Assert.True(store.Saved.IsOn);
    }

    [Fact]
    public void After_a_pause_the_track_continues()
    {
        MusicPlayer player = NewPlayer();
        player.Start();
        player.Pause();
        player.Play();
        Assert.Equal("resume", LastRequest);
    }

    [Fact]
    public void The_last_track_played_starts_the_next_time()
    {
        MusicPlayer first = NewPlayer();
        first.PlayTrack(PretendTracks.All[1]);
        MusicPlayer second = NewPlayer();
        second.Start();
        Assert.Equal("B", second.Current.Title);
    }

    [Fact]
    public void A_remembered_track_that_no_longer_exists_is_replaced_by_the_first()
    {
        store.Saved = MusicChoices.Starting with { TrackFileName = "gone.mp3" };
        Assert.Equal("A", NewPlayer().Current.Title);
    }

    [Fact]
    public void Tracks_follow_each_other_and_start_over()
    {
        MusicPlayer player = NewPlayer();
        player.Start();
        sound.Finish();
        Assert.Equal("B", player.Current.Title);
        player.Next();
        Assert.Equal("C", player.Current.Title);
        sound.Finish();
        Assert.Equal("A", player.Current.Title);
    }

    [Fact]
    public void Previous_returns_to_the_start_then_to_the_track_before()
    {
        MusicPlayer player = NewPlayer();
        player.PlayTrack(PretendTracks.All[1]);
        sound.Position = TimeSpan.FromSeconds(20);
        player.Previous();
        Assert.Equal("B", player.Current.Title);
        Assert.Equal(TimeSpan.Zero, player.Position);
        player.Previous();
        Assert.Equal("A", player.Current.Title);
        player.Previous();
        Assert.Equal("C", player.Current.Title);  // before the first comes the last
    }

    [Fact]
    public void Repeat_plays_the_same_track_but_Next_still_moves_on()
    {
        MusicPlayer player = NewPlayer();
        player.RepeatOne = true;
        player.Start();
        sound.Finish();
        Assert.Equal("A", player.Current.Title);
        Assert.Equal(2, sound.Requests.Count(request => request == "play a.mp3"));
        player.Next();
        Assert.Equal("B", player.Current.Title);
    }

    [Fact]
    public void Shuffle_never_repeats_a_track_at_once_and_Previous_goes_back()
    {
        MusicPlayer player = NewPlayer();
        player.Shuffle = true;
        player.Start();
        List<string> played = new List<string> { player.Current.Title };
        for (int i = 0; i < 20; i++)
        {
            player.Next();
            Assert.NotEqual(played[played.Count - 1], player.Current.Title);
            played.Add(player.Current.Title);
        }

        Assert.Equal(3, played.Distinct().Count());
        for (int i = played.Count - 2; i >= 0; i--)
        {
            player.Previous();
            Assert.Equal(played[i], player.Current.Title);
        }
    }

    [Fact]
    public void The_volume_is_heard_at_once_and_saved_when_asked()
    {
        MusicPlayer player = NewPlayer();
        player.PlayTrack(PretendTracks.All[1]);  // recorded twice too loud, so played at half
        int savedBefore = store.TimesSaved;
        player.Volume = 0.4;
        player.Volume = 0.8;
        Assert.Equal(0.32, sound.VolumeFactor, 6);  // 0.8 x 0.8 x 0.5
        Assert.Equal(savedBefore, store.TimesSaved);
        player.Save();
        player.Save();
        Assert.Equal(savedBefore + 1, store.TimesSaved);
        Assert.Equal(0.8, store.Saved.Volume);
    }

    [Fact]
    public void Moving_stays_inside_the_track_and_waits_for_a_first_play()
    {
        MusicPlayer player = NewPlayer();
        player.SeekTo(TimeSpan.FromSeconds(10));
        Assert.Empty(sound.Requests);
        player.Start();
        player.SeekTo(TimeSpan.FromSeconds(999));
        Assert.Equal("seek 60", LastRequest);
        player.SeekTo(TimeSpan.FromSeconds(-5));
        Assert.Equal("seek 0", LastRequest);
    }

    [Fact]
    public void Without_loudspeakers_the_player_says_why_and_can_try_again()
    {
        MusicPlayer player = NewPlayer();
        player.Start();
        sound.Fail("no sound device.");
        Assert.False(player.IsPlaying);
        Assert.Contains("no sound device.", player.Problem);
        Assert.True(store.Saved.IsOn);  // not a choice of the user: music comes back by itself
        player.Play();
        Assert.Null(player.Problem);
        Assert.Equal("play a.mp3", LastRequest);
    }
}
