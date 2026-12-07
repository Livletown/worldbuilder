# Report: version 0.35.0, splash screen at start (7 December 2026)

The project owner's request: a beautiful screen with the app's icon and
its name, shown for 3 seconds when the app opens. No file format change.

## What was built
- `SplashWindow.cs` (subset 3.3): a 560 x 420 card without a title bar:
  the icon (the 1024-pixel picture from `packaging/icon`, now also built
  into the app as `Assets/worldbuilder-icon-1024.png`), the name
  "Worldbuilder", a small red diamond between two golden lines, the motto
  "Maps, realms and their histories" and the version. Colours are taken
  from the icon (parchment, frame gold, banner red, pole brown) and the
  card has a double frame like an old map. It fades in over half a second.
- `StartupSplash.cs` (subset 3.3): the order at start. The splash opens;
  once it has faded in, the main window is built (not yet shown); after
  3 seconds the main window is shown and only THEN the splash closes
  (Avalonia closes the app when its last window closes). A click or any
  key on the splash skips the wait; closing the splash early (Windows
  taskbar) brings the main window instead of quitting; an error while
  building the main window closes the splash and stops the app visibly.
- `App.axaml.cs` starts this sequence instead of opening the main window
  directly.
- Tests: `SplashWindowTests` (the card shows icon, name, motto and
  version, with the banner's red where expected; the main window comes
  only after the waiting time and the splash closes; a key skips the
  wait; the main window is built once; an early close opens the main
  window; an error closes the splash and is thrown again). Picture:
  `artifacts/visual-tests/splash-screen-0.35.0.png`.

## Why built this way
- The main window is built while the splash is shown, after the fade-in
  so the fade does not stutter. The demo map (or the file given at start,
  and the recovery offer) still starts only once the main window opens,
  so the 3 seconds DO add to the time before the map appears (about a
  second for the demo map, inferred).
- The waiting uses `Task.Delay`, not a timer object, because Avalonia's
  test mode runs awaited tasks but not timers; this keeps the timing
  testable with a fraction of a second instead of 3 real seconds.
- Any failure to load the icon shows the card without it: a splash
  screen must never stop the app from starting.

## Review (separate session, without the writer's context)
Applied: an error at the end of the wait no longer leaves a splash
without a title bar stuck on screen (it closes and the error is thrown
again on the window's thread); closing the splash early from the Windows
taskbar brings the main window instead of quitting; the main window is
built after the fade-in; the icon is read at 380 pixels wide instead of
1024 and the window's own icon is the same .ico as the main window's;
the test's waiting time is 2 s (300 ms could fail on a slow machine);
clearer names and comments. Written down: on macOS a key may not reach a
window without a title bar (a click always works; not checked on a Mac);
on macOS a double-clicked map file may arrive as an "open file" event
rather than a command-line argument (older, not part of this change).

## Not done
- No setting to switch the splash off or change its length (the owner
  asked for 3 seconds; easy to add in subset 4.3 later).
- The motto was chosen by the writer; the owner may want another text.

## What to try in the app
1. Start the app: the card appears in the middle of the screen, fades in,
   and after 3 seconds the main window replaces it.
2. Start it again and click the card (or press a key; on macOS perhaps
   only a click works): the main window comes at once.
3. Open a map file by double-clicking it: the splash comes first, then
   the map opens as before.
