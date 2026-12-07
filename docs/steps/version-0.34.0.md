# Report: version 0.34.0, splash screen at start (7 December 2026)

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
  once it is drawn, the main window is built behind it; after 3 seconds
  the main window is shown and only THEN the splash closes (Avalonia
  closes the app when its last window closes). A click or any key on the
  splash skips the wait.
- `App.axaml.cs` starts this sequence instead of opening the main window
  directly.
- Tests: `SplashWindowTests` (the card shows icon, name, motto and
  version, with the banner's red where expected; the main window comes
  only after the waiting time and the splash closes; a key skips the
  wait; the main window is built once). Picture:
  `artifacts/visual-tests/splash-screen-0.34.0.png`.

## Why built this way
- The main window is built while the splash is shown, so the 3 seconds
  are not added on top of the usual start-up time (inferred: building
  the main window takes a fraction of a second; the demo map is still
  built after the main window opens, as before).
- The waiting uses `Task.Delay`, not a timer object, because Avalonia's
  test mode runs awaited tasks but not timers; this keeps the timing
  testable with a fraction of a second instead of 3 real seconds.
- Any failure to load the icon shows the card without it: a splash
  screen must never stop the app from starting.

## Not done
- No setting to switch the splash off or change its length (the owner
  asked for 3 seconds; easy to add in subset 4.3 later).
- The motto was chosen by the writer; the owner may want another text.

## What to try in the app
1. Start the app: the card appears in the middle of the screen, fades in,
   and after 3 seconds the main window replaces it.
2. Start it again and click the card (or press a key): the main window
   comes at once.
3. Open a map file by double-clicking it: the splash comes first, then
   the map opens as before.
