# Report: version 0.36.0, your own order of map modes (7 December 2026)

The project owner's follow-up to 0.35.0 (Ctrl+click shows the next map
mode): the user can rearrange the map modes. His choice (decision card):
the order is kept in the map file, and any mode can go anywhere.
**File format 1.21.**

## What changed
- **View > "Order of map modes..."** (`MapModeOrderWindow.cs`): the modes
  as the "Map mode" list shows them, with "Move up", "Move down" and
  "Usual order". Every move is saved at once. The "Map mode" list, the
  keys 1 to 9 and 0, and Ctrl+click with the Select tool follow the order.
- **Rules** (`MapModeOrder.cs`, subset 3.3): modes named in the order come
  first, in that order; the others follow in the usual order (so a new
  attribute's modes appear at the end). Moving a mode makes it jump over
  its neighbour in the list shown; modes the tag filter or "Show hidden"
  leaves out, and keys of removed attributes, keep their places.
- **Model** (subset 1.8): `MapLook.ModeOrder`, part of the look: changing
  it is not an undo step (like the rest of the look) but marks the map as
  changed. "Default look" in the look window keeps the order.
- **File format 1.21** (subset 2.1, `LookJson.cs`): optional `modeOrder`
  list inside `look`, written only when the user chose an order
  (`docs/file-format.md` 2.12). A 1.20 app keeps it as an unknown field of
  the look, unchanged, and shows the usual order. Stored old-version file
  `format-1.21.map.json` added.
- Tests: `MapModeOrderTests` (rules, the window, keys, Ctrl+click, new
  attribute at the end, usual order), `LookFileTests` (saved and read
  back; an empty order writes no look), `OldFileTests` (1.21), `MapLook.SameAs`.

## Select tool keys on a Mac
The project owner's answer (7 December 2026) to the Mac question of
0.35.0: on a Mac, **Cmd+click** shows the next map mode (Cmd+right click
the previous one), and **Ctrl+click**, the Mac's usual right click,
selects the whole group or state like a right click. Only Shift adds to
the selection with the Select tool there. Windows keeps Ctrl+click.
(`SelectTool.MacKeys`, set from the computer the app runs on; the map
view now passes the keys held to the tool, `IRightClickTool`.) Tested
with both sets of keys on every computer.

## Review (separate session, without the writer's context)
Applied: moving a mode while a tag filter or "Show hidden" was active sent
the modes not shown to the end (now they keep their places); "Default
look" wiped the order (now kept); the look window listed modes in the old
order after a move; the order window kept the chosen place instead of the
chosen mode after a change; it now closes when another map is opened;
more tests (filtered moves, duplicate keys, the file).
Written down: keys of removed attributes stay in the order for good (so
an undo of the removal brings the place back); the list only grows.

## Not done
- No drag and drop in the order window (buttons only).

## What to try in the app
1. View > "Order of map modes...": choose a mode, press "Move up" a few
   times. The "Map mode" list and its number keys change at once.
2. Ctrl+click on the map with the Select tool: the modes come in your order.
3. Save, reopen: the order is kept. "Usual order" goes back.
