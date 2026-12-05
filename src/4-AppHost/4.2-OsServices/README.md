# 4.2 OS services

**What it does.** Operating-system services: file dialogs, folders, opening links.

**What it may use / must not do.** May use: sets 1 to 3. Must not use 4.1.

**Why it is built this way.** Windows and macOS differ here; keeping these calls together makes the differences easy to find.

Step 6: `AppFolders` (the app's private folder, and its "Recovery" folder for autosaves). File dialogs come from Avalonia, which already handles both systems.
