# Offices and parliament

An office is a post in a state: king, chancellor, council of twelve. Its holders are [characters](characters.md), from one year to another.

## The rulers

The first office of a state is its **Head of state**: whoever holds it is the ruler. The state card, the map mode of rulers and the timeline then know who reigned when. Ticking **Head of state** on another office moves it there: a state has one.

## The window

**World** > **States...**, part Offices, then **Offices...**.

![The offices of a state](../pictures/offices.jpg)

1. Type the name of an office and press Enter.
2. **Seats**: how many people may hold it at once. 2 for co-rulers, 40 for a council. Press **Save**.
3. **Add holders...** chooses one or several people. With one seat, several people follow each other by age: each one starts where the one before ends.
4. Type the first and the last year. The last year is not counted: who leaves in 1050 is followed by who starts in 1050.
5. Press **Save** on that line: a number typed but not saved is lost.

**Generate all dates** gives every holder an end year between the end of the holder before and their own death. Ticked, **until death** makes everyone hold it until they die. Someone without a year of death gets no date; the app names them. The dice on a line does it for one holder.

A click on the name of a holder opens their family tree.

## Rulers of the same name

The second Harold on a throne is written Harold II, and the first one becomes Harold I. The app counts them, in the order of time. Add an older Harold, and the others move up.

- A name held only once has no number.
- Each office counts for itself. Someone with two thrones may have two numbers: James VI on one, James I on the other, and James VI and I in the lists and on the map.
- Whoever loses the throne and takes it back keeps their number.
- The end of a name does not count when it is the person's dynasty or begins with a small word: Philippe de Valois and Philippe d'Anjou become Philippe I de Valois and Philippe II d'Anjou. John Paul is not a John.
- A holder without a first year counts as the earliest.

The column **Number** corrects the app:

| Choice | What it does |
|---|---|
| **Automatic** | The app counts |
| **No number** | Left out of the count, like a usurper nobody recognises |
| I, II, III... | This number. The next ones go on from it: after a Harold set to IV comes Harold V |

A number typed in a name, such as Harold II, counts too. The column then says **in the name**.

**Number same names** turns the numbers of an office on or off; then **Save**. It is on for a head of state of one or two seats, and off for the others.

## Find a holder

**Years** and the search above the table find one holder among many. A click on the title of a column sorts.

## The succession law

**Succession law...** says who should come next in the office. It is saved with the office, for all of history. To give one law to several offices, select them in the list with Ctrl + click first. **No law of its own** takes it away.

The rules are those of the table below. **Next holder...** starts from the law, and [Succession risks](succession-risks.md) judges by it whether each holder was the lawful one.

## The next holder

**Next holder...** finds who follows the last one who left, by the law of the office or another one. When nobody is left, it makes up an heir.

![The line of succession](../pictures/next-holder.jpg)

1. Choose the **Succession** and **Who** counts. The list shows the living people who may take the office, the first in line at the top.
2. The first is selected. You can select another one, or the new person of the last line.
3. **Appoint**. The window goes on with the holder after them.

| Succession | Who comes next |
|---|---|
| **Eldest child** | The eldest child, or their children if they are dead; then the next child; then brothers and sisters, uncles and aunts |
| **Youngest child** | The same, the youngest first |
| **Closest relative** | The fewest steps away in the family tree, then the elder |
| **Brothers and sisters first** | The generation of the holder, then the next one |
| **Eldest of the dynasty** | Its oldest living member |
| **Elected in the dynasty** | One of its members, at random |
| **Elected among everyone** | Anyone on the map, at random, even from another state |
| **Someone new** | Always a new person, without family |

- Another choice than the law of the office is only tried out. **Save this law** keeps it with the office.
- **Who**: with **Men first**, a son comes before every daughter. With **Men only**, women and those related through them are left out. **Women first** and **Women only** do the reverse. **Men and women alike** looks only at the age. In a dynasty or an election, only the person counts, not their ancestors: with **Men first**, a woman comes only when no man can.
- **Youngest age**: 0 lets a baby inherit.
- **Born out of wedlock too** and **Adopted children too** let them succeed.
- **New people live like**: how long new people live, from the presets of [Generate people](generate-people.md).
- **Draw again**: another new person, another election.
- **How many**: with 10, the nine holders after the first follow at once, in one step that <kbd>Ctrl+Z</kbd> takes back. It stops at someone without a year of death.

The new person is a child of the holder when the dates allow it, else a distant relative of the same dynasty. In an election among everyone, they have no family.

A holder still in office has no successor: give them a last year or a year of death first. The first holder of all is chosen with **Add holders...**.

## Elected offices

**Make it elected...** opens the [election simulator](elections.md) with an election for this office. Once it has one, the line says how often it is elected, and **Elections...** opens it.

## Many rulers at once

**Generate rulers...** makes a whole line of rulers between two years, with coups, crises and their families: see [Rulers of a throne](generate-throne.md).

## Claimants

Under the holders, **Claimants** lists who says the office is theirs without having it, such as the son of a king who was overthrown. They never count as rulers.

- **Add claimants...** chooses one or several people. Type the years of the claim, then **Save** on that line. Without a last year, the claim lasts until their death.
- **By the law**: ticked, the law of succession is on their side.
- They are marked in the tree of the succession.

## See the succession

**See succession** draws the [family tree](family-trees.md) of all the holders.

![The kings of Valmere, of three families](../pictures/succession.jpg)

- Strong boxes are the holders, with their number and their years in office.
- Pale boxes are the relatives between them.
- Holders without a family tie stand side by side, in the order of time. More than 12 steps apart counts as no tie.
- The + and - of each person, and all the rest, work as in any family tree. The tree follows the changes you make in the offices.

To find who inherited a second office, the foreign heirs and disputed crowns of the whole map: [Succession risks](succession-risks.md).

## Parliament

An office with several seats can be seen as an assembly: **Parliament view...** in the window of offices, or **Parliament** on the state card.

![A council of forty seats](../pictures/parliament.jpg)

| Setting | Choices |
|---|---|
| **Colour by** | Each member, their dynasty, or one of their attributes: party, faith |
| **Layout** | **Half circle**, **Horseshoe**, **Round table**, **Straight rows** |
| **Rows** | How many rows |
| **Seats** | **Round seats**, **Square seats** |

The legend counts the seats of each group. A click on a seat opens the person.

To fill an office with elected people, term after term: [Elections and the map](elections-and-map.md).

[All pages](../README.md)
