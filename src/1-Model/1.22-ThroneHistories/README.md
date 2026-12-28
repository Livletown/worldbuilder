# 1.22 Throne histories

**What it does.** Makes all the rulers of an office between two dates: who ruled, their families, and what happened at each `ThroneEvent` the user asked for (a coup, a child ruler, an interregnum...). Between two events every succession is calm: the lawful heir inherits. After an event that takes the throne from a family, its line lives on beside those who rule: it claims the throne until it dies out, gives up or returns. `ThroneCheck` says beforehand why an event is impossible; `EventSuggester` draws events; `ThroneMaker` makes the history; `ThroneHistory` is the result, with one sentence for each event.

**An election by votes (0.93.0).** `ThroneVote` says which election of the simulator gives the throne and who stands for each party; `ThroneVotes` holds the vote, one more election in the year of the event; `DecidedEvents` writes the winner in the event before the history is made, so that the rest knows nothing of parties.

**No throne (0.99.1).** An occupation or a republic, the one event after which nobody rules: `ThroneState.ThroneIsGone` stays true until the family that ruled last, or another line, comes back (`EventMakerNoThrone`), or to the last year.

**Several lines (0.102.0).** Every event that takes the throne from a family may leave a line that claims it. `ClaimMaker` makes each line at once to its end, so any number of them stand side by side; `ThroneState.RivalsOf` keeps them apart, and the law is on the side of one at most. An event can bring one back: it names the line by the `Id` of the event in which it lost the throne (`ClaimantLines`). When nobody is left to claim the throne, `RivalMaker` makes a brother or a cousin: an event never fails for want of people.

**What it may use / must not do.** May use 1.1, 1.3, 1.9 Characters, 1.10 Generators, 1.18 Elections, 1.19 Election runs and 1.21 Main lines. Changes nothing on the map: the window shows the result, and "Keep" adds it with a command of 1.5.

**Why it is built this way.** The dates of the user are exact, so the people are made to fit the events, not the other way round. The stretch between two events is one attempt: when the people drawn cannot do what the event asks, that stretch is drawn again, up to 40 times, and the best attempt is kept. The history before it stays.
