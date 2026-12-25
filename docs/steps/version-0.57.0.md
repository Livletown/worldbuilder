# Report: version 0.57.0, portraits of characters (25 December 2026)

The project owner's request: "add the possibility to add portraits
(png/jpeg images) for each character". File format 1.29.

## What was built
- Map > Characters...: at the top of a person's details, "Choose
  portrait..." picks a PNG or JPEG picture (10 MB at most). Then "Change
  portrait..." and "Remove portrait". Each is one undo step.
- The portrait is also shown in the person's box in the family tree, and in
  the state panel, in place of the ruler's initials. There, a picture of
  another shape is cut at the sides or at the bottom, so the head stays.
- The picture is saved as a file beside the map file
  (`portrait-` and 12 letters). To share a map with its portraits, those
  files must be sent with it, as for flags.
- "Export / Import characters and states" takes the portraits along.
- Where: 1.9 `CharacterPortrait.cs`, `CharacterBookPictures.cs`; 2.1
  `CharactersJson`; 2.2 `PictureFiles.cs` (was `FlagFiles.cs`); 3.1
  `PortraitPictures.cs`; 3.3 `CharactersWindowPortrait.cs`,
  `EditingSessionPictures.cs`.

## Why it is built this way
- Same rules as the flags of states: the map file stays small text, and the
  name made from the content means a save never replaces another picture.
- A map can have hundreds of portraits, so each is turned into a
  picture only when first shown, at 512 pixels at most. The file is unchanged.
- A picture edited outside the app (cropped in Paint, say) is never replaced
  by a save; it is shown when the map is opened again.

## Inferred, not asked (say if you want otherwise)
- One portrait per person, the same at every date.
- Shown in the family tree and in the state panel too.

## What is not done
- Portraits that change with the date (a child, then an adult).
- Cropping or turning a picture in the app. A phone photo that only says
  "turn me" in its file may be shown on its side.
- Portraits in the list of characters, the house view and the parliament.
- Large files are kept as they are: 300 portraits of 5 MB take 1.5 GB of
  memory while the map is open. Pictures under 1 MB are advised.
- A removed portrait's file stays in the map's folder.

## Tests
- Model: allowed names, name made from the content, the book's picture list.
- Storage: read, saved back, wrong names refused, pictures written and read
  beside the map, clean-up of autosaves, import with new IDs;
  `format-1.29.map.json` added.
- Windows: choose, refuse, change, remove, undo; family tree; state panel;
  save and open.

## Review (separate session, without the writer's context)
12 findings. Fixed: a picture edited outside the app blocked every save, and
could stop autosave (flags too, since 0.32.0); a tiny file holding a huge
picture filled the memory; large photos were slow to show; an import could
show the wrong picture for a file named by hand; refusals were written out
of sight; view mode; unclear comments. Written down only: the memory taken by
large files (above).

## What to try in the app
1. Map > Characters..., pick someone, "Choose portrait...".
2. "Family tree...": the picture is in their box.
3. Give a ruler a portrait, then select a province of their state.
4. Save, and look at the `portrait-...` file beside the map.
