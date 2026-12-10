# Report: version 0.47.0, a timeline under the map (10 December 2026)

The project owner's request, with a picture of a school history frieze
(a year axis, coloured era bands with text inside, rows of reigns, event
boxes joined to the axis): "add a timeline editor such as this one".
His choices, among four options each: (1) a panel like the history panel,
another one, on F5; (2) periods he makes himself (name, colour, start,
end, text, sub-periods in rows under the main band) plus an optional row
made from a state's rulers; (3) events "at d/m/y (or m/y or y)" and
events "from X to Y", two different things; (4) forms to type them AND
dragging to move them. File format 1.26.

## What was built
- View > **Show the timeline** (F5), or the **Timeline** button beside the
  date list: a panel under the map (and under the history text when both
  are shown), a third of the height at first; its splitter can be
  dragged; "×" hides it. Hidden when the app starts.
- The bar: **+ Period**, **+ Event at a date**, **+ Event from… to…**,
  **Rulers row** (a list of the states that have a head-of-state
  function, named by it, such as "King of France"), **Fit**.
- The drawing: periods as coloured bands (row 0 is the tall main band
  with the name and text inside; rows 1 to 4 under it for sub-periods),
  the rulers row (each reign in its lineage's colour, from the holdings of
  the state's head-of-state function), the year axis with numbers at a
  readable step and month marks when zoomed in, the map's dates as small
  marks (the date the map shows marked by a dashed line across), and the
  events as boxes under the axis, joined to their date (a dot) or their
  span (a thick bar), placed in lanes so that no box covers another.
- Mouse: the wheel zooms around the mouse; dragging the background moves
  the years; a click selects; dragging a period or an event moves it in
  time, its length kept; dragging a period's left or right edge changes
  only its start or end; a double-click opens the form (on an empty place:
  a new event at that date); Delete removes the selected item; a click on
  the axis shows the map at the nearest date; resting the mouse on an
  event shows its text. Each drag or form is ONE map undo step.
- Dates: a year, a month of a year or a day, typed "18/5/1804", "5/1804"
  or "1804" (negative years allowed, up to one billion). A dragged date is
  as precise as the zoom allows (years, months when months are 24 pixels
  wide, days when days are 8 pixels wide), and a date moved by whole years
  keeps its own month and day.
- Where: 1.12 Chronicle `TimelineDate`, `TimelinePeriod`, `TimelineEvent`,
  `TimelineBook`; 1.9 `Reigns.cs`; 1.5 `TimelineCommands.cs`,
  `ITimelineCommand.cs`, `MapEditorTimeline.cs`; 2.1 `TimelineJson*.cs`
  (docs/file-format.md section 2.21); 3.3 `Timeline*.cs`,
  `MainWindowTimelinePanel.cs`. The sample map has two periods and two events.

## Why it is built this way
- The timeline has its own dates instead of the map's history dates,
  since a battle in May 1804 often falls between two map dates. The map's
  dates (their numbers) are marked on the axis, to link the two.
- One painted control instead of one control per box: fast with hundreds
  of events and reigns, and the layout (`TimelineLayout.cs`) is plain
  arithmetic that is tested without a window.
- The rulers row is not stored: it is worked out from the functions each
  time, so it follows every change of rulers. Only the state is saved.

## Inferred, not asked (say if you want otherwise)
- Clicking the axis shows the map at the nearest date (by number).
- Every month counts 31 days on the axis (no calendar: a fantasy world
  has its own).
- A reign ends at its holding's end, else at the ruler's death, else at
  the next reign's start (the same rule as the Functions window). A ruler
  with no end who outlived the next ruler's start overlaps the next reign,
  and the later box is drawn over the earlier one.
- Two periods of one row that overlap are drawn one over the other (the
  later in the list on top); put them on different rows.

## Separate review (13 findings) and what was done
Fixed: a crash when dragging a date past the largest whole year (years
now limited to one billion, the view too); a drag at year zoom dropping
the days of a date (dates keep their precision); a drag left half-done
when another window takes the mouse; right and middle clicks dragging;
Delete after a form reaching the map (the timeline now takes the focus);
the event text never shown (now a tip on the box); a double-click on a
reign opening a new event form; a never-ending month loop at extreme
positions; Windows line ends in texts; a wrong example in a file comment;
the drawing file over 300 lines; the window layout's indentation.
Written down (above): overlapping periods of one row, reign ends.

## Tests
Model: `TimelineDateTests`, `TimelineBookTests`, `TimelineCommandTests`,
`ReignsTests`. Storage: `TimelineFileTests`, `format-1.26.map.json`
in `OldFileTests`. Presentation: `TimelineLayoutTests` (view, layout,
forms' checks) and `TimelinePanelTests` (F5, drag an event and a period
edge, keep a day's precision, Delete, axis click, rulers list, picture
`artifacts/visual-tests/timeline-panel.png`).

## Not done
- No links from events to provinces or states.
- No export of the timeline as a picture.
- Text inside sub-period bands is cut at the band's end.

## What to try in the app
Press F5. Click "+ Period", type 1000 and 1066, OK; "+ Event at a date",
type 14/10/1066, OK; drag the event box sideways, then press Ctrl+Z.
Drag the band's right edge. Pick a state in "Rulers row" (it needs a
head-of-state function with holders, in the States window). Click the
axis near a map date: the map shows it.
