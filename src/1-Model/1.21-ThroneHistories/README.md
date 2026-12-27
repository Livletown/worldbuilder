# 1.21 Throne histories

**What it does.** Makes all the rulers of an office between two dates: who ruled, their families, and what happened at each `ThroneEvent` the user asked for (a coup, a child ruler, an interregnum...). Between two events every succession is calm: the lawful heir inherits. After an event that breaks the law, two lines live on: those who rule, and the lawful line that claims the throne, until it dies out, gives up or returns. `EventCheck` says beforehand why an event is impossible; `EventSuggester` draws events; `ThroneMaker` makes the history; `ThroneHistory` is the result, with one sentence for each event.

**What it may use / must not do.** May use 1.1, 1.3, 1.9 Characters, 1.10 Generators and 1.20 Main lines. Changes nothing on the map: the window shows the result, and "Keep" adds it with a command of 1.5.

**Why it is built this way.** The dates of the user are exact, so the people are made to fit the events, not the other way round. The stretch between two events is one attempt: when the people drawn cannot do what the event asks, that stretch is drawn again, up to `ThroneMaker.MostAttempts` times, and the best attempt is kept. The history before it stays.
