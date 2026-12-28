# Rulers of a throne

Makes all the rulers of an office between two years, with their families. You say what happened; the app makes the people that fit.

![A coup, and the lawful line that claims the throne](../pictures/generate-throne-events.jpg)

1. **World** > **Generate people...**, then **A throne**. Or **Generate rulers...** in the [Offices](offices.md) window.
2. **Throne**: the office, the two years, the law.
3. **Events**: what goes wrong, and when. Without events, every succession is calm and lawful.
4. **Keep**.

## Throne

- **Office**: a state without a head of state is offered too. Its office is then made at the same time, with the title you type.
- **Years**: the app proposes the first years without a ruler. Your two years are exact.
- **The first ruler**: the founder of a new dynasty, the heir of the last one, or a person of the map.
- **Make children for this ruler**: shown when the first ruler is on the map without children. Ticked, the app makes some, and the law says who inherits: usually the eldest son, but a law that puts brothers first still chooses a brother. A ruler who dies too young to leave a grown-up child (before about 33) gets none. Not ticked, the ruler has no children, unless an event asks for one (a child ruler, a daughter who inherits), and a brother or another relative inherits. When a new child contradicts a succession of the map, for example a duchy that went to the brother because there was no child, a window lists these successions: choose **Keep the children** (one of them can inherit the throne) or **No children** (a relative inherits it). The answer is remembered for this ruler only. The holders on the map never change.
- **People around rulers**: nobody, husbands and wives, or their children too. The part **Spouses** says which dynasties the husbands and wives come from: see [Generate people](generate-people.md).
- **The last one still rules**: ticked, the last ruler is still in office after the last year.
- **Succession law**: the rules are explained in [Offices](offices.md). **Save this law with the office** keeps it on the map with the rulers.
- **Only the next holder...**: to choose one successor yourself.

## Events

**Add event** adds one. **Suggest events** draws some that the law and the years allow; change them, or remove them with the cross.

| Event | What happens |
|---|---|
| Child ruler | The ruler dies and a child inherits, at the age you type. When the ruler is a child too, a little brother or sister inherits, sometimes at another age |
| A daughter inherits | The ruler has no son. A brother or a cousin may claim the throne against her. When the ruler is too young to have a daughter, a sister inherits |
| Disputed succession | The ruler dies, and someone else takes the throne before the heir |
| Dynasty dies out | Nobody is left: another family takes the throne |
| Coup | The ruler is overthrown |
| Abdication | The ruler gives the throne to the heir and lives on |
| Sudden death | The ruler dies in this very year |
| Interregnum | Nobody rules for some years |
| Occupation, republic | There is no ruler any more, for some years or for good |
| Election | The next ruler is elected |

- **Who takes the throne**: a relative, a new dynasty, a dynasty of the map, a person of the map that you choose, or **A line that claims it** (see below). For an election, also the winner of a vote.
- **The line that loses it**: what the family that loses the throne does. It accepts it, or claims the throne: for good, or until it dies out, gives up or returns, in the year you type.
- **The family ruling then**: when that line returns, what the family that has to leave does in its turn.
- An event that cannot happen is written in red with the reason. The others still happen.

## Several families that claim the throne

![Three families claim a throne at the same time](../pictures/generate-throne-claimants-events.jpg)

Any number of families can claim the same throne at once, whatever took it from them: a coup, a disputed succession, an election, an occupation, the return of another family.

- Each one is made to its end, and passes its claim on by the succession law. In the picture, each one has its own row.
- To let a family claim the throne to the last year, choose **Claims it, goes on**.
- To give the throne back to one of them, add an event, for example a coup or an occupation that ends, and choose **A line that claims it**. The button under it lists the families that claim the throne then, or says **No line claims the throne in that year**. The others go on claiming it.
- The law is on the side of one family at most: the one that lost the throne first, as long as it claims it.
- When everybody can be elected, a descendant of one of these families may inherit the claim of another one.
- Families that claim the throne on the map from an earlier **Keep** stay as they are: a new period does not make their next heirs.

## An occupation, a republic

![A throne left empty by a republic, and those who claim it](../pictures/generate-throne-republic-events.jpg)

The event **Occupation, republic** is for a state that has no ruler any more.

- **What comes instead**: an occupation, a republic, or something else that you name. The picture and the texts say it.
- Nobody rules. The family that ruled last claims the throne from the first day, and the claim passes from heir to heir by the succession law. The families that lost it before go on claiming it too.
- **The throne is back in**: the year when somebody rules again. Leave it empty when nobody ever does.
- **Who rules then**: the last ruling family, or another line that claims it. When there is one, the app first proposes the one that lost the throne the longest ago.
- **The line that loses it** is asked when the last ruling family does not come back: its claim goes on, dies out or is given up, or it accepts what happened.
- **The ruler** lives on without the throne, or dies.
- Where the law keeps the throne in no family, the family of the last ruler does not claim it.
- Only the throne changes. The provinces of the state stay as they are on the map.

## An election with real votes

![A vote of the election simulator gives the throne](../pictures/generate-throne-vote-events.jpg)

The event **Election** can ask the [election simulator](elections.md) who wins.

1. Make a country in **World** > **Elections...**, with its people and its parties.
2. In the event, choose **The winner of a vote**, then the country and the election. When an election is tied to this very office, the app chooses both by itself.
3. For each party, say who takes the throne if it wins: the lawful heir, a relative, a dynasty of the map...

- The people of the country vote in the year of the event, for one winner, under the law of that election. When the simulator holds this election in that year anyway, its own result is taken.
- Each party then shows its share of the votes; the winner is in bold.
- Change the parties or the voters in the other window: the ruler here changes with them.

## Read the picture

- The bands are the reigns, in the colours of the dynasties. Under them, the paler bands are those who claim the throne without having it, one row for each family.
- A pale band, for example **Republic**, stands where there is no ruler.
- The marks above are the events: click one to find it on the left.
- The tree shows all the families together, the rulers with their numbers.

After **Keep**, the claimants are in the [Offices](offices.md) window, under the holders.

[All pages](../README.md)
