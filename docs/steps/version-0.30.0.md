# Report: version 0.30.0, absorbing and releasing states (7 December 2026)

Ninth part of the project owner's characters-and-states spec (section 2.3
"Absorption and release"): a state can absorb another at a date, and a
state absorbed earlier can be released at a later date. No file format
change: both actions write ordinary dated links and values (format 1.18
stays).

## What was built
- **Commands** (subset 1.5, time commands, one undo step each):
  - `AbsorbStateCommand` (`StateAbsorption.cs`): from a date on, the
    states lying directly under the absorbed state lie under the absorber,
    each with the kind of link it had; the absorbed state becomes a state
    under the absorber (a kind the user picks) or ENDS: it lies under no
    state and its provinces and cities go to the absorber. A state that
    absorbs its own overlord first takes the overlord's place (its upper
    state and kind at that date), so the links never go round in a circle.
  - `ReleaseStateCommand` (`StateRelease.cs`): from a later date, the
    state is independent again; the states it lost at the chosen
    absorption date that the user left ticked lie under it again with
    their old kind; if asked, the provinces and cities it lost then come
    back from whoever still holds them.
- **`StateLosses`** (`StateLosses.cs`): reads from the history what a
  state lost at which date (states that left it, provinces taken by
  another state) and what of that still lies where that date put it at the
  release date. Nothing is saved for it, so it also finds absorptions made
  by hand and in older files.
- `StateLinkCommands.cs`: the shared "link at a date" and "store states
  after the circle checks" helpers now serve several states at once
  (behaviour of the existing link commands unchanged).
- **Interface** (subset 3.3, `StatesWindowAbsorb.cs`): a new "Absorb and
  release" part in the States window, under the links:
  - "Absorb [state] at [date] which [ends: its provinces come here /
    becomes a Substate of ...] [Absorb]", starting on "(choose a state)";
  - "Release <state> at [date]": the dates when it lost something (the
    latest first), the states lost then, ALL TICKED, with where each lies
    now, and "Give back its N provinces and cities lost then (held now by
    ...)"; unticked boxes stay unticked if the window is rebuilt.
- **Tests**: `StateAbsorptionTests` (model: ends, kept as substate,
  vassal, own overlord, refusals, release with ticked and unticked parts,
  several loss dates, things that moved on since, undo through the
  editor) and `StateAbsorptionWindowTests` (the real window: absorb,
  release, undo).

## Decisions (inferred, easy to change)
- "Absorbed at a date" only, never "from the start": otherwise no earlier
  date shows the old situation and Release could not find it.
- A state that ends simply has no province and no state under it from
  then on: there is no "end date" on states (that would need a format
  change). Its functions, holders and attributes stay.
- Release asks which earlier date to undo (the latest loss is offered
  first), since a state may have lost things more than once.
- Release always makes the state independent (the spec: "frees the
  state").

## Review (separate session, without the writer's context)
14 findings. Applied: no absorption "from the start"; a state can absorb
its own overlord (was refused); headers that described the refusal the
wrong way round; "lost at a date" now worked out once and shared by both
questions; a lost state whose kind of link is gone is left out of the list
rather than silently skipped; unticked boxes survive a rebuild of the
window; the absorb list starts with no state chosen; the holders of the
provinces to give back are named; long methods split; more tests.
Written down, not changed:
- a state that ENDS keeps what the history already says about it after
  that date (a later link, provinces painted into it later): it comes back
  then (said in the Absorb button's tooltip);
- something given to the absorbed state AT the absorption date itself
  (painted or linked that same date) is replaced by the absorption, so
  Release cannot offer it back;
- the window test covers the main path only (absorb, release, undo).

## Not done
- No "end date" for states; no marker on the map for an absorption.
- Release offers only what still lies with the state that took it; things
  that moved on later must be moved back by hand.

## What to try in the app
1. Open a map with states and at least two dates (Attributes > the States
   attribute > States...).
2. Pick the absorbing state; in "Absorb and release", choose the state to
   absorb, a date, and "ends" or "becomes a Substate"; click Absorb. Move
   the date before and after: the map changes only from that date on.
3. Pick the absorbed state, choose a later date under "Release": its
   former substates are listed, ticked; untick one, click Release.
4. Ctrl+Z takes back each action in one step.
