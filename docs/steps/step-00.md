# Step 0 report: project skeleton (4 December 2026)

## What was built
- The code tree from the design document as folders: 4 C# projects
  (`src/1-Model`, `src/2-Storage`, `src/3-Presentation`, `src/4-AppHost`), each
  split into numbered subset folders with a README.md explaining what the
  folder does, what it must not do, and why.
- A minimal app: opens a window titled "Fantasy Map" showing its version.
- Pinned versions: .NET SDK 10.0.115 (`global.json`), Avalonia 12.2.1 and the
  test libraries (`Directory.Packages.props`), all indirect packages
  (`packages.lock.json`), GitHub actions by commit, Inno Setup 6.7.1.
- Automatic checks (24 tests):
  - architecture tests: who may use whom, exactly four sets, no code outside
    a subset folder, a README in every folder, namespaces matching folders;
  - window tests run invisibly ("headless").
  - Every public item in `src/` must have a doc comment, or the build fails.
- GitHub: CI builds and tests on Windows and macOS for every change; the
  Release workflow builds a Windows installer, a Windows portable zip, and
  macOS apps for Apple Silicon and Intel.
- `CLAUDE.md`: the rules every future session follows.

## Why it was built this way
- One project per set lets the compiler itself refuse forbidden uses between
  sets (e.g. the interface can never touch files). Rules between folders
  inside a set are checked by tests instead.
- Lock files and exact versions are there so the project still builds
  identically in about 3 years.

## Independent review
A separate session reviewed the step and reported 15 findings, none blocking.
Fixed: the "is this in src/" build rule, three holes in the architecture
tests, the installer script's inputs, the macOS script's paths and cleanup,
the Inno Setup version pin, test robustness, missing comments, this report.
Accepted for now:
- The Intel Mac build is produced on an Apple Silicon machine and is never
  started by CI; a friend with an Intel Mac is the real test.
- The release tag check runs after the builds rather than before (only costs
  a few minutes if the tag is wrong).
- The macOS minimum version is left at 12; Microsoft officially supports
  .NET 10 only on macOS 15 and newer, older ones are untested.

## Not done yet
- No map, drawing or files yet (steps 1 to 6).
- App icon and the app's final name ("Fantasy Map" is a working title; the
  repository is called "worldbuilder").

## What to try
Download the release files from GitHub (see `docs/INSTALL.md`), install on
Windows and on a Mac, and check that a window opens showing "Version 0.0.1".
