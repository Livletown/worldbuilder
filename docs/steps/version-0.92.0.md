# 0.92.0: Generate people, one window for rulers, houses and relatives

**Asked by the project owner:** creating the first characters of a state was too much work. Give two
dates and events (coups, crises, elections...) and get the rulers; draw a tree of houses and get its
people; make the family around one person. One window, well organised, in place of scattered tools.

## What was built
**World > Generate people...** (Shift+F7). First question: what do you start from?

1. **A throne.** Two exact years, a law of succession and a list of events, typed or suggested.
   Between two events every succession is calm and lawful. When someone loses the throne unlawfully,
   the lawful line accepts it, or claims it until it dies out, gives up or returns: chosen for each event.
2. **Houses.** A list of houses (years, where each comes from, how full it is) and of weddings; a wedding can
   found a house. Dynasties of the map can be part of it. Or families married at random, as before.
3. **People.** The family around the people selected (husband or wife, children, brothers and sisters,
   uncles and aunts, cousins), or their descendants, as before.

**Husbands and wives** belong to a dynasty too, for everyone generated: how many (75 % at first), and which
dynasties (any, the map's, new ones, or those chosen). Unmarried people of the map are married first if you wish.

For all: a picture that follows the choices, "Try again", a seed, "Keep" as one undo step. What was
not kept is found again. It replaces the window "Generate families", with all it did.

Also:
- **Claimants** of an office, under its holders in the Offices window and in "See succession". Saved
  in the map: format **1.39**, a new optional list. Older maps open as before.
- **Filters** in every list of people: married or not, with children or not, with an office or not.
- **Add holders...** and **Add members...** take several people at once.

## Where
- 1.21 MainLines (a line of heads year by year), 1.22 ThroneHistories, 1.23 HouseTrees, 1.24 Relatives.
- 1.9: `Claim`, `CharacterBookClaims`, `BookAdditions`, `FamilyStatus`. 1.5: `ClaimCommands`, `AddGeneratedPeopleCommand`.
- 2.1: `ClaimsJson`.
- 1.10: `SpouseChoices`, `SpouseDynasties`, `NewDynasty`; 1.21: `SpouseFinder`.
- 3.3: `SpousesPanel`, `GeneratePeopleWindow*`, the makers `*MakerPart*`, `PeoplePicture`, `ReignBar`, `HouseTimeline`, `DrawingViewer`.

## Why this way
- The dates are exact, so people are made to fit them. The law asks "Next holder" who inherits, so calm
  successions are also lawful for "Succession risks".
- A claim is not a reign: a claimant never counts as a ruler on the map or in the seats.
- The children of a ruler, or of the head of a house, stay in that dynasty, also when the ruler is a queen;
  otherwise every daughter would end the dynasty [inferred].
- Few cousins: only the relatives asked for, and those an event needs [the owner's wish].
- "Next holder..." stays a window of its own, to choose one successor by hand [inferred]. The new window opens it.
- An event that cannot happen is left out with its reason; the others still happen [inferred].

## What is not done
- Houses are typed in a list; drawing them with the mouse is for later (chosen by the project owner).
- Only offices with one seat get a history.
- Votes counted by the election simulator are not used by the event "Election", which draws at random.
- Someone already on the map keeps their dates: a coup makes them lose the throne, not their life.

## Review
A separate session, without the writer's context, read the code and tried thousands of random plans. It found
23 points: 12 mistakes (among them: someone who ruled and claimed at once, a second wife beside a living one, houses
whose members outlived them, a law forgotten when the window closed) and 11 smaller ones. All were fixed, and the main
ones are now tests (`HistoryRulesTests`, `GeneratePeopleMemoryTests`). Afterwards about 2000 random
histories, houses and families, with spouses from dynasties, were checked against the same rules without a new mistake.
Known and left: someone of the map keeps their dates, so an event that needs their death only takes their throne.

## What to try in the app
1. File > Demo map. World > Generate people... > A throne: choose Estval. Events > Suggest events.
2. Change one event into a Coup, lawful line "Claims it, returns". Look at the two lines in the tree.
3. Houses: change the years, add a wedding. Keep, then Ctrl+Z.
4. Characters: select a king, Generate relatives..., tick Cousins.
