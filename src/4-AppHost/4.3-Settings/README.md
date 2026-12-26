# 4.3 Settings

**What it does.** The app's own settings on this computer. Now: the name lists for the Generate buttons (format 1.17), kept in the file `name-lists.json` of the app's folder (`NameListSettings`), with Export and Import of list files to give them to friends; the lineage generator's presets, in `lineage-presets.json` (`LineagePresetSettings`); the choices of the settings window (theme, shortcuts, start...), in `app-settings.json` (`AppPreferenceSettings`); the music choices (on or off, volume, last track...), in `music-settings.json` (`MusicSettings`). `SettingsFileGuard` holds the care these files share. Later: the optional, never forced, update check.

**What it may use / must not do.** May use: sets 1 to 3. Must not use 4.1. It does not know where the app's folder is (4.2 does): 4.1 hands it the folder.

**Why it is built this way.** Settings are per computer, not per map, so they are not stored in the map file (the project owner chose this for the name lists: they must be there in every map). A settings file that cannot be read is copied aside before anything could replace it, so lists are never silently lost.
