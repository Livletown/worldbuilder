# Mac: paused, and what to test later

Since 27 December 2026, on the project owner's decision, the app is neither
tested nor released on Mac. The owner does not use it there, and GitHub has too
few free Macs. The Mac code and packaging stay in the repository.

- Last version whose automatic tests passed on a Mac: **0.85.0** (Apple Silicon).
- Last version published for Mac: **0.82.0**.
- **No Mac version is released until every line below is ticked.**

**Rule for every change:** if it can behave differently on a Mac (keys, mouse,
windows, fonts, files, sound, drawing), add a line to section 2 with the version.

## 1. Automatic tests
- [ ] `dotnet test` passes on an Apple Silicon Mac (every change since 0.85.0
      at once: 0.86.0, 0.87.0, 0.88.0 and all later ones). It includes the check
      that the same recipe gives the same borders on Windows and Mac
      (`SameOnEveryComputerTests`).

## 2. To check by hand
Never checked on a Mac, according to the reports in `docs/steps/`:
- [ ] The app installs by following the macOS part of the install guide, and
      starts, on Apple Silicon (section 5 below).
- [ ] The same on an Intel Mac: GitHub builds that app but never starts it (step 0).
- [ ] The oldest macOS that works: the app says 12, but Microsoft supports .NET 10
      only on newer ones (step 0).
- [ ] Select tool: Cmd+click shows the next map mode, Cmd+right click the previous
      one, Ctrl+click selects the whole group or state (0.35.0, 0.38.0).
- [ ] Splash screen: a click closes it; does a key close it too? (0.37.0)
- [ ] Music plays, also when headphones are plugged in. Its sound library was built
      for macOS 26 (Apple Silicon) and 15 (Intel): try an older macOS (0.60.0).
- [ ] "Cartographer" theme on a Mac's fine screen: no dark lines of wood through the
      parchment; the title bar keeps the Mac's look (0.66.0, 0.68.0).
- [ ] Finder shows "Worldbuilder map" for a `.worldmap` file, and a double-click
      opens it, with the app closed and with the app open (0.67.0).
- [ ] The place of vassals' names and of the small overlord line under them, on the
      screen and in PNG and SVG exports (0.88.0).

Added since the pause:
- [ ] World > Elections: drag a block of "Who can vote" into the rule, inside another
      block and out of the rule; drag in the boxes of the page Parties; click on an
      election in the chart (0.90.0).
- [ ] World > Elections, 0.94.0: the lists of a block (trait, values) open under their
      field and close by a click elsewhere; a block is still dragged after that.
- [ ] World > Elections, 0.99.0: the wheel (and the trackpad with two fingers) over the chart
      shows fewer years, dragging moves it, and a click still chooses an election.
- [ ] World > Elections > A historical model, 0.100.0: the arrows of the tree open and close
      its branches; "Read more in Wikipedia" opens the browser.
- [ ] The same country gives the same elections on Windows and Mac: `SameHistoryTests`
      passes (0.90.0).
- [ ] World > Generate people... > Houses: draw a house, its ends, a branch and a wedding
      with the mouse; the right-click menu (also with Ctrl + click); Cmd+Z takes back (0.93.0).
- [ ] "Check for updates..." and the button of a new version: a Mac copy opens the
      download page, it does not replace itself (0.96.0). No Mac hears of a version without a Mac file.

## 3. How to switch the Mac back on
1. `.github/workflows/ci.yml`: write `os: [windows-2025, macos-15]`, and replace
   `tests-passed-windows-` with `tests-passed-windows-mac-` in its two places.
   Otherwise a proof made on Windows alone would let "main" skip the Mac tests.
2. `.github/workflows/release.yml`: delete the line `if: false` of the job
   `macos`, and write `needs: [windows, macos]` in the job `publish`.
3. Do steps 1 and 2 on a branch and correct what the Mac tests find. Then make
   test apps from that branch (GitHub > Actions > Release > **Run workflow**) and
   go through section 2. Merge the branch only when everything is ticked.
4. Put section 5 back into `docs/INSTALL.md`, and correct the sentences about
   the pause in `CLAUDE.md`, `README.md`, `docs/INSTALL.md`, `docs/RELEASING.md`,
   `packaging/README.md` and `tests/README.md`.

## 4. What the pause risks
A fault that exists only on Macs stays unseen until then, and the longer the
pause, the more changes have to be searched for its cause.

## 5. The macOS part of the install guide
1. Find your Mac's chip: Apple menu > **About This Mac**. "Chip: Apple M..."
   means Apple Silicon; "Processor: Intel" means Intel.
2. Download the matching file: `...-macOS-AppleSilicon.zip` or `...-macOS-Intel.zip`.
3. Open the zip and drag **Worldbuilder** into your Applications folder.
4. Open it once. macOS says it cannot check the app; click **Done**.
5. Open **System Settings > Privacy & Security**, scroll down, and click
   **Open Anyway** next to "Worldbuilder". Confirm with your password.
   From then on it opens normally.
6. Had the very first version, called "Fantasy Map"? Drag that old app from
   Applications to the Bin; a zip cannot remove it for you.
