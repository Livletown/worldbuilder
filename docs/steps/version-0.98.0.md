# 0.98.0: what is new in each version

**Asked by the project owner**, when merging 0.96.0: "Merge, then show what changed".

## What was built
- The update window lists what changed since the version in use, version by version, before **Update now**.
- A wiki page, "What is new" (also in the app), with the changes since 0.90.0.
- The release pages on GitHub begin with the ten newest versions, then the install guide as before.
- No change in the map file format.

## Where
- `docs/wiki/8-app/whats-new.md`: the one place where the changes are written.
- `.github/workflows/release.yml`: copies its first ten versions on the release page.
- 4.4 `NewsText` reads them there; 3.3 `UpdateWindow.ShowNews` shows them.

## Choices, and why
- One text for the wiki, the release page and the app, so that they never disagree.
- All the versions in between are shown: people skip versions, and some are never published.
- A test fails when the current version has no lines, so that no version is announced without its changes.

## Review
A separate review found no fault in the code. Corrected after it: an old picture in the wiki, and two sentences that
said a little too much.

## What is not done
- Version 0.96.0 looks for updates but does not show this list: the list appears from 0.98.0 on, for the versions after it.
- Someone more than ten versions behind sees the ten newest; the wiki has them all.
- Pages published before this one have no list.

## What to try in the app
1. Help > Wiki, page "What is new".
2. When a version after 0.98.0 is published: Help > Check for updates...
