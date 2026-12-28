# Worldbuilder map file format, version 1.43

A map is a JSON text, readable in any text editor (design decision 8). It is
kept in one of three kinds of files (section 5): alone in a `.map.json` file,
the same compressed (`.map.json.gz`), or, since 0.65.0, inside a `.worldmap`
file together with its pictures. The text is the same in all three.
It is UTF-8 with "\n" line ends. Example:
[samples/two-kingdoms.map.json](../samples/two-kingdoms.map.json).
Code: `src/2-Storage/2.1-FormatAndVersions/`.

## 1. The top of the file

| Field | Type | Meaning |
|---|---|---|
| `format` | text | Always `"worldbuilder-map"`. Files without it are refused. |
| `formatVersion` | text | `"major.minor"`, for example `"1.0"`. See section 3. |
| `points` | list | Junction points (2.1). |
| `borders` | list | Border lines between points (2.2). |
| `provinces` | list | Provinces (2.3). |
| `background` | object | Optional, since 1.1: the background image (2.4), the one shown. |
| `otherBackgrounds` | list | Optional, since 1.8: other background images, kept but not shown (2.4). Only beside `background`. |
| `backgroundAngles` | object | Optional, since 1.23: the turn of background images, in degrees, under their file names (2.4). |
| `attributes` | list | Optional, since 1.2: the attributes the user created (2.5). Written right after `formatVersion`. |
| `rivers` | list | Optional, since 1.4: rivers (2.7). |
| `cities` | list | Optional, since 1.4: cities (2.8). |
| `dates` | list | Optional, since 1.5: the history's dates (2.9). Written right after `attributes`. |
| `borderStyles` | list | Optional, since 1.6: the map's custom border styles (2.11). |
| `look` | object | Optional, since 1.10: how names of regions and borders look (2.12). Written only when it differs from the default look. |
| `characters` | list | Optional, since 1.13: the people of the world (2.13). Written only when the map has characters. |
| `marriages` | list | Optional, since 1.13: marriages between characters (2.13). Written only when there is one. |
| `lineages` | list | Optional, since 1.14: dynasties and houses (2.14). Written only when there is one. |
| `functions` | list | Optional, since 1.15: the functions of states (2.15). Written only when there is one. |
| `holdings` | list | Optional, since 1.15: who holds which function, and when (2.15). Written only when there is one. |
| `claims` | list | Optional, since 1.39: who says a function is theirs without holding it (2.15). Written only when there is one. |
| `characterAttributes` | list | Optional, since 1.16: the attributes of characters (2.16). Written only when there is one. |
| `stateAttributes` | list | Optional, since 1.18: the attributes of states (2.17). Written only when there is one. |
| `stateValues` | list | Optional, since 1.18: the states' dated values of them (2.17). Written only when there is one. |
| `relationKinds` | list | Optional, since 1.19: the kinds of relation between states (2.18). Written only when there is one. |
| `relations` | list | Optional, since 1.19: dated relations between two states (2.18). Written only when there is one. |
| `leagues` | list | Optional, since 1.19: leagues of states, with members joining and leaving (2.18). Written only when there is one. |
| `flags` | list | Optional, since 1.20: the flags of states, each from a number on; the pictures are files beside the map file (2.19). Written only when there is one. |
| `historyNotes` | object | Optional, since 1.25: the history texts, one per date (2.20). Written only when there is one. |
| `timeline` | object | Optional, since 1.26: the timeline's periods, events and rulers row (2.21). Written only when there is one. |
| `viewMode` | true/false | Optional, since 1.27: `true` when the map was saved in view mode: it opens unchangeable (every map mode, date and window can still be looked at) until File > View mode is unticked. Written only when `true`; missing means `false`. Anything but `true` or `false` is a file problem. |
| `listFolders` | list | Optional, since 1.30: the folders of the lists of objects (2.22). Written only when there is one. |
| `societies` | list | Optional, since 1.37: the countries of the election simulator (2.23). Written only when there is one. |

Coordinates: X grows to the right, Y grows **downwards** (like SVG).

**Files of characters and states (0.33.0).** "Export characters and
states" writes an ordinary map file with empty `points`, `borders` and
`provinces`: only the `states` attributes (2.5.2, without province
values), the `dates` their dated links name, and the characters' lists
(2.13 to 2.19), with flag pictures beside it. Nothing new in the format:
it opens as a map. "Import characters and states" reads such a file, or
any map file, and gives every imported thing a new ID before adding it
(a date with the number of one of the open map's dates takes that date's ID).
The renaming replaces every text value equal to an ID of the file, so a
name or text that is exactly such an ID (`"st-france"`) would change too;
IDs used as field NAMES inside unknown fields are not renamed. Functions,
values, relations, flags and holdings naming a state or character that no
longer exists are not exported.

## 2. Elements

Every ID must be unique in the whole file. The app makes random IDs such as
`"bd-7k2m9q4x1c0z"` (prefix `pt-`, `bd-`, `pv-`, `at-` for attributes or
`ch-` for choices, `rv-` for rivers, `ct-` for cities, `dt-` for dates, then 12 random characters),
so two friends' copies can be merged later. Any non-empty text is accepted.

### 2.1 Point
`{ "id": "pt-...", "x": 100, "y": 0 }`: a place where borders meet.

### 2.2 Border
```json
{ "id": "bd-...", "start": "pt-...", "end": "pt-...",
  "line": [x1, y1, x2, y2, ...],
  "recipe": { "guide": [x1, y1, ...], "style": "river", "styleVersion": 1,
              "roughness": 0.35, "seed": 7 } }
```
- `line`: the final, drawn line, as pairs of numbers, **without** the start
  and end points (they come from the points named by `start` and `end`).
  Empty for a straight border.
- A border may start and end at the same point (a loop, e.g. an island's
  coast); its `line` then needs at least 2 positions.
- `recipe` (optional): how the line was generated (decision 8b). `guide` is
  the rough line drawn by the user (at least 2 positions); `style` a terrain
  style name; `styleVersion` 1 or more; `roughness` from 0 to 1; `seed` a
  whole number from -2147483648 to 2147483647.

### 2.3 Province
```json
{ "id": "pv-...", "name": "Westmarch",
  "rings": [ [ { "border": "bd-...", "reversed": false }, ... ], ... ] }
```
- `rings[0]` is the outer edge; further rings are holes (a lake, or another
  province inside).
- `values` (optional, since 1.2): the province's attribute values (2.6).
- A ring is a closed walk: each step follows a border forwards
  (`"reversed": false`, start to end) or backwards; each step ends where the
  next begins, and the last ends where the first began.

### 2.4 Background image (since 1.1)
```json
"background": { "file": "Europe.background.png",
                "x": 0, "y": 0, "width": 1600, "height": 1000 }
```
- `file`: the image file, in the SAME folder as the map file (the project owner's choice,
  5 December 2026: a copy beside the map, not inside it). A plain file name:
  no folders, no `..`, no `\ / : < > " | ? *`. The app names its copy after
  the map: `Europe.map.json` gets `Europe.background.png`.
- `x`, `y`: the image's top-left corner on the map; `width`, `height`: its
  size, in map units, above 0.
- No other field is allowed inside `background` (see section 3).
- In a one-file map (section 5) the image is inside the file. Otherwise, to
  share a map with its image, send both files. A map whose image is
  missing still opens, without the picture.
- Since 1.8, `otherBackgrounds` lists more images kept with the map, each
  written exactly like `background` (the project owner's choice, 5 December
  2026: several images saved, one shown at a time). With several images
  the app names EVERY copy after its content (12 letters of a SHA-256
  fingerprint): `Europe.background-3f9a0c1d2e4b.jpg`, so a save never writes
  one picture over the file of another (safe if the app stops mid-save).
  Copies the map no longer names (a removed image) are left in the folder.
- A file with `otherBackgrounds` but no `background` (a 1.7 app removed the
  shown image and kept the list) opens with the first listed image shown.
  Unknown fields inside the list's objects are refused, as in `background`.
- Since 1.23, `backgroundAngles` turns images round the centre of their
  box, clockwise on screen for a positive angle, from -180 (excluded) to
  180 degrees (other numbers are brought into this range when read):
  `"backgroundAngles": { "Europe.background.png": 12.5 }`.
  `x`, `y`, `width` and `height` stay the box BEFORE the turn. An image
  not listed is not turned; a name matching no image is ignored. It is a
  field of its own because a field inside `background` would be refused by
  older apps (section 3); a 1.22 app keeps it unchanged and shows the
  images unturned. Known limits: the same picture file listed twice (shown
  and kept; copies are named after their content) has one angle, the
  shown image's, after a save; and a 1.22 app that renames the copies
  when saving several images loses their angles (the images stay).

