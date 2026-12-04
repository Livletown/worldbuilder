# Tests

**What they do.** Automatic checks that run on every change, locally with
`dotnet test` and on GitHub for Windows and macOS.

**Layout.** Tests mirror the architecture tree: one test project per set,
created when that set gets its first code.
- `Architecture.Tests`: checks the tree itself (who may use whom, a README in
  every folder, namespaces matching folders). The rules table is
  `ArchitectureTree.cs`.
- `Presentation.Tests`: opens windows invisibly ("headless") and checks them.
- `Model.Tests`, `Storage.Tests`, `AppHost.Tests`: added in step 1 and later.

**Why.** Alban does not read the code while it is written; these checks are
how a broken rule or feature gets noticed.
