# Version 0.96.1: menus that opened empty

**What was wrong.** Three menus opened as a thin stroke with nothing in it:

- "Add event" (World > Generate people... > A throne > Events);
- "Country" (World > Elections...);
- the numbers of the holders in the Offices window.

**Why.** Their lines are written when they open. Avalonia 12.2.1 does not show lines that are first added at that moment. Observed in a test: the menu holds its lines, its picture holds none and is 2 pixels wide.

**What was done.** `LateMenu.cs` (3.3) makes these three menus: it always holds one line, replaced before it is seen. The other buttons that open a menu, a list or a bubble were read one by one: they are filled before they open, and do not have the fault.

**Tests.** `LateMenuTests.cs` clicks the three kinds of menus and looks at the lines drawn, twice each. It fails without the fix. Another test refuses a menu filled in its `Opening` event outside `LateMenu.cs`.

**File format.** Unchanged.

**To try.** The three buttons above.
