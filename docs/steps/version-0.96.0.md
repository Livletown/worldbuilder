# 0.96.0: new versions, told and installed from inside the app

**Asked by the project owner**: a "There is a new version available" system, with the possibility to update
the app directly from it.

## What was built
- **A notice.** At start the app asks GitHub for its list of versions. If there is a newer one, a button at the
  end of the menu bar says so. It never interrupts. A version can be skipped; a setting turns the question off.
- **One click.** Help > Check for updates... (or that button) > **Update now**: downloads, checks the file, asks
  about unsaved changes, closes, installs, opens the same map again.
- **A light update.** The music is about 184 of the 239 MB of the installer and seldom changes. A second
  installer without it is published with each version, for copies that already have the same music.
- A portable copy and a Mac cannot replace themselves: they get the notice and a link to the page.
- No change in the map file format. The settings file goes from 1.0 to 1.1 (two new settings).

## Where
- New subset 4.4 Updates: `ReleaseList` (which version, which file), `CheckedDownload`, `AppUpdates`, `ThisCopy`, `RunningMark`.
- 3.3: `IAppUpdates.cs`, `AppUpdateDesk.cs` (the steps, testable without a window), `UpdateWindow.cs`, `MainWindowUpdates.cs`.
- `packaging/windows`: `Worldbuilder.iss` makes both installers; `test-update.ps1` tests them for real, run by the new
  workflow `installer.yml` when the packaging or subset 4.4 changes.
- `music/library-number.txt`: add 1 when the tracks change (a test fails otherwise).

## Choices, and why
- **The usual installer does the work**, not an update library such as Velopack (MIT licence): that would have replaced
  the installer, its choice of folder and the opening of `.worldmap` files by a double-click. The price is a
  download of the whole program each time, instead of only what changed.
- **The installer starts before the app closes**, and waits for it: if Windows or an antivirus blocks it, the app is
  still open and nothing is lost.
- **Only the published file runs**: its SHA-256 fingerprint must be the one GitHub gives. This does not protect from
  someone who takes over the GitHub account; a paid signature would.
- A version is announced only once its installer is on the page, some minutes after its publication.

## Review
A separate review found no blocker. Fixed after it: what was drawn while a large map was being saved was lost when
closing (an old fault of the normal close too: the app now asks again); a download stopped at its last instant still
installed; the app could close in the middle of other work at the end of a download (it now waits for a click unless the
Updates window is in front); a map given by a relative path was not reopened; a copy of the app could delete the
installer downloaded by another; the installer test did not run when its wiring changed.

## What is not done
- People with a version older than 0.96.0 must install this one by hand: they do not have the notice yet.
- What changed in a version is not shown: the release pages only hold the install guide.
- Several open copies must be closed by hand before an update.
- Never seen on a real computer outside GitHub's test machine; not tried on a Mac (`docs/mac-later.md`).

## What to try in the app
1. Help > Check for updates...: it says that you have the newest version.
2. When a later version is published: click the button at the end of the menu bar, then **Update now**.
3. File > Settings... > Start and saving > Look for new versions at start.
