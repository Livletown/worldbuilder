# Report: version 0.34.0, paste a list of names (7 December 2026)

The project owner asked for a way to paste a CSV list of names into the
name generator, choosing whether they are first names or family names.
No file format change (name lists are app settings, not map data).

## What was built
- `NameCsv.cs` (subset 1.10): reads a pasted CSV text. The separator is
  found by itself (tab from a spreadsheet, semicolon, comma, or one name
  per line); quoted fields follow RFC 4180 ("Smith, John" stays one name,
  "" is one quote); Windows and old Mac line ends and empty lines are
  fine; a quote never closed is read as a letter, so the rest of the text
  does not become one long name. It takes one column or all, skips a
  heading row, keeps a name met twice once, and guesses a heading when the
  first row has a word such as "name", "nom" or "prénom".
- `NameList.WithAdded` (subset 1.10): adds names at the end of a part of a
  list; a name already there (case ignored) is not added again.
- `PasteNamesWindow.cs` and `NameListsWindowPaste.cs` (subset 3.3): the
  button "Paste a list..." under the shown list in Map > Name lists... The
  window has a box to paste into, "These names are:" (first names of men,
  of women, of both; family names, which are the lineage names; state
  names; province and city names), "Take the column:" when the text has
  several columns, "The first line is a heading" and a line showing how
  many names were found and the first eight. "Add" is greyed while no
  name is found.
- Tests: `NameCsvTests` (Model), `PasteNamesTests` (Presentation).

## Review (separate session, without the writer's context)
Applied: the heading box is guessed again only when the first row
changes (an unticked box stayed unticked only until the next key); an
unclosed quote no longer swallows the rest of the text; a quoted field
with line breaks gives one name per line; a name typed in the list's name
box before pressing Paste is applied first; the separator is found with
the same quote rule as the reading (O"Brien, Smith has two fields); a
lone "\r" ends a line; "Add" is disabled when nothing would be added; the
heading guess matches whole words only ("Nomvula" is not a heading); a
duplicate loop removed; a simpler "field started" flag.

## Not done
- A column of sexes ("M"/"F") beside first names is not used to sort the
  names into men's and women's lists: choose the column of names, and
  paste the men and the women separately, or as "both".
- Pasting replaces nothing: to replace a box, empty it first (Ctrl+A,
  Delete), then paste.

## What to try in the app
1. Map > Name lists..., make or pick a list, press "Paste a list...".
2. In a spreadsheet, copy two columns "First name" and "Family name" with
   some rows, paste them: the heading box is ticked; pick "Take the
   column: Column 2 (Family name)" and "Family names (lineage names)",
   then Add. The names appear at the end of the lineage names box.
3. Paste "Ada, Bea, Cyn" as "First names (both men and women)": they go
   into both first-name boxes. Close the window to save the lists.
