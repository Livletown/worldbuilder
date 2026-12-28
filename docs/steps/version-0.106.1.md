# Report: 0.106.1 on Mac (28 December 2026)

The project owner asked for one up-to-date Mac version. The pause on Mac tests and
releases (`docs/mac-later.md`) holds again for the versions after it.

## What was done
- All tests, on a GitHub Mac with Apple Silicon: passed. On an Intel Mac: 3,284 of 3,286
  passed; the two others are explained under "Known limits" and "Corrected".
- The real app was installed and used on GitHub's Macs by a program that plays the
  mouse and the keys and photographs the screen: macOS 15 and 26 (Apple Silicon) and
  macOS 15 (Intel).
- **Corrected**: the menu bar at the top of a Mac's screen said "Avalonia Application".
  It now says "Worldbuilder" (`Name` in `App.axaml`, 3.3).
- **Corrected**: a Mac asks GitHub for the 100 newest versions instead of 10
  (`AppUpdates.cs`, 4.4): otherwise a rare Mac version could be too far down the list.
- **Corrected**: a test of Generate people > Houses drew its seed by chance and failed with a
  few seeds, on any computer. It now always uses the same seed.
- `release.yml`: the job `macos` runs only for the tag v0.106.1. One Mac builds both
  apps, and the new job `publish-mac` adds them to the release page. Windows users do
  not wait: Macs are scarce on GitHub.

## What was seen to work
- Both apps start; their seal is valid, so macOS offers "Open Anyway" and does not say
  that the app is damaged.
- A `.worldmap` file is called "Worldbuilder map"; opening it shows the map, with the
  app closed and with the app open.
- Splash screen: it closes by itself, by a click, and by a key.
- Select tool: Cmd+click shows the next map mode, Cmd+right click the previous one,
  Ctrl+click selects the whole state.
- Elections: a block dragged into the rule and out of it, the lists of a block, a value
  dragged in the table of Parties; in the chart, the wheel, dragging, and a click that
  chooses an election; the arrows of the historical models; "Read more in Wikipedia".
- Generate people > Houses: a house, a branch and a wedding drawn with the
  mouse, the menu of the right button, Cmd+Z.
- The "Cartographer" theme under the Mac's own title bar.
- A new version is announced, and its button opens the download page.
- The sound library starts and opens a track.

## Not looked at by eye
- The names of vassals and the line of their overlord (0.88.0): only the automatic
  drawing tests, which passed on Apple Silicon.

## What only a person with a Mac can check
Music heard by ear, a fine ("Retina") screen, a trackpad, the "Open Anyway" button, a
macOS older than 15: section 2 of `docs/mac-later.md`.

## Known limits
- On GitHub's Intel Mac, a slow machine, one of the speed tests of large maps goes over its
  limit of 5 seconds: 7.2 seconds in one run, 6.8 in another. The results are correct.
- Choosing Quit in the Mac's Dock while the app has something to save or ask closes the app
  a moment later, but a Mac that is shutting down may say that the app interrupted it
  [inferred].
