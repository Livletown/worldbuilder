# Report: version 0.46.0, a history text for each date, under the map (9 December 2026)

The project owner's request: "an integrated history editor: logs of texts
(or lists of events as bullets) for each date. Not automatic generation,
just a helpful tool to type text while having the map side by side."
His choices, among four options each: (1) a panel under the map, half of
the screen with the map, hidden by default; (2) free text with bullets,
bold, underline and italic, user friendly like Word (automatic bullets);
(3) no links to provinces or states for now; (4) the text of the date the
map shows, with an option to see every date's text (a chronicle).
File format 1.25.

## What was built
- View > **Show the history text** (F4), or the **History text** button
  beside the date list: a panel under the map, half of the height; the
  line between them can be dragged; "×" hides it. Hidden when the app starts.
- The panel's bar: the date's name, **B**, **I**, **U** (also Ctrl+B,
  Ctrl+I, Ctrl+U, on a selection or for the next letters), **• List**
  (bullets on the selected lines), and **This date** / **All dates**.
- Automatic bullets: "- " (or "* ") at the start of a line makes a bullet;
  Enter continues the list; Enter on an empty bullet ends it (one step
  left first when indented); Tab and Shift+Tab move a bullet right or left;
  Backspace just after a bullet removes it.
- **This date**: the text of the date the map shows; showing another date
  shows its text. **All dates**: every date's text in order, the map's
  date marked; a click on a date's name shows the map at it; "Write" opens
  that date's text. Texts of deleted dates are listed at the end, with
  "Remove" (one undo step).
- When typing becomes part of the map: when the author leaves the text
  (clicks the map, shows another date, hides the panel, switches to All
  dates), before saving, autosaving, opening another map or closing the
  app, and before any map undo. Then it is ONE map undo step ("Write
  history"). Inside the text, Ctrl+Z and Ctrl+Y undo and redo the typing.
- Where: subset **1.12 Chronicle** (new: `RichText`, `StyledSpan`,
  `TextStyle`, `HistoryNotes`, `RichTextEditing`, `BulletEditing`,
  `TextChange`); 1.5 `SetHistoryNoteCommand`, `INoteCommand`,
  `MapEditorNotes.cs`; 2.1 `NotesJson.cs` (format 1.25, docs/file-format.md
  section 2.20); 3.3 `HistoryPanel*.cs`, `HistoryEditorBox*.cs`,
  `TypingUndo.cs`, `RichTextColouring.cs`, `HistoryChronicleView.cs`,
  `MainWindowHistoryPanel.cs`. The sample map has two texts.
- New package: **Avalonia.AvaloniaEdit 12.0.0** (MIT licence), the text
  editor inside the panel (cursor, selection, wrapping, clipboard, typing
  in every language). Bold, italic, underline and bullets are this app's.

## Why (choices made without asking, inferred)
- Styles are stored beside the plain text, as ranges, not as Markdown or
  HTML marks inside it: no escaping, the file reads plainly, and a new
  kind of style can be added later.
- Bullets are plain "• " characters in the text, so a text reads well anywhere.
- A text belongs to a date's ID, so renaming a date keeps its text. A text
  of a deleted date is kept (Ctrl+Z, or a friend's older app, may bring the
  date back) and shown under "Texts of deleted dates".
- The texts are part of the map file, so friends get them.

## Review (a separate session)
10 findings. Fixed: closing the window right after typing lost the text;
a map undo from another window could throw away typing or break redo (the
typing now goes in first, and no command is recorded during an undo);
Windows line ends ("\r\n") from Enter or a paste broke the bullet rules
(Enter now types "\n", pasted "\r" is changed); AltGr letters were read as
Ctrl shortcuts; autosave missed typing; dragging text lost its styles
(dragging is off); an entry with no letters but a newer app's fields was
dropped (now kept). Written down: a date with the ID "start" in a file
edited by hand would share the "before the first date" text; a bullet
typed while bold is pending is bold.

## Not done
- No links to provinces, states or characters (the owner's choice, for now).
- Copy and paste keeps the letters, not their styles.
- A bullet's text that wraps onto a second line starts at the left edge.
- No numbered lists, headings or colours. Texts are not exported with
  the pictures.
- Next (asked by the owner): a timeline editor with eras and events.

## What to try in the app
1. Open a map with dates (or the sample two-kingdoms map), press F4.
2. Type a sentence, select a word, press Ctrl+B. Type "- Riots", Enter,
   "Fires", Enter, Enter (the list ends).
3. Press Page Down: the panel shows the next date's (empty) text; Page Up
   brings your text back.
4. Click "All dates": every date's text in order; click a date's name.
5. Click the map, press Ctrl+Z: the typing is taken back as one step.
6. Save, reopen: the texts are there.

Tests: `tests/Model.Tests/ChronicleTests/` (texts, styles, bullet rules,
the command), `tests/Storage.Tests/HistoryNotesFileTests.cs` and the 1.25
old-version file, `tests/Presentation.Tests/InterfaceTests/HistoryPanelTests.cs`
(picture `artifacts/visual-tests/history-panel.png`).
