# 1.17 Succession risks

**What it does.** Goes through the offices of the map and says where a succession brings a foreign inheritance or a crisis (0.85.0, the project owner's request). `SuccessionCheck` finds the successions to look at: those of one year ("what if every ruler left office now?") or all those of history. For each it asks 1.10 for the line of succession and makes a `Succession`, with its `SuccessionWarning`s. `ForeignTies` looks for heirs with a foot in another realm; `CrisisSigns` for missing, young, distant or disputed heirs; `Aftermath` compares with what really happened next. `Realms` says which states belong together at a year.

**What it may use / must not do.** May use 1.1 (through the others), 1.3 Attributes and 1.4 Time (the states and who lies under whom at a date), 1.9 Characters and 1.10 Generators (the law and the line of succession). Changes nothing and stores nothing: the window (3.3, `SuccessionRisksWindow.cs`) shows what it finds.

**Why it is built this way.** The law of succession is not saved with an office, so one law is given for all the offices looked at. The words of a warning are made here, not in the window, so that tests read what the user reads. It is a subset of its own, and not a part of 1.10, because it makes nothing up: it only judges, and it needs the states at a date, which the generators do not.
