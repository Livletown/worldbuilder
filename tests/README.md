# Tests

**What they do.** Automatic checks that run on every change, locally with
`dotnet test` and on GitHub for Windows (the Mac is paused: `docs/mac-later.md`).

**Layout.** Tests mirror the architecture tree: one test project per set,
created when that set gets its first code.
- `Architecture.Tests`: checks the tree itself (who may use whom, a README in
  every folder, namespaces matching folders). The rules table is
  `ArchitectureTree.cs`.
- `Presentation.Tests`: opens windows invisibly ("headless") and checks them.
- `Model.Tests`: the map's building blocks (IDs, points, borders, the document).
- `Storage.Tests`: reading, writing, checking, upgrading and safely saving map
  files. Every sample map in `samples/` is opened and re-saved here.
  `TestFiles/` holds special files, such as one from a "future" version.
- `AppHost.Tests`: the music settings file, and the music files with the
  native library that reads them.

**Why.** The project owner does not read the code while it is written; these checks are
how a broken rule or feature gets noticed.
