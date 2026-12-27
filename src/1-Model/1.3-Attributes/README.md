# 1.3 Attributes

**What it does.** What a province is like, as the user defines it (step 7). The user creates attributes (`AttributeDefinition`) of four kinds, chosen by the project owner on 5 December 2026: categories (choices with colours, such as cultures), numbers (with a colour scale), text, and yes/no; and (step 7 part B) group families: user-named levels (such as Area inside Region) and nested groups of whole provinces (`GroupFamily.cs`, `AttributeDefinitionGroups.cs`). `AttributeBook` holds the attributes and every province's values. `AttributeColours` holds the map-mode rules: which colour a province gets when the map is coloured by one attribute. `MapLegend` (step 8) lists a map mode's colours with their meaning and province counts, for the screen and later for exported pictures.

**What it may use / must not do.** May use 1.1 Geometry, but only for IDs (`StableIds`) and `ExtraFields` (fields from newer app versions, kept unchanged). Knows nothing about shapes, dates, files or the screen. Changes only through commands (subset 1.5): the book itself is never changed, each change makes a new book.

**Why it is built this way.** Separate from geometry so attributes can be added or changed without touching the risky shape code. No attribute is built in (the project owner's rule): "Culture" is just one the user may create. A never-changing book makes undo simple (keep the old book) and cheap (the new book shares memory with the old one). Kinds made by a newer app version are kept unchanged (`AttributeKind.FromNewerApp`), so friends with different versions never lose each other's data.

**Why groups are an attribute.** A family is one more kind of attribute: a province's value is its own smallest group, and its larger groups follow from each group's parent. So families reuse the book, undo, saving and map modes for free, and two families (Geography, Church) may overlap freely while groups inside one family nest cleanly (the project owner's rules, 5 December 2026).

**Why states are an attribute too (format 1.12).** The kind `States` (`StateFamily.cs`, `AttributeDefinitionStates.cs`, `AttributeDefinitionStateLinks.cs`, `StateLevels.cs`): states inside states at any depth, linked by dated links of kinds the user creates (the project owner's characters-and-states spec, choices B1 and B2). Like a family, a province's value is its own (smallest) state, so values, painting, history, saving and map modes are reused; unlike a family, there are no named levels: one map mode per depth ("top states", "1 level down"...), and a link whose kind is not "drawn in the upper state's colour" (a vassal) is shown as a state of its own (four ways to colour it, and its overlord in its name: `LinkKind.cs`; the rules are in `StateColours.cs`, format 1.33). Links change only through their own commands (subset 1.5); circles are refused. A removed state or kind turns the links naming it into "under none" (at the same date for a dated link), never drops them, so an older link cannot run on and close a circle.

**Short and long names of states (format 1.34).** `StateNames.cs`: the name of a state is its short one ("France"); a title ("Kingdom of") before it makes the long one, unless it is written by hand. `StateNameStyle` says which one the map writes; it is kept in the look (subset 1.8).

**Time.** The book holds the values at ONE moment. Values that change by date (step 9) live in subset 1.4, which gives the state at a date as an ordinary book (`AttributeBook.WithValues`, `AttributeBook.Refitted` exist for it).

**Dated moves (format 1.11).** A group may move to another larger group from a date on (`ParentChange.cs`, `AttributeDefinitionDated.cs`). This subset knows dates only by ID: subset 1.4 passes each date's ordering number to work out the family at a date.

**Name lists (format 1.17).** A category choice may name a list of names kept in the app's settings (`CategoryChoice.NameList`, only the name); subset 1.10 uses it to pick names. This subset never uses 1.10.

**Still to come.** Links to other entities (later, after the project owner's choice).

**Copies (0.58.0).** `AttributeCopies` makes a copy of an attribute for "Copy" and "Paste": the same choices, levels, groups or states under new IDs, without the values of the provinces.
