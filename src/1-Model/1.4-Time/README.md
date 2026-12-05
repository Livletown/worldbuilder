# 1.4 Time

**What it does.** When things are true (step 9). `HistoryDate`: a free-form date (a text label plus an ordering number). `Timeline`: the dates, always sorted by number, no two sharing a number. `ValueChange` and `ChangeLog`: per province and attribute, "from this date on, the value is V" (or no value). `TimedAttributes`: the starting values (an ordinary attribute book from 1.3) plus the timeline and the change log; `StateAt(date)` gives the values at a date as an ordinary book, and `WithEdit` writes an edit made at a date as "from this date on". Named ages arrive in step 10.

**What it may use / must not do.** May use 1.3 Attributes, and 1.1 Geometry only for `ExtraFields` (fields of a date written by a newer app, kept unchanged). No calendar arithmetic and no simulation. Never changed in place: every change gives a new object, like the attribute book.

**Why it is built this way.** Decisions 9a and 9b: shapes are fixed over time; only attribute values change, at dates the author names freely. Giving the state at a date as an ordinary book means everything built before (map modes, legend, panel, colours) works at any date without knowing about time. Values that change by date are written only where they change, Paradox style, so 100 dates do not mean 100 copies of the map.

**Speed.** Working out a date touches only provinces that have a change (about 35 ms for 5,000 provinces with 10 changes each and 100 dates, measured once in a Release build on the cloud test machine); the screen then draws with no further work, so there is no lag within a date (design document: switching dates may take a moment).
