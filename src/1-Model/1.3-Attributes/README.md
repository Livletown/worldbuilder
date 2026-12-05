# 1.3 Attributes

**What it does.** What a province is like, as the user defines it (step 7). The user creates attributes (`AttributeDefinition`) of four kinds, chosen by Alban on 5 December 2026: categories (choices with colours, such as cultures), numbers (with a colour scale), text, and yes/no. `AttributeBook` holds the attributes and every province's values. `AttributeColours` holds the map-mode rules: which colour a province gets when the map is coloured by one attribute.

**What it may use / must not do.** May use 1.1 Geometry, but only for IDs (`StableIds`) and `ExtraFields` (fields from newer app versions, kept unchanged). Knows nothing about shapes, dates, files or the screen. Changes only through commands (subset 1.5): the book itself is never changed, each change makes a new book.

**Why it is built this way.** Separate from geometry so attributes can be added or changed without touching the risky shape code. No attribute is built in (Alban's rule): "Culture" is just one the user may create. A never-changing book makes undo simple (keep the old book) and cheap (the new book shares memory with the old one). Kinds made by a newer app version are kept unchanged (`AttributeKind.FromNewerApp`), so friends with different versions never lose each other's data.

**Still to come.** Province groups in families (step 7 part B); values that change by date (step 9, subset 1.4); links to other entities (later, after Alban's choice).
