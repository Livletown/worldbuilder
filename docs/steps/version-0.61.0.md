# Report: version 0.61.0, a music library (26 December 2026)

The project owner's request: far more music than the two first tracks, and by
several composers. The map file format does not change.

## What was built
- **48 tracks by 17 composers, about 3 hours**, all inside the app: Kevin
  MacLeod (12, with The Britons and Journey To Ascend), Scott Buckley (11),
  RandomMind (8), The Cynic Project (4) and 13 composers with one piece each.
- The list of the player has three headings (Calm, Medieval, Adventure), the
  author under each title, and scrolls to the track that plays.
- Help > Music credits names every piece and its licence; it scrolls too.
- The tracks are about equally loud: the loud ones are played lower, the
  quietest were amplified in their file.

Where: the list in `MusicTracks`, composers in `MusicAuthors`, licences in
`MusicLicences` (all 3.6); the list on the screen in `MusicTrackList` (3.3);
the files and the page of each licence in `music/README.md`.

## Licences [established: read on the page of each piece or author]
Creative Commons By Attribution 4.0 (MacLeod, Buckley: a credit is required)
or CC0 (all the others: public domain, credited anyway).

## Inferred, not asked (say if you want otherwise)
- The headings come from the titles and the authors' own words: nobody
  listened to the pieces.
- The larger files were converted to 128 kilobits per second. Even so, each
  download of the app grows by about 147 MB (184 MB of music in all).

## What is not done
- Playing one heading only, or one's own MP3 files.
- Alexander Nakarada's music (also CC BY 4.0): his files could not be reached.
- Four pieces (Lord of the Land, for example) stay up to 4.6 decibels quieter:
  louder, their peaks would crackle.

## Tests
The tests of 0.60.0 now cover the 48 files (present, credited, read to the
end at the right speed). New: the list opens at the track that plays; the
credits name every author and fit on a small screen.

## Review (separate session, without the writer's context)
11 findings, no blocking bug, all fixed: the credits now say which pieces were
changed; long texts scroll with the keyboard and can be copied; the list
follows the track that plays; stricter tests of credits, licences and moods.

## What to try in the app
1. "Music": scroll the list, click a track of each heading.
2. Turn shuffle on and let it play; tell which pieces do not fit the mood.
3. Help > Music credits.
