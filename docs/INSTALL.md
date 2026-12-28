# Installing Worldbuilder

The app is free and not "signed" (signing costs money every year), so Windows
and macOS show one warning the first time. This is expected.

## Windows
1. Download `Worldbuilder-<version>-Windows-Setup.exe` from the Releases page.
2. Open it. If Windows shows "Windows protected your PC", click
   **More info**, then **Run anyway**.
3. Follow the installer. No administrator password is needed. The app goes
   in a **Worldbuilder** folder (normally
   `C:\Users\<you>\AppData\Local\Programs\Worldbuilder`). Since 0.44.1, an
   update of an older copy kept in a "Fantasy Map" folder (the app's first
   name) moves it to "Worldbuilder" and deletes the old folder, unless saved
   maps are in it.

**Later versions** (since 0.96.0): the app says when there is a new one and
installs it in one click ([how](wiki/8-app/updates.md)). The file whose name
contains `Update` on the Releases page is for that; do not download it by hand.

No installer allowed? Download `Worldbuilder-<version>-Windows-Portable.zip`,
unzip it anywhere, and open `Worldbuilder.exe`.

## macOS
The newest version for Mac is
[0.106.1](https://github.com/Livletown/worldbuilder/releases/tag/v0.106.1). A Mac
version comes only once in a while: the versions after it are for Windows, until
the app says that there is a new one for Mac.

1. Find your Mac's chip: Apple menu > **About This Mac**. "Chip: Apple M..."
   means Apple Silicon; "Processor: Intel" means Intel.
2. Download the matching file: `...-macOS-AppleSilicon.zip` or `...-macOS-Intel.zip`.
   They arrive on the page later than the Windows files: if they are missing, come back later.
3. Open the zip and drag **Worldbuilder** into your Applications folder.
4. Open it once. macOS says it cannot check the app; click **Done**.
5. Open **System Settings > Privacy & Security**, scroll down, and click
   **Open Anyway** next to "Worldbuilder". Confirm with your password.
   From then on it opens normally.
6. Had the very first version, called "Fantasy Map"? Drag that old app from
   Applications to the Bin; a zip cannot remove it for you.

## Saving, opening and sharing maps (since 0.1.0)
- **Save** (Ctrl+S, Cmd+S on Mac) keeps your map in **one file** ending in
  `.worldmap` (since 0.65.0), with its background images, flags and
  portraits inside. To share a map, send that file.
- **Double-click** a `.worldmap` file to open it (since 0.67.0; on Windows,
  only with the installer, not with the portable zip). On Windows the map
  opens in a new window; on a Mac, in the open one.
- Maps made before 0.65.0 (`.map.json`, `.map.json.gz`) open as before, and
  Save keeps them as they are. **Save as...** turns one into a `.worldmap`.
- **Save as...** also offers the two older kinds, for a friend whose app is
  older than 0.65.0, or to read the map in a text editor. With those kinds,
  the pictures are files next to the map:
- A **background image** is named after the map: `Europe.map.json` and
  `Europe.background.png`.
  **To share a map with its image, send both files** (or zip the folder).
  Without the image, the map still opens.
- **Flags of states** (since 0.32.0) are saved the same way: one picture
  file per flag next to the map, named `flag-` and 12 letters (for example
  `flag-3f9a0c1d2e4b.svg`). **Send them with the map** (or zip the
  folder). Without them, the map still opens, without its flags.
- **Open...** (Ctrl+O): pick a map file a friend sent you. If your friend's
  app is newer, Worldbuilder either opens the map and keeps what it does not
  understand, or says which version is needed.
- **Autosave**: every 2 minutes, unsaved changes are copied into a private
  folder (never over your own file). If the app or the computer stops
  without saving, the next start offers to recover the map.
