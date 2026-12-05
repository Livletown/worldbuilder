# Report: several background images, one shown (0.17.0, 5 December 2026)

The project owner asked for "several backgrounds" and chose, on a card,
"several saved, one shown": the map keeps a list of images and shows one
at a time. **File format 1.8** (a minor version: only an optional field is
added, so 1.7 apps still open the files).

## What was built, and where
1. Model (1.5): `MapDocument.OtherBackgrounds` and
   `MapEditor.OtherBackgrounds` / `SetBackgrounds`: the kept images; a map
   keeps other images only beside a shown one. `MapWithImage.OtherImageBytes`
   carries their bytes.
2. Format (2.1): optional top-level `otherBackgrounds`, each written like
   `background` (`BackgroundJson.cs`). A file with the list but no
   `background` (made by a 1.7 app that removed the shown image) opens with
   the first listed image shown. New stored test file `format-1.8`.
3. Files (2.2, `BackgroundFiles.cs`): with several images, each copy beside
   the map is named after its content (`Europe.background-<12 letters>.jpg`,
   SHA-256), so a save never writes one picture over another one's file.
   With one image, the name stays `Europe.background.png` as before.
4. Window (3.3, `MainWindowSeveralImages.cs`): Background tab buttons
   "Add image..." (the image shown before is kept), "Next image" (goes round
   all of them), "Remove" (the next kept image is shown). The bytes list is
   kept in the same order as the editor's list.

## Choices made without the owner (he can overrule them)
- "Choose image..." still replaces the shown image; "Add image..." keeps it.
- Switching images is not an undo step (like moving the image).
- Copies of removed images stay in the map's folder (deleting files the
  user may still want felt riskier than leaving them).

## Known limits
- In a 1.7 app, "Save as" into another folder copies only the shown image.
- Images whose files cannot be read open without a picture (as before).

## Review
An independent review found 11 points; all fixed or written down here: a
1.8 app refused a file a 1.7 app could make (now opens), a save after
"Next image" could overwrite a picture if the app stopped mid-save (now
named after content), file names could collide with an image whose file
was missing (same fix), leftover copies and the 1.7 "Save as" limit
(documented), this report, a clearer file name, unused usings, one editor
change per click, one parameter name, and a message when adding fails.

## What to try in the app
Background tab: Choose image, then Add image twice; Next image; save, close
and open the map again; Remove.
