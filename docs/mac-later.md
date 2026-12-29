# Mac: tested and released only once in a while

Since 27 December 2026, on the project owner's decision, the app is neither
tested nor released on Mac, except when he asks for one version. He does not use
it there, and GitHub has too few free Macs.

- Last version tested on Macs and made for them: **0.106.1** (28 December 2026;
  report: `docs/steps/version-0.106.1.md`).
- For every later version the pause holds again.

**Rule for every change:** if it can behave differently on a Mac (keys, mouse,
windows, fonts, files, sound, drawing), add a line to section 1 with the version.

## 1. To check before the next Mac version
- [ ] `dotnet test` passes on an Apple Silicon Mac and on an Intel Mac. On GitHub's Intel
      Mac, a slow machine, the speed test of 5,000 provinces may exceed its limit.
- [ ] The names of vassals and the line of their overlord (0.88.0), looked at by eye on the
      map and in an exported picture.

Added since 0.106.1:
- [ ] The Conquests window (0.107.0) opens at the right of the main window, wholly on the screen;
      its fronts and arrows look right on a fine screen.

## 2. What only a person with a Mac can check
GitHub's Macs have no loudspeakers, no fine screen and no trackpad. Not checked yet:
- [ ] The music is heard, also when headphones are plugged in (0.60.0). On GitHub
      its sound library starts and opens a track, on macOS 15.
- [ ] A fine ("Retina") screen: no dark lines of wood through the parchment (0.68.0).
- [ ] A trackpad: two fingers over the map and over the chart of the elections (0.99.0).
- [ ] The first opening: **Open Anyway** in System Settings (install guide).
- [ ] A macOS older than 15. The app says 12, but Microsoft supports .NET 10 only on
      newer ones, and the sound library says 26 (Apple Silicon) and 15 (Intel).

## 3. How to make a Mac version
1. On a branch, run the tests on a Mac: a workflow like `ci.yml` with
   `os: [macos-15, macos-15-intel]`. Go through section 1 and correct the faults.
   A job "cancelled" after 15 minutes means that no Mac was free: run it again.
2. In `.github/workflows/release.yml`, write the version's tag in the line `if:` of the
   job `macos`. No other version gets Mac files.
3. Write the version in this file, in the macOS part of `docs/INSTALL.md` and in
   `CLAUDE.md`. Merge, then publish the version as usual (`docs/RELEASING.md`).

To test every change on a Mac again: in `.github/workflows/ci.yml`, write
`os: [windows-2025, macos-15]`, and replace `tests-passed-windows-` with
`tests-passed-windows-mac-` in its two places. Otherwise a proof made on Windows
alone would let "main" skip the Mac tests.

## 4. What the pause risks
A fault that exists only on Macs stays unseen until the next Mac version, and the longer the
pause, the more changes have to be searched for its cause.
