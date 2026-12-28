# 1.25 Historical elections

**What it does.** Holds ready-made elections taken from history, from the Council of Athens to the parliaments of today, and gives them to a country of the election simulator (1.18). `HistoricalModels` is the list, written era by era in the files `Models...cs`; `ModelTree` sorts it by era, by place, by who votes or by how votes count; `ModelFit` finds what a model needs that the country already has (its substates, its religions, its ages); `ModelUse` makes the country with the offices chosen.

**What it must not do.** Remove or change what the user made: a model only adds, unless the user asks it to change the law of one of their elections. It must not change the map either: the command of 1.20 (`CreateOfficesCommand`) does.

**Why it is built this way.** A model is a description, not a country: "five hundred seats, fifty for each tribe, drawn by lot among the men over thirty". The same words can then be fitted to a new country, or to a state with its own substates and people.

**What is true and what is not.** The rules (seats, terms, who votes) follow the page named in `ReadMore`, and the ages the sources listed in `docs/steps/version-0.102.1.md`; the shares of the people and who likes which party are rough estimates, and each model says what it leaves out (`Simplified`).
