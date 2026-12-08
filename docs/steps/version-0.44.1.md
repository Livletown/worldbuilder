# Report: version 0.44.1, the installer says "Worldbuilder" everywhere (8 December 2026)

The project owner's request: "Change any mention of 'Fantasy Map' in the
installer. When the app is installing, install it in a 'Worldbuilder'
[folder], not 'Fantasy Map'." No file format change.

## Why updates still went into "Fantasy Map" (established)
The app was called "Fantasy Map" up to version 0.0.1, installed in a
"Fantasy Map" folder. Inno Setup remembers the folder of the installed
version (`UsePreviousAppDir`, on by default) and reuses it for every update,
so the new folder name in `DefaultDirName` was never used on a computer that
had 0.0.1.

## What was changed (`packaging/windows/Worldbuilder.iss`)
- `UsePreviousAppDir=no` and `DefaultDirName={code:GetInstallFolder}`: a
  first install, or an update of a copy in a folder named "Fantasy Map",
  goes to `{autopf}\Worldbuilder`; any other folder a person chose is kept.
- New `[Code]` section: `RemoveOldFantasyMapFolder` deletes the old
  "Fantasy Map" folder after the new copy is installed, so there are not
  two copies. It keeps the folder if a saved map (`*.map.json*`) is in it.
  The old 0.0.1 clean-up in `[InstallDelete]` is kept.
- `AppPublisher` (shown in "Installed apps") now names the GitHub login.

## Not done
- macOS: the Mac packaging never said "Fantasy Map". A Mac that still has
  the 0.0.1 "Fantasy Map" app keeps it; a zip cannot remove it.
  `docs/INSTALL.md` now says to drag it to the Bin.
- The installer cannot be built on the cloud test machines; it was checked
  by a manual run of the release workflow (see the pull request).

## What to try
Install 0.44.1 over an older version: the "Ready to install" page shows a
`...\Programs\Worldbuilder` folder, and the "Fantasy Map" folder is gone
afterwards. Settings, recent maps and autosaves are in `AppData\Local\Worldbuilder`
and are not touched.
