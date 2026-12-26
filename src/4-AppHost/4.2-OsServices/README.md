# 4.2 OS services

**What it does.** Operating-system services: file dialogs, folders, opening links.

**What it may use / must not do.** May use: sets 1 to 3. Must not use 4.1.

**Why it is built this way.** Windows and macOS differ here; keeping these calls together makes the differences easy to find.

Step 6: `AppFolders` (the app's private folder, and its "Recovery" folder for autosaves). File dialogs come from Avalonia, which already handles both systems.

Music: `SoundOutput` plays the tracks of subset 3.6 through the computer's loudspeakers, with the SoundFlow library (the only file that uses it). It opens files on a background thread, so the window never waits for it. `FirstCopyMark` tells whether another copy of the app is open, so that two copies do not play two pieces at once.

Themes: `WindowTitleBars` colours the title bars of the windows as the theme asks (Windows 11; other systems keep their own bar).
