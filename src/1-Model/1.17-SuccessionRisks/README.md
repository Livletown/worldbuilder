# 1.17 Succession risks

**What it does.** Goes through the successions that are on the map and says which ones were a foreign inheritance or a crisis (0.85.0, the project owner's request; real successions only since 0.87.0). `Handovers` finds them: who left an office, who took it, when. For each, `SuccessionCheck` asks 1.10 for the line of succession under the law of the office and makes a `Succession`, with its `SuccessionWarning`s. `ForeignTies` looks at what tied the new holder, or a rival, to another realm; `CrisisSigns` at whether they were the lawful heir, a child, a distant relative, and who else had a claim. `Realms` says which states belong together at a year.

**What it may use / must not do.** May use 1.1 (through the others), 1.3 Attributes and 1.4 Time (the states and who lies under whom at a date), 1.9 Characters (the offices and their laws) and 1.10 Generators (the line of succession). Changes nothing and stores nothing: the window (3.3, `SuccessionRisksWindow.cs`) shows what it finds.

**Why it is built this way.** The words of a warning are made here, not in the window, so that tests read what the user reads. It is a subset of its own, and not a part of 1.10, because it makes nothing up: it only judges, and it needs the states at a date, which the generators do not.
