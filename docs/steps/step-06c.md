# Step 6c report: border styles redesigned, and custom border styles (5 December 2026)

Step 6c was added on 5 December 2026, after the project owner tested the
step 6b styles in the app and found them "not satisfying at all". The
design was restarted from zero in a discussion thread, tried in a browser
gallery with sliders (project files: `visuals/border-styles-redesign.html`),
and every number below was set there by the project owner ("the default is
perfect for everything", fjords after two more rounds).

## What was built
1. **A new way to make borders: two "walks".** The *big layer* walks along
   the user's stroke; the *small layer* walks along the big layer. A layer
   is *Square* (straight pieces joined by corners near 90 degrees: a
   randomised square wave, never a "stock market graph"), *Smooth* (only
   wide turns), *Few turns* (long straight pieces) or absent. Each walk is
   on a leash: it may stray at most a set distance from the line it follows.
   Where: `WalkSettings`, `WalkLine` (`LocalStep`, `WalkPoint`, `WalkRuler`),
   `LayerWalks`, `WalkStyle` (1.2).
2. **Scale is real.** Every size is in map units, treated as km. A long
   border gets more big bends than a short one; zoomed out, the small layer
   disappears and the big layer remains.
3. **Six built-in styles** (`WalkStyles.cs`), replacing the old list:
   Smooth; Rule (few straight turns); River (version 3: twist that varies
   along a river and between rivers, rounded corners, and where a river
   would cross itself it takes the shortcut, like a meander cut off into an
   oxbow lake); Noisy fractured (mountains); Smooth fractured (political);
   Fjords (noisy fractured plus fjords: bent channels that narrow to a point,
   cut into the land on the RIGHT of the stroke, without small detail; two
   fjords that meet are cut like rivers). `FjordChannel`, `LineTidying` (1.2).
4. **The roughness slider** multiplies every sideways distance: 0.5 is the
   approved look, 1 twice as far, 0.1 a fifth.
5. **Old styles retired, not removed.** They are no longer in the list
   (`StyleRegistry.IsRetired`) but stay registered, so old maps keep their
   recipes.
6. **Custom border styles.** Buttons *New style...*, *Edit style...*,
   *Delete style* beside the style list. The window (`CustomStyleDialog`)
   shows every setting on a slider in plain words with its unit, and a live
   preview of a 700 km and a 140 km line. A custom style is saved IN THE MAP
   (friends get it), through undoable commands (`SaveCustomStyleCommand`,
   `DeleteCustomStyleCommand`, 1.5). Editing adds a new version and keeps
   the old one; names are random (`custom-7k2m...`) and never reused.
7. **File format 1.6**: optional top-level `borderStyles` list
   (`CustomStylesJson`, 2.1; `docs/file-format.md` section 2.11). Version 0.7.0. (Step 9 took format 1.5 and version 0.6.0 while
   this step was in review, so this step moved to 1.6 and 0.7.0.)

## Why it was built this way
- Noise (steps 5 and 6b) looks the same in every direction, which gives
  triangles; a walk of straight pieces gives the requested squares.
- Sizes in km instead of a share of the stroke: the owner's first rule.
- Custom styles live in `MapFeatures` so that their changes reuse the undo
  record of rivers and cities, and travel with the file.
- Loop cut-offs only for small loops (a few big pieces along the guide):
  cutting big loops removed whole parts of U-shaped strokes (review finding).

## Tests
Total after this step: see CI. New: `WalkStyleTests` (corners near 90
degrees, more bends on longer lines, fjords on the right, roughness, U-shaped
strokes, 5000 km strokes, loop cutting, settings refused), fingerprints of
the six new styles in `SameOnEveryComputerTests`, `CustomStyleTests`
(save, edit, delete, undo, names never reused, drawing with a custom style),
`CustomStyleFileTests` (round trip, refusals), `CustomStyleWindowTests`
(style list follows the map, window refusals, a picture of the window).
The general style rules (ends kept, never crossing, same seed same line)
run on the new styles automatically.

## Independent review
A separate review agent found 12 points. Fixed: big loops were cut off
(now only small ones); lower roughness did not calm the line (now every
sideways distance is scaled); custom names could be reused after a delete
(now random); long strokes often fell back to the bare stroke (tiny knots
are now cut before retrying); the preview froze the window (now redrawn
200 ms after the last change); fjords could end past the line; loose name
parsing; a stale event handler and needless list rebuilds; an unclear
preview condition; a wrong message after a refused delete. Written down,
not fixed: unknown fields inside `borderStyles` are not kept (the format
rules now forbid adding any there without a major version); no test checks
directly that the small layer skips fjords (the code path is short and
reviewed).

## Not done
- Restyling an existing border with another style (the "style brush").
- A map scale setting (km per map unit): the app assumes 1 unit = 1 km.
- Exporting or sharing a custom style on its own, outside a map.

## What to try in the app
1. Pick each style in the list and draw a long and a short line.
2. Draw a coast left to right with Fjords: the land is below the line.
3. Draw a river with River; draw several to see how their twist differs.
4. *New style...*: move the sliders and watch the preview; OK; draw with it;
   save, reopen the map: the style is still there. Undo removes it.
