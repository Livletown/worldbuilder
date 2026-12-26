# Report: version 0.60.0, an ambient music player (26 December 2026)

The project owner's request: ambient music while working, playing by itself,
easy to turn off, with a proper player and the tracks inside the app. The map
file format does not change.

## What was built
- **Two buttons at the right of the menu bar**: pause / play, and "Music",
  which opens the player: position in the track (can be moved), previous,
  next, shuffle, repeat, volume, the list of tracks, credits.
- Music starts with the app. After a pause, the next start is silent too.
  Volume, last track, shuffle and repeat are also remembered on this computer
  (`music-settings.json` in the app's folder).
- **Tracks**: Ethereal Relaxation (28 min) and Adventures in Adventureland
  (4 min), by Kevin MacLeod. His licence (CC BY 4.0) asks for a credit: it is
  in the player, in Help > Music credits and in `music/README.md`.
- The louder track is played lower, so both sound about equally loud.

Where: the rules in the new subset 3.6 (`MusicPlayer`), the buttons in 3.3
(`MusicControl`, `MusicPanel`), the sound in 4.2 (`SoundOutput`, with the new
library SoundFlow, MIT licence), the settings in 4.3 (`MusicSettings`).

## Inferred, not asked (say if you want otherwise)
- With two copies of the app open, only the first starts music by itself.
- "Previous" returns to the start of the track after its first 3 seconds.
- Without loudspeakers, no window opens: the player says so when opened.
- The music files are the author's own, not made smaller: each download of
  the app grows by about 39 MB.

## What is not done
- The Britons and Journey To Ascend: their files arrived empty.
- Playing one's own MP3 files.
- Nobody has listened to it yet: it was tested with a pretend sound card. To
  check by ear on Windows and macOS, also when headphones are plugged in.
- The Mac sound library says it was built for macOS 26 (Apple Silicon) and 15
  (Intel). It should work on older ones; if not, the app runs without music.

## Tests
`MusicPlayerTests` (rules), `MusicControlTests` (buttons, with the real mouse
and keys), and the new project `AppHost.Tests` (settings file; every track is
present, credited and read at the right speed).

## Review (separate session, without the writer's context)
11 findings. Fixed: a track with ordinary labels would have played 9% too
fast; a slider moved just before a track change skipped the next track; a
pause in the last moment of a track was undone; two copies of the app played
together; saving could slow drawing; the player blocked Ctrl+S and the F keys;
an incomplete settings file gave silence; the keyboard starts on the play
button. Written down only: a device that fails without saying so is not
noticed; the age of macOS above; no menu entry yet to pause.

## What to try in the app
1. Start the app: music plays. Click pause, restart: silence.
2. "Music": click a track, drag the position, change the volume.
3. Plug in headphones while it plays.
