# Report: version 0.23.0, lineages and the house view (6 December 2026)

Third part of the project owner's characters-and-states spec: dynasties
and houses ("lineages"), the rule that gives newborns their lineage,
"found a new lineage from these two", a Lineages window, and the house
view in the family tree window. File format 1.14.

## What was built
- **Model, subset 1.9 Characters** (`src/1-Model/1.9-Characters`):
  - `Lineage`: one kind of object for dynasties and houses; the user's own
    label ("Dynasty", "House", "Clan"), a name, a colour, a founding date
    (a number plus an optional text, like a birth), notes, and the ONE or
    TWO older lineages it comes from (none = a founding lineage, one = a
    branch, two = a house born of two lineages), at any depth;
  - `LineageRule`: the rule for newborns (father's, mother's, or the
    higher-ranked parent's lineage);
  - `Character.LineageId`: the lineage a person belongs to (at most one);
  - `CharacterBook` now holds the lineages too (`CharacterBookLineages.cs`:
    members, branches, add, change, remove, found);
  - `LineageRules`: older lineages exist, no lineage comes from itself
    (a cycle check, as for "nobody is their own ancestor"), every
    character's lineage exists;
  - `LineageInheritance`: a newborn's lineage from both parents' lineages
    and rules (see the decisions below);
  - `LineageTreeLayout` (+ `LineageTreeLayoutOrder.cs`): the house view's
    layout, a layered drawing (Sugiyama et al. 1981): older lineages
    above, younger below, rows ordered so lines cross little.
- **Commands** (subset 1.5, `LineageCommands.cs`): `AddLineageCommand`,
  `ChangeLineageCommand`, `RemoveLineageCommand` (members then belong to no
  lineage, younger lineages forget it), `FoundLineageCommand` (the new
  lineage and the people who move into it, one undo step). A character's
  own lineage changes with `ChangeCharacterCommand`.
- **File format 1.14** (subset 2.1, `LineagesJson.cs`): optional top-level
  `lineages` and character `lineage`, described in `docs/file-format.md`
  section 2.14. Unknown fields and unknown rule words are kept. A 1.13 app
  keeps both unchanged. Old-version file `format-1.14.map.json` added.
- **Interface** (subset 3.3):
  - Map > Lineages... (`LineagesWindow*.cs`): searchable list; name,
    label, colour, founded, rule, notes; older lineages ("Choose...",
    "None"); younger lineages (click to go); members ("Leave", "Add
    member...", a click opens the person); "Found a new lineage...",
    "House view...", "Remove lineage"; Ctrl+Z inside.
  - "Found a new lineage..." (`FoundLineageWindow.cs`): name, label, an
    optional second older lineage, and the people who move into it
    ("Add person...", "Add person and their descendants...").
  - Characters window: a "Lineage" line ("Choose...", "None", "By rule");
    "Add child" gives the child the lineage of the rule.
  - Family tree window: "Houses" switches to the house view (boxes are
    lineages with their colour, founding date and member count; purple
    dashed lines for a house of two lineages; click to re-centre; Back,
    Go to...); "People" switches back. Person boxes now carry a thin band
    of their lineage's colour.

## Decisions taken without the owner (inferred, easy to change)
1. **How two rules mix** (`LineageInheritance.cs`): a parent's lineage
   "claims" the child when its rule points at that parent. If exactly one
   claims, it wins; if both or neither do, the higher-ranked parent's
   lineage wins (else the other parent's). So a child always gets a
   lineage when a parent has one; the user can remove it.
2. **Higher-ranked parent** = the father until functions exist (the next
   part); with no father, the mother.
3. A person belongs to ONE lineage. Founding a house moves its people out
   of the old one; the old one stays visible as the house's older lineage.
4. A new lineage typed in the list is labelled "Dynasty"; a founded one
   "House", with the rule of the lineage it was founded from. Colours come
   from the palette of new choices, in turn.
5. House view: the lineage, all its older lineages, all its younger ones,
   and the other parent of a younger two-parent house (paler; its own
   family not followed); cousins (other branches of an older lineage) are
   left out until you click the older lineage. At most 300 boxes.
6. No coat of arms yet (the spec marks it optional): it will come with the
   states' flags, which need the same "image beside the map file" handling.
7. No lineage map mode yet: "ruler's lineage" needs functions (next part).

## Tests and review
About 30 new tests (rules, members and branches, removing and founding,
the newborn rule table, house view layout, commands and undo, file reading,
writing and refusals, old files, the Lineages, founding and family tree
windows, the Characters window's lineage line). The full suite passed
(1,203 tests) before the review. A separate review found no bug in the
model, the commands or the file reading and writing, and three small
window bugs, all fixed: after "Found a new lineage..." was cancelled,
fields typed next were not saved; leaving a lineage or character without
changes wrote "Nothing changed." in the status line (the Characters window
had it too); the lineage chooser said "no lineages yet" when the person was
in the only one. Other points applied: "Add person and their
descendants" no longer pulls in descendants who belong to another lineage
(a daughter's children in their father's house); the older-lineage chooser
leaves out lineages that would make a circle; "By rule" on a founder (no
parent with a lineage) no longer quietly removes their lineage; the "None"
step is called "Leave lineage"; lineage problems in a file are named
"lineages: ..." instead of "characters: ..."; two long functions split.

## Known limits
- Like the characters, each undo step keeps a whole book (references only).
- A newer app's word for `rule` comes back if the user picks the father's
  rule after it was replaced (same limit as `sex`).
- The house view's rows put a founding lineage at the top even when its
  only branch is far below (lines then run long), and such a long line can
  pass behind a box of a row in between; fine for tens of houses.

## What to try in the app
1. Map > Lineages...: type "Capet", Enter. Type "Iso", Enter; set its
   rule to "Mother's lineage" and Save changes.
2. Map > Characters...: give Robert the lineage Capet ("Choose..."), and
   his wife Adela the lineage Iso; "Add child": the child is a Capet.
3. Back in Lineages, on Capet: "Found a new lineage...", name it
   "Capet-Iso", "Choose..." Iso as the second lineage, "Add person and
   their descendants..." the child, then Found.
4. "House view...": Capet and Iso above, the new house below, joined by
   purple lines; click a box to re-centre, Back to return.
5. Map > Family tree...: the boxes now show a band of the lineage colour;
   "Houses" switches to the house view of the person shown.