### 2.5 Attributes (since 1.2)
No attribute is built in: the user creates them (the project owner's rule, step 7), and
each becomes a map mode. Four kinds (the project owner's choice, 5 December 2026):
```json
"attributes": [
  { "id": "at-...", "name": "Culture", "kind": "category",
    "choices": [ { "id": "ch-...", "name": "Breton", "colour": "#3a7bd5" } ] },
  { "id": "at-...", "name": "Population", "kind": "number",
    "low": 0, "high": 100000, "lowColour": "#ffffff", "highColour": "#1b5e20" },
  { "id": "at-...", "name": "Notes", "kind": "text" },
  { "id": "at-...", "name": "Coastal", "kind": "yesNo",
    "yesColour": "#3c8d4f", "noColour": "#c9cfd6" } ]
```
- `kind`: `category`, `number`, `text`, `yesNo`, (since 1.3) `groups` or (since 1.12) `states`. Colours are `"#rrggbb"`.
- `category`: `choices`, each with its own ID (unique in the whole file), a
  name and a colour. Provinces store the choice's ID, so renaming a choice
  changes one line.
- `number`: provinces with `low` or less get `lowColour`, `high` or more get
  `highColour`, and values in between a blend; `high` must be above `low`.
- `text`: no colour fields (the map shows "has a text" in one colour).
- Fields of another kind (for example `choices` in a number) are refused.
  Unknown fields in an attribute or a choice are kept (section 3).
- An attribute whose `kind` the app does not know (made by a newer
  version) is kept unchanged, with its values, and not shown.
- `tags` (optional, since 1.11): a list of words, for example
  `["faith", "draft"]`, used to sort and filter attributes in the app.
  `hidden` (optional, since 1.11): `true` when the attribute is left out of
  the map mode list (View > Show hidden lists it again). Both are allowed on
  every kind, and on groups. Left out when empty or not hidden.
- A choice may have `favourite` (optional, since 1.11): `true` when the user
  starred it; with more than 10 choices the Paint tool lists only the
  starred ones (unless "All" is ticked).
- A choice may have `nameList` (optional, since 1.17, also in
  `characterAttributes`): the NAME of a list of names kept in the app's
  settings on each computer (not in the map), for example
  `"nameList": "Runian names"`. The Generate buttons pick names for people
  and provinces with this value from that list. A name of a list that is
  not on this computer is kept; Generate then uses another list.
- `groups` (since 1.3): a group family (2.5.1).
- `states` (since 1.12): states inside states (2.5.2).

#### 2.5.1 Group families (since 1.3)
A family of nested groups of whole provinces, all named by the user, for
example "Geography" with areas inside regions, or "Church" with parishes
inside dioceses. Families are independent: a diocese may cover parts of two
regions. Inside one family, groups nest cleanly.
```json
{ "id": "at-...", "name": "Geography", "kind": "groups",
  "levels": [ { "id": "lv-...", "name": "Area" }, { "id": "lv-...", "name": "Region" } ],
  "groups": [ { "id": "gr-leon", "name": "Léon", "colour": "#c62828", "level": "lv-area", "parent": "gr-brittany" },
              { "id": "gr-brittany", "name": "Brittany", "colour": "#1565c0", "level": "lv-region" } ] }
```
- `levels`: at least one, from the smallest to the largest. Each level is a map mode.
- `groups`: each on one `level`; `parent` (optional) is the group it lies
  in and must be on the level just above. So a province is in at most one
  group per level.
- `favourite` (optional, since 1.9): `true` when the user starred the group;
  starred groups come first in the app's lists. Left out when not starred.
- `lastUsed` (optional, since 1.9): a whole number, 0 or more, that grows
  each time provinces are put in the group: the biggest is the group used
  last. A counter, not a date, so the file never depends on a clock. Left
  out when the group was never used (0).
- `overlapping` (optional, since 1.11, on the family): `true` when a group
  may lie in several groups of the level just above. Then a group may have
  `otherParents`: a list of group IDs of the level just above, besides its
  `parent` (which it needs), each named once and never equal to `parent`.
  Its provinces belong to each of those larger groups; the app draws them
  striped. An app of 1.10 sees only `parent`. Links in `otherParents` that
  no longer fit (a group gone or moved to another level by a 1.10 app) are
  dropped on reading.
- `parentChanges` (optional, since 1.11, on a group): dated moves to other
  larger groups, each "from this date on", as in province histories:
  `[ { "date": "dt-...", "parent": "gr-..." }, { "date": "dt-..." } ]`.
  `parent` left out means "in no larger group" from that date; an
  overlapping family may add `otherParents`. `parent` and `otherParents` of
  the group itself hold before the first change. Each change has its own
  date. On reading, a change at a date that no longer exists is dropped,
  and a larger group that no longer fits is left out (both can happen
  after a 1.10 app edits the file). Unknown fields in a change are kept.
- Level and group IDs are unique in the whole file. Unknown fields in a
  level or a group are kept.

#### 2.5.2 States (since 1.12)
States inside states at any depth (no named levels), linked by dated links
whose kinds the user creates (substate, vassal, tributary...). A province's
value is its own state, the smallest one it belongs to.
```json
{ "id": "at-...", "name": "States", "kind": "states",
  "linkKinds": [ { "id": "lk-sub", "name": "Substate", "drawnInUpperColour": true },
                 { "id": "lk-vas", "name": "Vassal", "drawnInUpperColour": false } ],
  "states": [ { "id": "st-france", "name": "France", "colour": "#1565c0" },
              { "id": "st-burgundy", "name": "Burgundy", "colour": "#c62828",
                "upper": "st-france", "link": "lk-vas",
                "linkChanges": [ { "date": "dt-1477", "upper": "st-france", "link": "lk-sub" },
                                 { "date": "dt-1600" } ] } ] }
```
- `linkKinds`: the kinds of link, each with `drawnInUpperColour`: `true`
  when a state linked this way takes its upper state's colour on the map
  modes above it (a substate), `false` when it keeps its own (a vassal).
  Since 1.33, `lowerColour` (optional, only with `false`): `stripes` (its
  own colour, striped with its upper state's) or `shade` (a lighter or
  darker shade of its upper state's colour); another word is kept and
  counts as its own colour. `namedWithUpper` (optional, `true` or left
  out): its name on the map is in italic, with its upper state in brackets under it.
- `states`: each with a name and colour. Since 1.34 the name is the SHORT
  one ("France", "USSR"); `title` (optional, "Kingdom of") goes before it in
  the long name; `longName` (optional) is a long name written by hand, used
  instead of the title and the short name. `upper` and `link` (together, or
  both left out) say which state it lies under at the start, and how.
  A state never lies under itself, and links never go round in a circle
  at the start (the file is refused otherwise). A circle at a later date
  only (a file edited by hand) is cut on reading: the state that closes
  it lies under no state from that date, and the map opens.
- `linkChanges` (optional): dated link changes, each "from this date on",
  as in province histories; `upper` and `link` left out mean "under no
  state" from that date. Each change has its own date. A change at a date
  that no longer exists is dropped on reading (a 1.11 app keeps the whole
  attribute raw but may delete a date).
- `favourite`, `lastUsed`, `tags` and `hidden` (optional) work as for groups.
- Kind-of-link and state IDs are unique in the whole file. Unknown fields
  in a kind, a state or a link change are kept.

### 2.6 Province values (since 1.2)
```json
"values": { "at-culture": "ch-breton", "at-population": 12000,
            "at-notes": "Founded in 1066.", "at-coastal": true }
```
One entry per attribute the province has a value for (none: no entry, and
no `values` field at all when the province has no value). A category gives
one of its choices' IDs; a number a number; a text attribute text; a yes/no
attribute `true` or `false`; a group family (1.3) the ID of the province's
own, smallest group (its larger groups follow from the parents); a States
attribute (1.12) the ID of its own state. Each key must name an attribute of the file.
When a line cuts a province in two, the new piece gets the values of the
province it was cut from.

### 2.7 Rivers (since 1.4)
Rivers are lines on the map that are not province borders (step 7b).
```json
"rivers": [
  { "id": "rv-...", "name": "Aulne", "line": [x1, y1, x2, y2, ...],
    "recipe": { "guide": [...], "style": "river", "styleVersion": 1, "roughness": 0.4, "seed": 7 },
    "magnet": false, "split": false, "channel": true, "channelWidth": 12 } ]
```
- `line`: the river's final line, at least 2 positions (all of them, ends
  included, unlike a border's `line`).
- `recipe` (optional): as for a border (2.2), when the river was drawn
  with a terrain style.
- Three effects, each `true` or `false`, all the user's choice (the project owner,
  5 December 2026):
  - `magnet`: lines drawn with the pen near the river snap onto it;
  - `split`: the river also cuts the provinces it crosses (those cuts are
    ordinary borders, saved in `borders`);
  - `channel`: the river carves a strip of water `channelWidth` map units
    wide (above 0) at its mouth, like a fjord: since app version 0.8.1 it
    narrows to a sharp tip at an end on land (the format is unchanged; only
    newly carved channels get the new shape). The carved shapes are ordinary borders and
    provinces; only the effect is saved here, not how to give the land back
    (that record is kept in memory while the map is open).
- Unknown fields in a river are kept.

### 2.8 Cities (since 1.4)
```json
"cities": [ { "id": "ct-...", "name": "Kemper", "x": 120, "y": 80 } ]
```
A named place, drawn as a small square. Unknown fields are kept.

Since 1.7 (step 10c) a city may also have `values` and `history`, written
exactly like a province's (2.6, 2.10): cities have the same attributes as
provinces, group families included (a city's group value is its own,
smallest group, as for a province).
```json
{ "id": "ct-...", "name": "Kemper", "x": 120, "y": 80,
  "values": { "at-culture": "ch-breton" },
  "history": { "at-culture": [ { "date": "dt-1066", "value": "ch-ash" } ] } }
```
Forgiven on purpose: a city value or dated change that names an attribute,
a choice or a date that does not exist, or that has the wrong kind, is left
out and the file is still opened. A 1.6 app keeps these fields as unknown
fields without reading them, so after its user deletes an attribute, a
choice or a date, the kept city values may name something gone. Still refused: a city `values` or `history` that is not
an object in curly brackets, which no app writes.

### 2.9 Dates (since 1.5)
The history's dates (step 9). Province shapes never change with time;
only attribute values do (design decision 9a).
```json
"dates": [ { "id": "dt-...", "label": "Year 1066, the Crossing", "order": 1066 } ]
```
- `label`: any text the author likes (any calendar, era or wording); not empty.
- `order`: a number that puts the dates in order (smaller first); it may be
  negative or have decimals. Two dates may not share a number. The app does
  no calendar arithmetic (design decision 9b).
- Written sorted by `order`. Unknown fields in a date are kept.

### 2.10 Province history (since 1.5)
```json
"history": { "at-owner": [ { "date": "dt-1066", "value": "ch-ash" },
                           { "date": "dt-1204", "value": null } ] }
```
For each attribute, the changes of the province's value: "from this date
on, the value is this" (`null`: no value from this date on). A value is
written as in `values` (2.6). The `values` of a province are its values
before the first date ("starting values"). The value at a date is the one
of the latest change at or before it; without one, the starting value.
- At most one change per date per attribute; written sorted by date.
- Unknown fields in a change are kept.
- Forgiven on purpose, because apps of format 1.4 or older keep `history`
  without understanding it: the history of an attribute that no longer
  exists is left out, and a value naming a choice or group that no longer
  exists is read as `null` (for a group, unlike inside the app, the value
  does not move to the larger group: the file no longer says which it was).
- When a line cuts a province in two, the new piece gets the history too.

### 2.11 Custom border styles (since 1.6)
```json
"borderStyles": [
  { "name": "custom-1", "version": 1, "displayName": "Desert border",
    "big":   { "shape": "square", "pieceLength": 56, "maxDistance": 20,
               "cornerVariety": 11, "acuteShare": 0.18, "widestTurn": 45 },
    "small": { "shape": "smooth", "pieceLength": 14, "maxDistance": 5.5,
               "cornerVariety": 45, "acuteShare": 0, "widestTurn": 45 },
    "roundCorners": false,
    "twist":  { "twist": 0.3, "changeAlongRiver": 1, "changeBetweenRivers": 0.3 },
    "fjords": { "chance": 0.6, "startsFrom": 0.4, "length": 3, "mouthWidth": 22, "bend": 35 } } ]
```
Border styles the user made for this map (step 6c). One entry per
VERSION: editing a style adds the next version, and old versions stay, so a
border's recipe (`style`, `styleVersion`) still names what made it.
- `name`: `custom-` and 1 to 40 small letters or digits (the app picks them at random); `version`: 1 or more; the pair is unique.
- `shape`: `none`, `smooth`, `square` or `fewTurns` (big layer only).
- Sizes are in map units (the app treats them as km): `pieceLength` 0.5 to
  5000, `maxDistance` 0 to 5000; angles 0 to 80 degrees; shares 0 to 1.
- `twist` and `fjords` are optional (absent = none). Fjord `length` is 0.1
  to 20 times the big layer's `maxDistance`, `mouthWidth` 0.5 to 500.
- Unknown fields inside a style are NOT kept (a 1.6 app drops them).

### 2.12 Look of names and borders (since 1.10)
```json
"look": { "showNames": true, "font": "Georgia", "bold": true, "italic": false,
          "capitals": true, "letterSpacing": 0.15, "shape": "curved",
          "sizeFactor": 0.9, "smallestPixels": 9, "textColour": "#2b2622",
          "textOpacity": 0.85, "outlineColour": "#f4f0e6", "outlineWidth": 0.06,
          "hiddenModes": ["provinces"], "borders": "valuesOnly",
          "valueBorderColour": "#3c3c44", "valueBorderPixels": 1.6,
          "largerGroupBorders": true,
          "modeOrder": ["at-religion", "provinces", "at-states/rulers"],
          "statePanel": false, "statePanelAttributes": ["at-system", "at-faith"],
          "substates": true, "substateDepth": "lowest", "substateAttributes": ["at-system"],
          "stateNames": "long", "overlordNames": "short" }
```
How the map is shown (0.19.0; saved in the file by the project owner's
choice, so friends and exported pictures see the same look). Every field is
optional; a missing one takes the value shown above, except `showNames`
(default `false`), `largerGroupBorders` (default `false`), `borders` (default `allProvinces`) and `hiddenModes`
(default empty).
- `showNames`: write each region's name on the map (a region = touching
  provinces with the same value in the shown map mode).
- `font`: a font name; a computer without it uses its usual font.
- `letterSpacing` 0 to 1 and `outlineWidth` 0 to 0.3: shares of the font
  size. `sizeFactor` 0.3 to 2: size compared with the largest that fits.
  `smallestPixels` 4 to 40: smaller names are hidden. `textOpacity` 0.1 to 1.
  `valueBorderPixels` 0.5 to 8. Numbers out of range are brought within it.
- `shape`: `curved`, `straight` or `level`.
- `hiddenModes`: map modes without names: `provinces`, an attribute ID, or
  `attributeID/levelID` for a level of a group family.
- `borders`: `allProvinces`, `faintProvinces` (faint province borders,
  strong borders between different values) or `valuesOnly` (only borders
  between different values, and coasts).
- `modeOrder` (since 1.21): the user's own order of the map modes, by the
  same keys as `hiddenModes` (for any mode with a level key, such as a
  States level or "rulers", `attributeID/key`). Listed modes come first,
  in this order; the others follow in the usual order. A key of a mode
  that no longer exists is kept and skipped. Missing or empty: the usual order.
- `largerGroupBorders`: in a group level's map mode, borders between
  groups that differ N levels up are drawn again (1 + N) times as wide
  as `valueBorderPixels`.
- `statePanel` (since 1.22, default `true`): show the state panel, the
  card about the selected province's state in the map's top-right corner.
- `statePanelAttributes` (since 1.22, default empty): the IDs of the state
  attributes and character attributes (2.16, 2.17) the state panel lists,
  for the state and for its rulers. An ID no attribute has is kept and
  ignored.
- `substates` (since 1.28, default `false`): on the map modes of a States
  attribute, write the names of the lower states over the provinces, which
  keep the colour of the state shown. `substateDepth` (default `next`):
  `next` for the states directly under the state shown, `lowest` for each
  province's own state. `substateAttributes` (default empty): the IDs of
  the state attributes (2.17) written under each name; an ID no attribute
  has is kept and ignored.
- `stateNames` and `overlordNames` (since 1.34, `short` or `long`, default
  `short`): which name of a state the map writes, for the state itself and
  for its overlord in brackets (`namedWithUpper`).
- Unknown fields inside `look` are kept, and so is an unknown word in
  `shape`, `borders`, `substateDepth`, `stateNames` or `overlordNames` (the app uses the default meanwhile).

### 2.13 Characters and marriages (since 1.13)
```json
"characters": [
  { "id": "ch-1", "name": "Robert", "sex": "male", "born": 1032, "bornText": "c. 1032", "died": 1080 },
  { "id": "ch-2", "name": "Adela", "sex": "female" },
  { "id": "ch-3", "name": "Hugh", "father": "ch-1", "mother": "ch-2", "born": 1058,
    "adoptiveParents": ["ch-4"], "outOfWedlock": true, "notes": "Second son" },
  { "id": "ch-4", "name": "Anna" } ],
"marriages": [
  { "id": "mg-1", "spouses": ["ch-1", "ch-2"], "married": 1055, "divorced": 1070, "divorcedText": "around 1070" } ]
```
The people of the world (0.22.0, the project owner's characters-and-states
spec). Only `id` is required in a character; every other field is written
only when set.
- `id`: `"ch-..."`, unique among characters. `name`: free text.
- `sex`: `male` or `female`; left out when unknown. A word this app does not
  know (from a newer app) is kept unchanged; the app shows "unknown".
- `born`, `died`: numbers on the same scale as the dates' `order` (2.9), so
  the app knows who is alive and how old at a date; they are NOT dates of
  the `dates` list. `bornText`, `diedText`: text shown instead of the
  number ("c. 1032"); either may be given without the other.
- `father`, `mother`: a character's `id`. `adoptiveParents`: a list of IDs,
  none of them the `father` or `mother`, none twice.
- `nickname` (since 1.35, 0.83.0): a nickname such as `The Bold`, without
  quotation marks (the app adds them: `Charles “The Bold” Karling`); left out
  for none.
- `outOfWedlock`: `true` when born out of wedlock (left out otherwise).
- `notes`: free text.
- A marriage: `id` (`"mg-..."`), `spouses` (exactly two different
  character IDs), and the optional `married`, `marriedText`, `divorced`,
  `divorcedText` (as for births and deaths).
- Rules checked on opening: every ID named exists; nobody is their own
  parent or ancestor (no circle of parents, adoption included); a death
  is not before the birth, nor a divorce before the marriage, when both
  numbers are given.
- Unknown fields inside a character or a marriage are kept.
- `lineage` (since 1.14): the `id` of the lineage the character belongs to
  (2.14); left out for none.
- `portrait` (since 1.29, 0.57.0, the project owner's request): the file name
  of a picture of the person, in the same folder as the map file; left out for
  none. Only a plain name ending in `.png`, `.jpg` or `.jpeg` is accepted
  (as for flags, 2.19); any other name refuses the file. The app names each
  picture after its content: `portrait-`, 12 letters of the SHA-256
  fingerprint of the file's bytes, and its ending. **To share a map with its
  portraits, send the `portrait-...` files with it.** A missing picture does
  not stop the map from opening (the name is kept, without a picture). A
  picture edited outside the app stays as edited: a save does not replace it.
- `tags` (since 1.30): a list of short texts, as for attributes and groups
  (2.5), to find, filter and group people in the lists; left out for none.

### 2.14 Lineages: dynasties and houses (since 1.14)
```json
"lineages": [
  { "id": "ln-1", "name": "Capet", "label": "Dynasty", "colour": "#1565c0", "founded": 987, "foundedText": "c. 987" },
  { "id": "ln-2", "name": "Iso", "label": "Clan", "colour": "#2e7d32", "rule": "mother" },
  { "id": "ln-3", "name": "Capet-Iso", "label": "House", "colour": "#6a1b9a",
    "parents": ["ln-1", "ln-2"], "rule": "higherRanked", "notes": "A house of two lineages" } ]
```
Dynasties and houses (0.23.0, the project owner's characters-and-states
spec, part 1.4). One kind of object; `label` is the word the user calls
it by. `id` and `colour` are required; every other field is written only
when set.
- `id`: `"ln-..."`, unique among lineages. `name`, `label`: free text.
- `colour`: `"#rrggbb"`, shown in the house view and the family tree.
- `parents`: none (a founding lineage), one (a branch) or two (a house
  born of two lineages) older lineages' IDs, all different.
- `rule`: which parent's lineage a newborn joins: `mother` or
  `higherRanked`; left out for the father's. A word this app does not know
  (from a newer app) is kept unchanged; the father's rule is used meanwhile.
- `founded`, `foundedText`: as `born` and `bornText` of a character.
- `notes`: free text.
- `nameList` (optional, since 1.17): the name of a list of names in the
  app's settings, used by Generate for the lineage's name and for members
  whose values name no list (as a choice's `nameList`, 2.5).
- Rules checked on opening: every older lineage named exists; no lineage
  comes from itself, even through others (no circle); every character's
  `lineage` exists.
- `tags` (since 1.30): as for characters.
- Unknown fields inside a lineage are kept.

### 2.15 Functions of states and their holders (since 1.15)

```json
"functions": [
  { "id": "fn-1", "state": "st-runios", "name": "King of Runios", "head": true },
  { "id": "fn-2", "state": "st-runios", "name": "Council", "seats": 12 } ],
"holdings": [
  { "id": "hd-1", "character": "ch-robert", "function": "fn-1", "start": 1000, "end": 1050 },
  { "id": "hd-2", "character": "ch-hugh", "function": "fn-1", "start": 1050 } ]
```

Functions (0.25.0, the project owner's characters-and-states spec,
section 3) belong to one state each; a character holds a function between
two numbers. `id`, `state`, `character` and `function` are required; every
other field is written only when it differs from the usual value.
- Function: `id` `"fn-..."`, unique; `state`: a state's `id` (2.10);
  `name`: free text; `seats`: how many may hold it at the same time, 1 or
  more (left out for 1); `head`: `true` for the state's head of state (at
  most one per state).
- Holding: `id` `"hd-..."`, unique; `character`, `function`: IDs;
  `start` (included) and `end` (excluded): numbers on the history dates'
  scale, each left out when not known. A holder holds nothing while dead
  or not yet born.
- Rules checked on opening: two heads of the same state, a holding that
  ends before it starts, seats below 1. The seats are NOT checked on
  opening (a death typed later may overfill a function; the app warns).
- A holding naming a character or a function that does not exist, and a
  function naming a state that does not exist, are kept and ignored (an
  older app may have removed the person or the state).
- Unknown fields inside a function or a holding are kept.
- `numbersNames` (since 1.38, optional, in a function): `true` when holders of
  the same name are numbered (Harold I, Harold II), `false` when not. Left out
  while the user has not chosen: they are for a head of state of one or two
  seats. The numbers themselves are never saved: the app counts them.
- `regnalNumber` (since 1.38, optional, in a holding): the number set by hand
  for this holder's name, from 1 to 3999, or 0 for none (not counted at
  all). For someone with several holdings of one function, the first one that
  has the field decides.
- `parliament` (since 1.24, optional object): how the function's
  PARLIAMENT VIEW looks (0.43.0), for example
  `"parliament": { "layout": "rows", "rows": 3, "seatShape": "square", "colourBy": "value:at-faith" }`.
  `layout`: `"hemicycle"` (default, a half circle), `"horseshoe"`,
  `"circle"` or `"rows"`; `rows`: 0 (default, chosen by the app) to 50;
  `seatShape`: `"round"` (default) or `"square"`; `colourBy`: what colours
  the seats, `"person"`, `"lineage"` or `"value:"` followed by a character
  attribute's `id` (default empty: the app's choice). Each field is left
  out when it has its default, and the whole object when all do. A layout,
  shape or colouring this app does not know is kept as it is (drawn as a
  half circle with round seats); unknown fields inside it are kept. Rows
  outside 0 to 50 and empty texts are refused.
