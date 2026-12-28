# Rules for every coding session on this repository

Read this before changing anything. These rules come from the design document
("Fantasy province map app: design document") and from the owner.

## Who this code is for
The owner does not read the code while it is being written. He will take it over
himself in about three years, once he has learned to program. Every line must
be understandable by a beginner with a C# book at hand.

## The architecture tree (never break it)
- 4 sets = 4 C# projects in `src/`: 1 Model, 2 Storage, 3 Presentation, 4 AppHost.
- Each subset = one numbered folder (e.g. `src/1-Model/1.1-Geometry`) with its
  own namespace (e.g. `Worldbuilder.Model.Geometry`) and a README.md.
- Who may use whom is written in `tests/Architecture.Tests/ArchitectureTree.cs`
  and checked by tests. Presentation (3) NEVER uses Storage (2).
- A new folder needs: a README.md, an entry in ArchitectureTree.cs, and the
  matching namespace in every file.

## Writing code
1. One module, one job. Each folder's README.md (5 to 15 lines) says what it
   does, what it must not do, and why it is built that way.
2. Every file starts with a header comment: WHAT it is and WHY it exists.
3. Every public type and member has a `///` doc comment (inputs, output, an
   example where useful). The build fails without it.
4. Comments explain WHY, not only what. Cite the source of any non-obvious algorithm.
5. Plain code: no clever shortcuts when a longer obvious version exists. Files
   under about 300 lines, functions under about 50. No implicit usings.
6. The map changes ONLY through commands (subset 1.5): named, undoable actions.
7. Geometry and terrain styles use plain arithmetic, so Windows and macOS give
   identical results.

## Map files from older versions (the owner's rule, step 12)
- A newer app must always open files made by any older app version.
  `tests/Storage.Tests/TestFiles/old-versions/` holds one file per format
  version: never change or delete them; add one whenever the format version
  is raised (a test fails otherwise).
- Removing or changing a feature: ASK THE OWNER EACH TIME which he wants:
  (a) convert the old data to the new feature: a migration in subset 2.3
  (`src/2-Storage/2.3-OldFileUpgrades`); this always means a new MAJOR
  format version, so older apps refuse the converted files; or (b) keep the
  old data in the file, unchanged, but ignore it in the app (not drawn, not
  used): stop reading and checking the field, so it becomes an unknown field
  kept as it is. Limit: inside ring steps, number lists, `background`,
  `borderStyles`, the styled parts of history texts, the blocks of `whoVotes` and `whoCanBeElected`, and timeline dates unknown fields are not kept, so (b) is impossible there
  without a major version. Never delete old data from the file silently.
- Code that exists ONLY to open older file versions goes in subset 2.3 and
  nowhere else, so it can be removed for a lighter app (its README says how).
  Older apps may refuse newer files.

## Versions are pinned
- .NET SDK: `global.json`. Packages: `Directory.Packages.props` (exact
  versions) plus `packages.lock.json` files (commit them after any change).
- GitHub actions are pinned to commit SHAs in `.github/workflows/`.
- Every new package must have a GPL-3.0-compatible licence (MIT, Apache-2.0, BSD).

## The Mac is paused (the owner's decision, 27 December 2026)
- No Mac tests and no Mac release, except when the owner asks for one version
  (0.106.1 on 28 December 2026). A pass on Windows is enough to merge.
- If a change can behave differently on a Mac, add a line to
  `docs/mac-later.md`. The next Mac version waits until its section 1 is done.
- Keep the Mac code and packaging working as far as you can tell: do not
  delete them, and keep rule 7 above.

## When is a step done
A step (see the design document's "Coding steps") is done only when:
1. its code has tests, and `dotnet test` passes locally and on GitHub (CI is green);
2. a separate review session (without the writer's context) has checked it for
   bugs and readability, and its findings are fixed or written down;
3. a short report is added in `docs/steps/` (what was built, where, why, what
   is not done, what to try in the app).
4. what a user can notice is written at the top of `docs/wiki/8-app/whats-new.md`,
   under the new version number: the app shows it before an update.

## Communicating with the owner
He is not a developer. Offer 4 options with plain advantages and disadvantages
for any choice that is his to make. Label claims as established, contested or
inferred.
