# Report: version 0.68.0, a wiki of every feature (26 December 2026)

The project owner's request: "Create an exhaustive wiki about every feature of
the app." No change of the map file format.

## What was built
- **The wiki**: 40 pages in `docs/wiki`, in eight parts (Start, Provinces,
  Values, Time, World, Look, Files, The app), with 34 pictures of the real
  windows. GitHub shows it: open `docs/wiki/README.md`.
- **In the app**: Help > Wiki (F1), beside the map, without the Internet: the
  pages, a search, links, "back". It shows the user's own keys when they were
  changed. "Keyboard and mouse" moved from F1 to Shift+F1.
- **Tests that compare the wiki with the app**: a name in bold that is not in
  the app, a button or menu entry that is not in the wiki, a wrong key or a
  dead link makes them fail. How to change a page: `docs/wiki-guide.md`.

Where: `src/3-Presentation/3.8-Wiki` (new: reads the pages), `WikiWindow.cs`
and `WikiPageView.cs` in 3.3.

## Defects found while writing, and fixed
- **Parchment on enlarged screens.** With the Cartographer theme and a screen
  enlarged to 125 % or more, or a Mac's fine screen, dark wood showed through
  the bars and the panels. A test now draws at 125, 150 and 200 %. Seen in
  test pictures, not on a real computer.
- The style "Rule (few straight turns)" is now called "Straight"; in Split,
  the choice without a style is called "No style".
- "Label" of a dynasty is called "Title" everywhere.
- A hover text named an old menu entry and an old key.

## Features that do less than their name says (not changed)
1. River > Width, in the bar, is a width on the screen: the same number gives
   a wider river when the map is seen from farther. The side panel uses km.
2. "Default look" keeps the names shown or hidden, the order of map modes, and
   the settings of the state card and of substate names.
3. "Select family" and "With spouses" leave out husbands and wives who have
   parents, another marriage or other children on the map.
4. "Add person and their descendants" leaves out those of another dynasty.
5. Paint: Shift+click does not pick up the value of a nested group.
6. Export: "Width in pixels" also shows for SVG, where it is only the size at
   which the picture first opens.
7. A selected city has two boxes for its name in the side panel.
8. Flags are not in exported pictures.

## Inferred, not asked (say if you want otherwise)
- English, as the app. Pages are short; how-to in numbered steps, choices in tables.
- F1 opens the wiki, as in most programs.

## What is not done
- Links in a page need a mouse; with the keyboard, the list of pages is used.
- The wiki does not open by itself at the page of the window in use.

## Review
A separate review compared every sentence with the code: 36 remarks on the
pages and 8 on the code. The pages were corrected; of the code, all but the
links by keyboard, written above.

## What to try in the app
1. F1, then search "vassal".
2. Change the keys of Save in the settings, then open the page "Every command".