- `succession` (since 1.36, optional object): the office's LAW OF
  SUCCESSION, the same for all of history (0.87.0), for example
  `"succession": { "rule": "eldestChild", "sexes": "menOnly", "youngestAge": 14 }`.
  `rule` (required): `"eldestChild"`, `"youngestChild"`, `"closestRelative"`,
  `"brothersFirst"`, `"eldestOfDynasty"`, `"electedFromDynasty"`,
  `"electedFromEveryone"` or `"stranger"`; `sexes` (required): `"alike"`,
  `"menFirst"`, `"menOnly"`, `"womenFirst"` or `"womenOnly"`; `outOfWedlock`
  (default `false`), `adopted` (default `true`) and `youngestAge` (default 0,
  never below) are left out when they have their default. An office whose law
  nobody chose has no `succession`. An object with a rule or a choice of
  sexes that this app does not know is kept whole, and the office counts as one
  without a law; other unknown fields inside it are kept.

CLAIMS (since 1.39, 0.92.0): who says an office is theirs without holding it,
for example the heirs of a king who was overthrown.

```json
"claims": [
  { "id": "cl-1", "character": "ch-hugh", "function": "fn-1", "start": 1100, "end": 1130, "lawful": true } ]
```

- `id` `"cl-..."`, unique; `character`, `function`: IDs; `start` (included)
  and `end` (excluded): numbers, each left out when not known. A claim also
  ends with the death of the claimant.
