# 3.8 Wiki

**What it does.** Reads the wiki of the app: the pages of `docs/wiki`, which are also read on GitHub. The build puts the pages and their pictures inside the app, so the wiki works without the Internet and always belongs to the version in use.

**What it may use / must not do.** Uses no other subset. It must not draw a page itself nor know the shortcuts: 3.3 does both (`WikiWindow`, `WikiPageView`).

**Why it is built this way.** One text for GitHub and for the app: two would soon disagree. The pages are Markdown (plain text with a few marks). Avalonia has no Markdown control and the free ones follow its new versions late, so `WikiReader` reads the few marks the wiki uses. A test refuses a page that uses another mark.

**What is here.** `WikiReader` (text to blocks), `WikiBlock` and `WikiPiece` (a heading, a table, a bold word...), `WikiPage`, `WikiLibrary` (all the pages in the order of the home page, links, search), `WikiFiles` (takes the pages and pictures out of the app).

**How to change the wiki.** See `docs/wiki-guide.md`.
