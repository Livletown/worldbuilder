# 0.93.0: thrones won by votes, houses drawn with the mouse

**Asked by the project owner:** the two follow-ups of "Generate people", both at once: the event "Election" of a
throne uses the election simulator, and the tree of houses can be drawn. And a correction: "Queen's children
should follow the law, no exception unless stated otherwise."

## What was built
1. **A throne won by a vote.** Event "Election", "Who takes the throne": **The winner of a vote**. Choose a country and an election
   of World > Elections; for each party, say who takes the throne if it wins. The people of the country vote in the
   year of the event; each party shows its share. When an election is tied to the office, it is chosen at once.
2. **Houses drawn with the mouse**, beside the form. On the picture along the years: draw a house, drag its ends or
   the whole band, drag it onto another one for a wedding, down to the empty line for a branch; drag a
   wedding down for the house it founds. The right button removes. Ctrl+Z takes back.
3. **Children of a queen** follow the rule of the dynasties, like everybody's: usually the father's, so that his
   dynasty takes the throne after her. The box "Children of a queen stay in her dynasty" (Spouses) states the exception; it is not ticked at first.

Also: a house removed from the form takes its weddings with it; before, they went to another house.

No new file format: what these windows ask is not saved in the map, only the people they make.

## Where
- 1.22: `ThroneVote`, `ThroneVotes`, `DecidedEvents`. It may now use 1.18 and 1.19.
- 1.23: `HouseTreeEdits`. 1.21: `HeadFamily`, `LineWalker`.
- 3.3: `ThroneVotePart`, `TakerChoice`, `HouseTimelinePointer`, `HouseTimelineDrag`, `HousesMakerPartDrawing`.

## Why this way
- The simulator elects parties, a throne needs a person: so the user says who stands for each party [inferred].
- A throne falls empty when its ruler dies, not when a term is over. So one more vote is held that year, with the same people and
  law, for one winner. When the simulator holds that election in that year anyway, its result is taken: both windows agree.
- During a drag only a dashed shape moves; the tree changes once, when the button is released.

## What is not done
- The one who loses the vote claims nothing by themselves: "The lawful line" says what the lawful heir does, as before.
- A vote kept on the map does not follow later changes of the parties.
- The last year of the tree is typed, not dragged.

## Review
A separate session, without the writer's context, found 14 points. The main ones: a crash when the tree changed during
a drag, Ctrl+Z that could undo the map instead of a drawing, the heir made for a childless queen who ignored the box, two parties
standing for the same person, choices lost when a country was removed and put back. All were fixed; the main ones are now tests
(`HouseDrawingTests`, `ThroneVoteWindowTests`, `ThroneVoteTests`, `SpouseDynastyTests`).

## What to try in the app
1. World > Elections: add a country whose years cover the throne's. World > Generate people... > A throne > Events > Add event > Election >
   The winner of a vote. Change who likes a party in the other window and watch the ruler change.
2. Houses: drag on the empty line under the houses; drag one house onto another; Ctrl+Z.
3. Spouses: tick and untick "Children of a queen stay in her dynasty" with the event "A daughter inherits".