- `lawful`: `true` when the law of succession is on their side (left out for
  `false`).
- The same rules as for holdings: a claim that ends before it starts is
  refused; one naming a character or a function that does not exist is kept and
  ignored; unknown fields inside a claim are kept.

### 2.16 Character attributes and their dated values (since 1.16)

```json
"characterAttributes": [
  { "id": "at-9", "name": "Religion", "kind": "category", "tags": ["religion"],
    "choices": [ { "id": "cc-1", "name": "Pagan", "colour": "#8d6e63" },
                 { "id": "cc-2", "name": "Catholic", "colour": "#fbc02d" } ] } ],
"characters": [
  { "id": "ch-1", "name": "Robert",
    "values": [ { "attribute": "at-9", "value": "cc-1" },
                { "attribute": "at-9", "from": 1080, "value": "cc-2" } ] } ]
```

Character attributes (0.26.0, the project owner's characters-and-states
spec, part 1.1: "a ruler can convert in 1080"):
- `characterAttributes` has exactly the layout of `attributes` (2.5),
  with the kinds `category`, `number`, `text` and `yesNo` only (`groups`
  and `states` gather provinces, not people: refused). Tags and `hidden`
  work as for province attributes.
- A character's `values` lists dated values: `attribute` (required),
  `from` (a number on the history dates' scale; left out for "from the
  start") and `value` (written as a province's value, 2.6). A value holds
  until the next value of the same attribute takes over.
- Rules checked on opening: a value naming no character attribute, a
  value that does not fit (an unknown choice, a text for a number), two
  values of one attribute with the same `from`.
- An attribute of a kind this app does not know is kept whole, with its
  values. Unknown fields inside an attribute, a choice or a value are kept.

### 2.17 State attributes and their dated values (since 1.18)

```json
"stateAttributes": [
  { "id": "at-12", "name": "Political system", "kind": "category", "tags": ["laws"],
    "choices": [ { "id": "cc-5", "name": "Monarchy", "colour": "#8e24aa" },
                 { "id": "cc-6", "name": "Republic", "colour": "#43a047" } ] } ],
"stateValues": [
  { "state": "st-1", "attribute": "at-12", "value": "cc-5" },
  { "state": "st-1", "attribute": "at-12", "from": 1300, "value": "cc-6" } ]
```

State attributes (0.29.0, the project owner's characters-and-states
spec, part 2.4: laws, political system and everything else about a state):
- `stateAttributes` has exactly the layout of `attributes` (2.5), with
  the kinds `category`, `number`, `text` and `yesNo` only (`groups` and
  `states` gather provinces: refused). Tags and `hidden` work as for
  province attributes.
- `stateValues` lists dated values: `state` (required, a state's ID, 2.5.2),
  `attribute` (required), `from` (a number on the history dates' scale;
  left out for "from the start") and `value` (written as a province's
  value, 2.6). A value holds until the next value of the same state and
  attribute takes over. A state's value is NOT given to its provinces.
- Rules checked on opening: a value naming no state attribute, a value
  that does not fit, two values of one state and attribute with the same
  `from`. A value naming a state that does not exist is kept and ignored
  (an older app may have removed the state).
- An attribute of a kind this app does not know is kept whole, with its
  values. Unknown fields inside an attribute, a choice or a value are kept.

### 2.18 Relations between states and leagues (since 1.19)

```json
"relationKinds": [
  { "id": "rk-1", "name": "Alliance", "colour": "#1e88e5" },
  { "id": "rk-2", "name": "War", "colour": "#e53935" } ],
"relations": [
  { "id": "rl-1", "kind": "rk-1", "first": "st-runios", "second": "st-westmarch", "start": 1200, "end": 1250 } ],
"leagues": [
  { "id": "lg-1", "name": "Northern League", "kind": "rk-1",
    "members": [ { "state": "st-runios", "joined": 1210 },
                 { "state": "st-estval", "joined": 1215, "left": 1230 } ] } ]
```

Relations between states (0.31.0, the project owner's characters-and-states
spec, part 2.5):
- `relationKinds`: the kinds the user creates (alliance, war, personal
  union...): `id` (required), `name`, `colour` (required, `#rrggbb`, the
  colour of partners on the relations map mode).
- `relations`: a relation between two states, both ways: `id`, `kind`,
  `first` and `second` (states' IDs, 2.5.2; all four required), `start`
  and `end` (numbers on the history dates' scale; each left out when not
  known). The start is included, the end excluded: a relation from 1200
  to 1250 holds in 1249, not in 1250.
- `leagues`: a named relation joining many states: `id` and `kind`
  (required), `name`, and `members`, one object per stay: `state`
  (required), `joined` and `left` (included and excluded, like `start`
  and `end`). A state that leaves and joins again has two stays.
- Rules checked on opening: unique IDs in each list; a relation or league
  of a kind not in `relationKinds`; a relation joining a state to itself;
  numbers that end before or when they start (such a span covers nothing); two stays of one state in one
  league at the same time. A relation or stay naming a state that does
  not exist is kept and ignored (an older app may have removed the state).
- Unknown fields inside a kind, a relation, a league or a member are kept.

### 2.19 Flags of states (since 1.20)

```json
"flags": [
  { "state": "st-runios", "file": "flag-3f9a0c1d2e4b.svg" },
  { "state": "st-runios", "from": 1205, "file": "flag-0b1c2d3e4f5a.png" } ]
```

Flags of states (0.32.0, the project owner's characters-and-states spec,
part 2.6): a state can have a new flag from a number on.
- `state` (required): the state's ID (2.5.2).
- `from`: the number from which the flag is used, on the history dates'
  scale; left out for "from the start". A flag holds until the next flag
  of the same state takes over.
- `file` (required): the picture's file name, in the same folder as the
  map file. Only a plain name (no folder, not a Windows device name such
  as `CON`) ending in `.svg`, `.png`, `.jpg` or `.jpeg` is accepted, so a
  map can never make the app read a file elsewhere.
- The pictures themselves are files BESIDE the map file, like background
  images. The app names each one after its content: `flag-`, 12 letters of
  the SHA-256 fingerprint of the file's bytes, and its ending. The same
  picture therefore always has the same name, in any map and any folder,
  and a save never writes one picture over another. **To share a map with
  its flags, send the `flag-...` files with it.** A missing picture does
  not stop the map from opening (the flag is kept, without a picture).
- Rules checked on opening: a plain file name with one of the four
  endings; at most one flag per state and start. A flag naming a state
  that does not exist is kept and ignored (an older app may have removed
  the state). Unknown fields inside a flag are kept.

### 2.20 History texts (since 1.25)

The texts written in the history panel under the map: one per date, plus
one for the time before the first date. An object whose field names are
date IDs, or `start` for the text before the first date:

```json
"historyNotes": {
  "dt-1066": {
    "text": "The fleet crossed the strait.\n• Westhold burned",
    "styles": [ { "from": 4, "length": 5, "bold": true } ]
  },
  "start": { "text": "Before anything, the two kingdoms." }
}
```

- `text` (text): the plain text. `\n` ends a line (the app never writes
  `\r`). A bullet line is some spaces (four per level), `• ` (a bullet and
  a space), then the words: bullets are plain characters.
- `styles` (list, optional): the styled parts of the text, in order, not
  overlapping. `from` (whole number, from 0) is the first character and
  `length` (at least 1) how many; positions count C# characters (UTF-16
  code units: a letter outside the basic range, such as an emoji, counts
  two). `bold`, `italic`, `underline` (true, or left out for false). A
  part with no style is allowed and means nothing. Left out when the
  text has no style.
- Entries are written sorted by field name. A text with no letters is not
  written, unless it holds fields of a newer app (those are kept).
- `start` is never a date's ID (the app makes date IDs starting with
  `dt-`); in a file edited by hand, a date with the ID `start` would share
  its text with the time before the first date.
- Rules checked on opening: a part must fit inside its text. A text whose
  date does not exist is kept (an older app may have deleted the date; the
  app lists such texts under "Texts of deleted dates" in the panel's "All
  dates" view, where they can be removed by hand). Unknown fields inside
  an entry are kept; unknown fields inside a styled part are ignored and
  NOT kept (a part is cut and joined when the text is edited), so a new
  kind of style must be a field of the entry.

### 2.21 Timeline (since 1.26)

The timeline panel under the map (like a school history frieze): periods
drawn as coloured bands, events at a date or over a span, and an optional
row of a state's rulers.

```json
"timeline": {
  "rulersOf": "st-high-kingdom",
  "periods": [
    { "id": "tp-1a2b3c", "name": "The old kingdoms", "from": { "year": 1000 },
      "to": { "year": 1204 }, "colour": "#78c8e6", "row": 1, "text": "Two crowns." }
  ],
  "events": [
    { "id": "te-4d5e6f", "title": "The crossing", "at": { "year": 1066, "month": 10, "day": 14 },
      "colour": "#e65a3c" },
    { "id": "te-7a8b9c", "title": "Siege", "at": { "year": 1101 }, "until": { "year": 1103, "month": 6 },
      "colour": "#e65a3c", "text": "Two long winters." }
  ]
}
```

- A date is an object: `year` (whole number, may be negative), `month`
  (1 to 12, optional) and `day` (1 to 31, optional, only with a month). A
  date without a month means the whole year. On the axis a month is 1/12
  of a year and a day 1/372 (every month counts 31 days: the app knows no
  calendar, since a fantasy world has its own).
- `rulersOf` (state ID, optional): the state whose rulers (holders of its
  head-of-state function, 2.15) are drawn as a row under the periods. A
  state that does not exist is kept; the row is then empty.
- A period: `id` (`tp-...`), `name` (not empty), `from` and `to` (dates,
  `to` not before `from`), `colour` (`#rrggbb`), `row` (0 to 4, left out
  when 0: row 0 is the main band, rows 1 to 4 the sub-periods under it),
  `text` (optional, written inside the band).
- An event: `id` (`te-...`), `title` (not empty), `at` (date), `until`
  (date, only for an event over a span, not before `at`), `colour`,
  `text` (optional).
- Two entries with the same ID refuse the file. Unknown fields of the
  `timeline` object, of a period and of an event are kept; unknown fields
  inside a date are ignored and NOT kept.

### 2.22 Folders of the lists of objects (since 1.30)
```json
"listFolders": [
  { "id": "fd-1", "list": "characters", "name": "France", "objects": ["ch-4"] },
  { "id": "fd-2", "list": "characters", "name": "Exiled nobles", "parent": "fd-1", "hidden": true, "objects": ["ch-1", "ch-2"] } ]
```
The folders the user made in the lists of the app (0.58.0, the project
owner's request). They only arrange the lists: the map does not change.
- `id`: `"fd-..."`, unique among folders. `name`: free text. Both `id` and
  `list` are required.
- `list`: which list it belongs to: `characters`, `lineages`,
  `attributes`, `states/<attribute id>`,
  `groups/<attribute id>/<level id>` or, since 0.59.0 (the format did not
  change), `functions/<state id>`, `leagues` or `dates`. A folder of a list this app does not
  know is kept, and not shown.
- `parent`: the folder it lies in, of the same list; left out for none. No
  folder lies in itself, even through others (this refuses the file).
- `hidden`: `true` when the folder and what is in it are left out of the
  list; left out otherwise.
- `objects`: the IDs of the objects in it, sorted. An object lies in one
  folder at most (the first one written counts). An ID that names nothing
  is kept and not used.
- Unknown fields inside a folder are kept.

### 2.23 Countries of the election simulator (since 1.37)

```json
"societies": [ {
  "id": "sy-1", "name": "Freeland", "state": "st-3", "start": 1900, "end": 2000, "cycleYears": 1,
  "people": 20000000, "groupSize": 10000, "growth": 0.4,
  "traits": [ { "id": "tr-1", "name": "Work", "change": "byChance",
      "values": [ { "id": "tv-1", "name": "Workers", "colour": "#3a7bd5" }, { "id": "tv-2", "name": "Owners", "colour": "#d5533a" } ],
      "starts": { "|tv-1": 80, "|tv-2": 20 }, "moves": { "|tv-1|tv-2": 0.5 }, "pull": 30 } ],
  "parties": [ { "id": "pa-1", "name": "Green Party", "shortName": "GP", "colour": "#2e7d32", "from": 1970 } ],
  "leanings": { "pa-1|": -0.5, "pa-1|tv-1": 1, "turnout|tv-2": 0.5 },
  "turnout": 70, "swings": 3, "surprises": 3, "wearOfPower": 3, "localDifferences": 4,
  "events": [ { "id": "ev-1", "year": 1986, "name": "Oil spill", "party": "pa-1", "strength": 2, "onlyTrait": "tr-1", "onlyValue": "tv-1" } ],
  "institutes": 3, "pollSample": 1000, "pollSlant": 1.5,
  "elections": [ { "id": "el-1", "name": "Parliament", "office": "fn-2", "governs": true,
      "laws": [ { "termYears": 4, "system": "proportional", "seats": 300, "threshold": 5, "bonus": 25, "sharing": "byPeople",
          "compulsory": false, "whoVotes": { "all": [ { "trait": "tr-1", "is": ["tv-1", "tv-2"] } ] } } ] } ],
  "seed": 1, "rules": 1 } ]
```
What the election simulator needs (0.90.0). Its histories are NOT in the
file: the same settings always give the same history. Only `id` and `name`
are required (and `year` and `party` of an event); anything else missing
takes the usual value, shown above for the plain numbers of a country.
- `state` and `office` (optional): the state and the office (2.15) it is
  about. IDs that name nothing are kept.
- `people` are counted in groups of `groupSize`; `growth` is in percent a
  year; one cycle lasts `cycleYears`.
- A trait's `change`: `never`, `byChance` or `ages` (each value then lasts
  `years`). `starts`: percent of the people, under `"given|value"`; `moves`:
  percent moving in one cycle, under `"given|from|to"`. `given` is empty, or
  a value of the trait named by `startsVaryWith` or `movesVaryWith`. `pull`
  (0 to 100): how much people follow the crowd when they move. `attribute`
  (optional): the attribute of the provinces the trait was taken from; its
  values then have the IDs of that attribute's choices, groups or states.
- `shortName` (since 1.40, optional, in a party): its abbreviation, shown where
  there is little room; `name` is the long name. Also optional in a party since
  1.40: `replaces` (the IDs of the parties it comes from; they may be gone),
  `tags`, `notes`, and `luckOf` (the party of another country whose luck it has:
  the parties of a copied country live the same history). The parties can have
  folders: the list `parties` of `listFolders`.
- `leanings`, from -3 to 3, under `"party|value"`; an empty value is
  everybody, and `turnout` in the place of the party is the wish to vote.
- A law without `from` holds from the start. `system`: `proportional`,
  `proportionalWithBonus`, `districtsOneRound`, `districtsTwoRounds`,
  `oneWinnerOneRound`, `oneWinnerTwoRounds`, and since 1.41 `regionsFirst`
  (several seats, all those of a region for its first party), `electors` (one
  seat, for whoever has the most electors) and `byLot`. `seatsByTrait`: the trait
  whose values are the regions sharing the seats, `sharing`: `byPeople`,
  `byVoters`, `same`, or since 1.41 `chosen`. Also optional since 1.41:
  `seatsForEach` (0; what each region gets before the rest is shared), `seatsOf`
  (for `chosen`: the seats under the ID of each value), `electors` (100; how many
  there are, for that system) and `parts` (1; 3 means that a third of the seats is
  renewed at each election, so that a seat lasts three terms).
- `whoVotes`: a group, `{ "all": [...] }`, `{ "any": [...] }` or
  `{ "none": [...] }`, of blocks: other groups, or
  `{ "trait": ..., "is": [values] }` and `{ "trait": ..., "isNot": [values] }`.
- `whoCanBeElected` (optional, since 1.42): a group of the same kind; without it,
  whoever can vote can be elected. `likeThemselves` (optional, 0 to 100, since 1.42):
  how much voters prefer the parties whose candidates are like them.
- `dated` (optional, since 1.43): settings for later years,
  `[ { "year": 1980, "numbers": { "wearOfPower": 6, "leaning|pa-1|tv-2": 0 } } ]`.
  A setting moves in a straight line from its number at the start to that of the
  next year where it is written, then stays. The keys: `swings`, `surprises`,
  `wearOfPower`, `localDifferences`, `turnout`, `institutes`, `pollSlant`,
  `pollSample`, `growth`, `leaning|party|value`, `move|trait|given|from|to` and
  `pull|trait`. 0 is a number like another there; a key that is not known is kept
  and not used. A year is there only once.
- `rules`: which rules of simulation the history follows: 1, or 2 for the
  countries made since 0.99.0. A
  later app that simulates differently will write another number, so that an
  old history never changes silently.
- Unknown fields are kept everywhere except inside the blocks of `whoVotes`
  and `whoCanBeElected`.
  A country with an unknown word, an unknown kind of block or a higher
  `rules` is kept whole and unchanged, and not shown.

### `cartography` (optional, format 1.31)

The Cartography layer: drawings in old-map style laid over the map. They
belong to no province and have no values. The field is left out while the
layer was never used.

```json
"cartography": {
  "shown": true, "paper": "parchment", "ink": "brown", "coloured": true,
  "coast": "levelLines", "sea": "plain", "mapStrength": 40, "frame": "degrees",
  "windLines": false, "inkFeatures": true, "unitSize": 25,
  "drawings": [
    { "id": "dw-1", "type": "symbol", "kind": "mountain", "x": 100, "y": 80, "size": 25, "variant": 3 },
    { "id": "dw-2", "type": "line", "kind": "road", "size": 25, "points": [0, 0, 60, 40] },
    { "id": "dw-3", "type": "text", "text": "The Sunken Sea", "style": "italic", "x": 300, "y": 90, "size": 18 }
  ]
}
```

- The look: every field may be left out, which means the value shown above
  (`shown`: false). `paper`: `parchment` or `white`. `ink`: `brown` or
  `black`. `coast`: `plain`, `levelLines`, `strokes` or `ripples`. `sea`:
  `plain`, `waves` or `dots`. `frame`: `none`, `plain`, `degrees` or `ornate`.
  `mapStrength`: 0 (the map mode's colours are
  not drawn) to 100. `inkFeatures`: the map's rivers and cities are drawn in
  ink. `unitSize`: the usual width of a mountain, in map units (0: not chosen yet).
- `waterAttribute` and `waterValue` (optional): the provinces with this value
  are sea or lakes. IDs that name nothing are kept and not used.
- `drawings`, each with an `id` (`"dw-..."`, unique among drawings), a `type`
  and a `size` greater than 0:
  - `symbol`: `kind` (`mountain`, `tree`, `castle`...: the list is
    `SymbolKind.cs` in subset 1.14), `x`, `y` (the middle of its foot; an
    ornament's centre), `size` (its width), `variant` (which of the drawings
    of its kind), `mirrored` (`true`, or left out). Since 1.32, the kind
    `picture` shows the user's own picture: `picture` is its file name
    (`symbol-` and 12 letters, `.png`, `.jpg` or `.jpeg`; kept like a
    portrait, 2.13), `height` its height compared with its width;
  - `line`: `kind` (`road`, `path`, `river`, `route`, `wall`, `cliff` and,
    since 1.32, `pen`: exactly what the hand drew, with the optional `colour`
    (`ink`, `red`, `green`, `blue`, `gold`, `brown`; an unknown one is drawn
    in ink) and `filled` (`true` for a closed, coloured shape)),
    `points` (x, y pairs, at least 2), `size` (the width of a mountain when it
    was drawn: its thickness follows);
  - `text`: `text`, `style` (`roman`, `italic` or `gothic`), `x`, `y` (its
    middle), `size` (the height of its letters), and, unless 0, `angle` (degrees,
    clockwise), `bend` (1: half a circle upwards, -1: downwards) and `spacing`
    (extra space between letters, compared with their height).
- A `kind` this app does not know is kept and not drawn. Unknown fields are
  kept, in the look and in each drawing.

## 3. Versions and compatibility

- **Minor** version (1.0 to 1.1): only adds optional fields. Older apps open
  the file and keep every field they do not know, unchanged, when saving.
- **Major** version (1.x to 2.0): old apps refuse the file with a message
  naming the version needed. Newer apps upgrade old files step by step
  (1 to 2, then 2 to 3...) with one small, tested migration per step.
- An app always saves in its own version (today `1.43`), even after opening
  a newer minor file; the newer fields are kept.
- History: 1.0 (step 1); 1.1 (step 6) adds the optional `background`. A 1.0
  app keeps `background` as an unknown field. 1.2 (step 7) adds the optional
  `attributes` and province `values`; a 1.0 or 1.1 app keeps them as
  unknown fields (a province it cuts in two gives no values to the new piece).
  1.3 (step 7 part B) adds the attribute kind `groups`; a 1.2 app keeps such
  an attribute and its values whole and unchanged, without showing them.
  1.4 (step 7b) adds the optional `rivers` and `cities`; a 1.3 app keeps
  them as unknown fields (it does not show them, and its pen has no magnet).
  1.5 (step 9) adds the optional `dates` and province `history`; a 1.4 app
  keeps them as unknown fields and shows only the starting values. A
  province that a 1.4 app cuts in two gives its history only to the piece
  that keeps its ID; the other piece has starting values at every date.
  1.6 (step 6c) adds the optional `borderStyles`; a 1.5 app keeps the list
  as an unknown field (it does not offer the styles). Recipes naming the
  new built-in styles (`smooth`, `rule`, `river` version 3,
  `noisy-fractured`, `smooth-fractured`, `fjords`) are kept by older apps;
  their lines are saved, so the map looks the same.
  1.7 (step 10c) adds the optional city `values` and `history` (2.8); a
  1.6 app keeps them as unknown fields (it neither shows nor changes them).
  1.8 (0.17.0) adds the optional `otherBackgrounds`; a 1.7 app keeps the
  list as an unknown field and shows only the `background` image. Known
  limit: "Save as" into another folder in a 1.7 app copies only the shown
  image, so the other images are missing there (the map still opens).
  1.9 (0.18.0) adds the optional group `favourite` and `lastUsed`; a 1.8
  app keeps them as unknown fields of the group (it shows no stars and does
  not count uses, so a group it uses keeps its old `lastUsed`).
  1.10 (0.19.0) adds the optional `look`; a 1.9 app keeps it as an unknown
  field (it shows no names and draws every province border).
  1.11 (0.20.0) adds the optional choice `favourite`, attribute and group
  `tags` and `hidden`, family `overlapping`, and group `otherParents` and
  `parentChanges`; a 1.10 app keeps them as unknown fields. It shows each
  group only in its `parent` (no stripes) and ignores dated moves, so at
  every date it shows the groups in their first larger group.
  1.12 (0.21.0) adds the attribute kind `states`; a 1.11 app keeps such an
  attribute and its values whole and unchanged, without showing them.
  1.13 (0.22.0) adds the optional `characters` and `marriages`; a 1.12 app
  keeps both lists as unknown fields, unchanged.
  1.14 (0.23.0) adds the optional `lineages` and character `lineage`; a
  1.13 app keeps both as unknown fields, unchanged (it shows no lineages;
  a character it removes keeps no trace in the lineages, which is fine).
  1.15 (0.25.0) adds the optional `functions` and `holdings`; a 1.14 app
  keeps both lists as unknown fields, unchanged. A character or state it
  removes leaves holdings or functions naming it; newer apps keep and
  ignore them.
  1.16 (0.26.0) adds the optional `characterAttributes` and character
  `values`; a 1.15 app keeps both as unknown fields, unchanged (a
  character it removes takes its values along, which is fine).
  1.17 (0.27.0) adds the optional choice and lineage `nameList`; a 1.16
  app keeps both as unknown fields of the choice or lineage, unchanged
  (it has no Generate buttons).
  1.18 (0.29.0) adds the optional `stateAttributes` and `stateValues`; a
  1.17 app keeps both lists as unknown fields, unchanged. A state it
  removes leaves values naming it; newer apps keep and ignore them.
  1.19 (0.31.0) adds the optional `relationKinds`, `relations` and
  `leagues`; a 1.18 app keeps the three lists as unknown fields,
  unchanged. A state it removes leaves relations and stays naming it;
  newer apps keep and ignore them.
  1.20 (0.32.0) adds the optional `flags`; a 1.19 app keeps the list as an
  unknown field, unchanged. Known limit: "Save as" into another folder in
  a 1.19 app does not copy the flag pictures, so they are missing there
  (the map still opens, without flags).
  1.21 (0.38.0) adds the optional `modeOrder` inside `look`; a 1.20 app
  keeps it as an unknown field of the look, unchanged, and shows the map
  modes in the usual order.
  1.22 (0.39.0) adds the optional `look` fields `statePanel` and
  `statePanelAttributes`; a 1.21 app keeps both as unknown fields of the
  look, unchanged (it has no state panel).
  1.23 (0.43.0) adds the optional `backgroundAngles`; a 1.22 app keeps it
  as an unknown field, unchanged, and shows the background images unturned.
  1.24 (0.44.0) adds the optional function `parliament`; a 1.23 app keeps
  it as an unknown field of the function, unchanged (it has no
  parliament view).
  1.25 (0.46.0) adds the optional `historyNotes`; a 1.24 app keeps it as
  an unknown field, unchanged (it has no history panel).
  1.26 (0.47.0) adds the optional `timeline`; a 1.25 app keeps it as an
  unknown field, unchanged (it has no timeline panel).
  1.27 (0.48.0) adds the optional `viewMode`; a 1.26 app keeps it as an
  unknown field, unchanged, but opens the map ready to change (it has no
  view mode). Saved again there, the map still opens in view mode in a
  newer app.
  1.28 (0.50.0) adds the optional `look` fields `substates`,
  `substateDepth` and `substateAttributes`; a 1.27 app keeps them as
  unknown fields of the look, unchanged (it writes no substate names).
  1.29 (0.57.0) adds the optional character `portrait`; a 1.28 app keeps it
  as an unknown field of the character, unchanged. Known limit: "Save as"
  into another folder in a 1.28 app does not copy the portraits, so they are
  missing there (the map still opens, without them).
  1.30 (0.58.0) adds the optional `listFolders` and the `tags` of characters
  and lineages; a 1.29 app keeps them as unknown fields, unchanged.
  1.31 (0.64.0) adds the optional `cartography`; a 1.30 app keeps it as an
  unknown field, unchanged, and shows the map without its drawings.
  1.32 (0.67.0) adds the optional `picture` and `height` of symbols, `colour`
  and `filled` of lines, and new kinds; a 1.31 app keeps them unchanged and
  does not draw them. Known limit: "Save as" of a text map into another
  folder in a 1.31 app does not copy the pictures (a `.worldmap` keeps them).
  1.33 (0.78.0) adds the optional `lowerColour` and `namedWithUpper` of kinds
  of link; a 1.32 app keeps them as unknown fields, unchanged, and shows
  such a state in its own colour, with its plain name.
  1.34 (0.79.0) adds the optional `title` and `longName` of states, and
  `stateNames` and `overlordNames` of `look`; a 1.33 app keeps them as
  unknown fields, unchanged, and shows the short names everywhere.
  1.35 (0.83.0) adds the optional character `nickname`; a 1.34 app keeps it
  as an unknown field, unchanged, and shows the name alone.
  1.36 (0.87.0) adds the optional function `succession` (its law of
  succession); a 1.35 app keeps it as an unknown field, unchanged.
  1.37 (0.90.0) adds the optional top-level `societies` (the election
  simulator); a 1.36 app keeps them as an unknown field, unchanged.
  1.38 (0.91.0) adds the optional function `numbersNames` and the optional
  holding `regnalNumber` (Harold I, Harold II); a 1.37 app keeps them as unknown
  fields, unchanged, and shows no numbers.
  1.39 (0.92.0) adds the optional list `claims`; an older app keeps it as an
  unknown field, unchanged, and shows no claimants.
  1.40 (0.99.0) adds the optional `shortName`, `replaces`, `tags`, `notes` and
  `luckOf` of a party of `societies`; an older app keeps them as unknown fields,
  unchanged, and shows the long name. It also brings `rules` 2 for new countries
  (each party has its own luck): an older app keeps such a country whole and
  unchanged, but does not show it. Countries with `rules` 1 keep them, and their
  history.
  1.41 (0.100.0) adds to the laws of `societies` the systems `regionsFirst`,
  `electors` and `byLot`, the sharing `chosen`, and the optional `seatsForEach`,
  `seatsOf`, `electors` and `parts`. A 1.40 app keeps a country with one of these
  words whole and unchanged, but does not show it.
  1.42 (0.101.0) adds to the laws of `societies` the optional `whoCanBeElected` and
  `likeThemselves`. A 1.41 app keeps both as unknown fields; anybody can then be
  elected, and the votes of a country with `likeThemselves` are not the same there.
  1.43 (0.103.0) adds to `societies` the optional `dated`. A 1.42 app keeps it as an
  unknown field and uses the settings of the start for the whole history, so the
  history of such a country is not the same there.

**Old files always open (the project owner's rule, step 12).** Every file
made by an older app version must open in every newer one. One stored file
per format version (`tests/Storage.Tests/TestFiles/old-versions/`, 1.0 to
1.43) is opened by the tests on every change (`OldFileTests.cs`). When a
feature is removed or changed, the project owner chooses each time:
- CONVERT its old data to the new feature: a migration (code in
  `src/2-Storage/2.3-OldFileUpgrades/`, the only place for code that exists
  just to open old files). A migration always comes with a new major
  version, so older apps then refuse the new files;
- or KEEP the old data in the file unchanged while the app ignores it (not
  drawn, not used): the field is no longer read or checked, so it is kept
  as an unknown field. Not possible inside ring steps, number lists,
  `background` or `borderStyles` entries, the styled parts of history texts, or the blocks of `whoVotes` and `whoCanBeElected`, where unknown fields are refused
  or dropped (see below), without a major version.

Opening a file made by a NEWER app is not promised: a newer major version
is refused; a newer minor version still opens, keeping what it does not
understand.

**Rules for future versions.** New fields may be added to the top of the file,
to points, borders, recipes and provinces. They may NOT be added inside ring
steps (`{"border", "reversed"}`) or inside number lists: those are refused
by version 1.0 apps, so such a change needs a major version. The same holds
inside `background` (refused by 1.1 apps), and a new `type` of drawing or a
new word of the look of `cartography` (refused by 1.31 apps; a new `kind` is
fine). New fields MAY be added to
attributes and choices (kept by 1.2 apps), to levels and groups (kept by
1.3 apps), to rivers and cities (kept by 1.4 apps), to dates (kept by 1.5
apps) and to history changes (kept by 1.5 apps), and new
attribute kinds may be added (kept whole by 1.2 apps), but not inside
`values` entries of the kinds above.
Inside `borderStyles` entries (and their `big`, `small`, `twist`,
`fjords` objects) NOTHING may be added, and no new `shape` word, without a
major version: a 1.6 app does not keep unknown fields there and refuses
unknown shapes, because a style whose meaning changed silently would break
the rule that a style version never changes. A new kind of style should
instead go in a new top-level list.

## 4. What the app checks when opening a file

Problems are listed with their place, such as `points[1].x` or
`borders[2] ('bd-x')`. They come in three rounds: first missing or wrong
fields; once those are fixed, the consistency checks; once those pass, the
shape checks. The consistency checks are:
missing fields, wrong types, a field written twice, duplicate or empty IDs,
borders or ring steps naming something that does not exist, rings that do
not close, odd counts of numbers, numbers that are too large, roughness
outside 0 to 1, extra fields reusing a known name, text that is not UTF-8; (1.2) colours
that are not `"#rrggbb"`, a number scale whose `high` is not above `low`,
values naming an attribute or a choice that does not exist, values of the
wrong kind; (1.3) a group on a level that does not exist, a parent that is
not on the level just above, a family without levels, values naming no group
of their family; (1.4) a river with fewer than 2 positions or a
`channelWidth` not above 0, rivers and cities whose IDs are not unique in
the whole file; (1.5) dates without a label or a number, two dates with the
same ID or number, a change naming a date that does not exist, two changes
at the same date, a change with a missing `value`, values of the wrong kind; (1.6) a custom style with a wrong name, an unknown shape,
a number out of range, or a name and version listed twice.
The shape checks (since step 2b; messages start with "Map shape:") are:
two points at the same place; borders crossing or touching each other or
themselves away from a shared junction point; a province whose rings do not
go exactly round one closed area of the map (for example a hole lying
outside it); two provinces on the same area. A closed area with no province
is allowed (for example a lake). Ring directions are not checked: rings may
be written clockwise or anticlockwise.

## 5. Saving

**One-file maps (`.worldmap`, since 0.65.0).** An ordinary zip file holding
`map.json` (the text described here, unchanged) and every picture the map
names, under the name the map gives it: `background-` and 12 letters of the
picture's fingerprint for background images, `flag-...`, `portrait-...` and `symbol-...`
as before. There are no folders inside. PNG and JPEG pictures are stored as
they are, texts are compressed. The app recognises the file by its first four
bytes (`50 4B 03 04`), whatever its name; renamed to `.zip`, any computer
opens it. Every part is compared with its checksum: a damaged `map.json` is
refused, a damaged or missing picture does not stop the map from opening.
A part the app does not know is kept as it is when the map is saved, so a
later version may add new kinds of parts, under names that do not begin with
`background-`, `flag-`, `portrait-` or `symbol-` (such a part is dropped once the map no
longer names it). Parts inside folders are ignored. Limit: 1.5 GB in all once
unpacked; a flag or portrait over 10 MB is kept but not shown.
Apps before 0.65.0 refuse these files; "Save as" still writes the two older
kinds for them. The format version does not change, since the text does not.

**Compressed files.** A file whose name ends in `.gz` (the app offers
`.map.json.gz`) holds exactly the same text, compressed with gzip (like
`.svgz` for SVG). A test map of 5,000 provinces: 9.3 MB plain, 2.8 MB
compressed (measured in step 6). The app recognises a compressed file by its
first two bytes (`1F 8B`), whatever its name. Any gzip tool can unpack it.

The file is written to a temporary `name.(random).saving` beside the real
file, flushed to disk, then swapped in with one rename, so a crash while
saving never damages the previous file. After a sudden power cut the previous
version may come back, never a broken mix.

Accented letters are written as they are. Characters outside the basic range
(emoji, some rare scripts) are written as `\uXXXX` codes: same data, less
readable.
