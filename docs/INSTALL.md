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

No installer allowed? Download `Worldbuilder-<version>-Windows-Portable.zip`,
unzip it anywhere, and open `Worldbuilder.exe`.

## macOS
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

## Saving, opening and sharing maps (since 0.1.0)
- **Save** (Ctrl+S, Cmd+S on Mac) keeps your map in one file ending in
  `.map.json`: plain text, readable in any text editor.
- **Save as...** can also make a **compressed** file (`.map.json.gz`), about
  3 to 10 times smaller: the best choice for sending a map by e-mail.
  Worldbuilder opens both kinds.
- A **background image** you trace over is saved as a second file next to
  the map, named after it: `Europe.map.json` and `Europe.background.png`.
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
