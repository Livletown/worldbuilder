# Report: version 0.69.0, audit of the large rework (26 December 2026)

The project owner's request: "make an audit at the end to check whether what
you did fits my instructions". Every sentence of the requests behind versions
0.60.0 to 0.68.0 was compared with the running app, seen in about 60 pictures
of its windows. No change of the map file format.

## The requests, one by one
| Request | Before the audit | Now |
|---|---|---|
| Music that plays by itself, easy to turn off, a real player, tracks in the app, many composers | Done (48 tracks, 17 composers) | Same |
| Cartography as a layer apart, switched off completely | Done | Same |
| "Search existing images on the web before designing" | Not done for the medieval symbols: only descriptions had been read | Real maps of 1486 to 1525 looked at; six symbols drawn after them |
| "Like in old medieval maps" | The first style was of the 1600s | Medieval first; the map's cities follow it |
| A new user finds each tool alone | The demo map was a grid of 5,000 random squares | An example world with states, people, dates and drawings |
| No prose in the windows, "i" instead | Long texts left inside boxes, 58 labels with a colon, open filters over each list | Short words, "i", filters folded |
| Short, clear names | "Default look", "(Square only)", River "Width" | "Reset", lines hidden when they do nothing, "Width on screen" |
| A theme without an intruder | City names in modern letters; a stain repeated on the parchment | Theme letters; a texture four times larger |
| Handy shortcuts | "-" shown for zoom out does nothing on a French keyboard | Ctrl and + or - |
| One map file, older files still open | Done | Same |
| Wiki of every feature | Done | Brought up to date |

## What was built
- **Example world** (new subset 1.16, `src/1-Model/1.16-Examples`): File > Demo
  map, and the pictures of the wiki. The grid of 5,000 provinces stays in the
  tests, for speed.
- **Medieval symbols** (`MedievalWoodcutDrawings.cs`): hill, fir, tower, church,
  great city, sea serpent.
- **Lists** (3.5): "Group, sort and filter" folded in every window; it says when
  a filter is on.
- **Line style window**: only the sliders of the shape chosen.
- **State card**: hidden while nothing is selected and with the Cartography tool.
- **Paint**: Shift+click also picks up a group. **Export**: only the choices of
  the format chosen. **City**: one box for its name.
- The project owner's name was taken out of 29 older files (privacy). The
  history of the repository still has it.

## Sources of the drawings
Metropolitan Museum of Art, open collection (metmuseum.org/art/collection/search/):
355761 (Ptolemy, 1525), 338301 (Nuremberg Chronicle, 1493), 338312 and 338300
(Breydenbach, 1486), 466202 (Beatus, about 1180).

## What still does not fit
1. Never tried on a real computer: opening a map by double-click, the Windows 11
   title bar, the sound itself.
2. The title bars of Windows 10 and macOS, and the windows that choose a file,
   keep the look of the computer: intruders in the Cartographer theme.
3. The moods of the music were chosen from titles, without listening. One mood
   alone cannot be played, nor one's own MP3 files.
4. The painted maps before 1450 (Hereford, Catalan Atlas) could not be opened:
   their symbols still come from descriptions.
5. "Select family" and "With spouses" leave out husbands and wives who have
   parents, another marriage or other children on the map. "Add person and
   their descendants" leaves out those of another dynasty.
6. Flags are not in exported pictures.
7. A photo taken with a phone can appear sideways.
8. Links in the wiki need a mouse.

9. Cities and rivers in an exported picture keep the ordinary letters, not
   those of the theme (unless the Cartography layer draws them).

## Inferred, not asked (say if you want otherwise)
- The demo map opens with its drawings, on the map mode of states.
- An exported SVG always has the usual size at first opening.
- "Medieval" goes up to about 1500, to include the first printed maps.

## Review
A separate review read the whole change without knowing its reasons: 17 remarks,
none about lost data or the file format. Corrected: an SVG took the hidden
width of the last PNG; hidden twist and fjords still acted on the line; a
shortcut chosen by the user could lose to the new keys of the zoom; the state
card could be switched on without a word; councillors 179 years old in the demo
map; and texts that were no longer true. Not changed: the map's cities take the
style of most symbols, so one symbol more can change them all (a choice kept in
the map would need a new file format).

## What to try in the app
1. File > Demo map, then Shift+C twice.
2. Cartography, "Decorate all" on a map of yours.
3. Characters: unfold "Group, sort and filter".
