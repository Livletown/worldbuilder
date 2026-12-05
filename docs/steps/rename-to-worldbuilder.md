# Rename report: FantasyMap becomes Worldbuilder in the code (5 December 2026)

The app has been called "Worldbuilder" since step 1, but the code still used
its working title "FantasyMap" for project files, namespaces and test
projects. The project owner asked to remove those mentions once step 10 was
done. App version stays 0.8.0. No file format change.

## What changed
1. **Projects and solution**: `FantasyMap.slnx` is now `Worldbuilder.slnx`;
   each `FantasyMap.<Set>.csproj` (4 in `src/`, 4 in `tests/`) is now
   `Worldbuilder.<Set>.csproj`; the assemblies are `Worldbuilder.Model`,
   `Worldbuilder.Storage`, `Worldbuilder.Presentation` (the program itself
   was already called `Worldbuilder`).
2. **Namespaces**: every `FantasyMap.…` namespace and `using` is now
   `Worldbuilder.…` (for example `Worldbuilder.Model.Geometry`), including
   the XAML files, `ArchitectureTree.cs`, `LayerRulesTests.cs` and the
   StyleFitting tool.
3. **Build scripts and docs**: the release workflow, the Windows and macOS
   packaging scripts and `CLAUDE.md` now name the new project files, and
   the 1.5 README uses the new namespace in its example. The lock files
   were made again with `dotnet restore --force-evaluate` (only the
   project names changed).

The change was made by a plain search and replace of `FantasyMap` with
`Worldbuilder`, then a build and the whole test suite.

## What deliberately still says "Fantasy Map"
- `packaging/windows/Worldbuilder.iss`, section `[InstallDelete]`: it
  removes the program `FantasyMap.exe` and its "Fantasy Map" shortcuts left
  by version 0.0.1. Renaming these lines would break that clean-up.
- Older step reports (`step-00.md`, `step-01.md`): they describe what was
  true at the time, so they keep the old name.
- The words "fantasy province maps" in the README and the design
  document's title describe the kind of map, not the old name.

## Why this is safe for users (established by checking the code)
- Map files: the file marker is `worldbuilder-map`; nothing in the file
  format stores a C# type or namespace name, so every saved map still opens.
- Installed app: the Windows installer's AppId (the identity code
  Windows uses to recognise the app) is a fixed number (`3f82c4d8-…`),
  and the Mac bundle id was already `io.github.livletown.worldbuilder`.
  Neither changed, so an update replaces the installed app as before.
- Settings and autosave folders are named "Worldbuilder" already.

## Independent review
A separate review session found no bugs; its wording remarks on this report
were applied.

## Not done
- A Mac that had version 0.0.1 still keeps the old "Fantasy Map" app in
  Applications; it can be deleted by hand (see `step-01.md`).

## What to try in the app
Nothing should look different. Open a map saved with an earlier version: it
should open as before.
