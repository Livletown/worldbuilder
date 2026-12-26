# 3.6 Music

**What it does.** The ambient music player without its buttons: the list of tracks that come with the app (`MusicTracks`) with their composers and licences (`MusicAuthors`, `MusicLicences`), what plays now, play, pause, next, previous, moving inside a track, shuffle, repeat, volume (`MusicPlayer`), and what is remembered between two starts (`MusicChoices`).

**What it may use / must not do.** Uses no other subset. It must not make sound itself nor write files: it asks for both through two descriptions, `ISoundOutput` (carried out by 4.2) and `IMusicChoicesStore` (carried out by 4.3).

**Why it is built this way.** The rules ("what plays after this track?") are plain code, tested with a pretend sound output on computers without loudspeakers. The buttons are one control in 3.3 (`MusicControl`), which can be moved without touching the player.

**Adding a track.** Only music that may be given away with the app: CC0 or CC BY. Put the MP3 file in the `music/` folder at the top of the repository, add a line to `MusicTracks.cs` (its header explains the loudness number), its author to `MusicAuthors.cs`, and a line to `music/README.md`. A test fails when one of them is missing.
