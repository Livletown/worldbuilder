# Worldbuilder

A desktop app for drawing fantasy province maps, in the style of Paradox
strategy games: draw rough borders quickly, let the app turn them into
natural-looking coasts, mountains and rivers, then give provinces owners and
attributes that change over time, and view them through map modes.

For Windows, and once in a while for Mac ([which version, and
why](docs/mac-later.md)). Maps stay on your computer, one file each, and
can be shared with friends.

![The main window](docs/wiki/pictures/window.jpg)

**Every feature is explained in the [wiki](docs/wiki/README.md)**, which is also
in the app (Help > Wiki). The file format is described in
[docs/file-format.md](docs/file-format.md); sample files are in
[samples/](samples/).

## Downloading
See the [Releases](https://github.com/Livletown/worldbuilder/releases) page and
the [install guide](docs/INSTALL.md).

## How the code is organised
The code is a tree of sets and subsets; each folder explains itself in its
README.md.

```
src/
  1-Model/            1  What a map is (pure C#, uses nothing else)
    1.1-Geometry        shapes: points, shared borders, provinces
    1.2-TerrainStyles   rough line -> natural border
    1.3-Attributes      cultures, religions, realms, map-mode colours
    1.4-Time            free-form dates, history of changes
    1.5-MapDocument     the open map; the only way to change it (commands, undo)
    1.6-Splitting       split one province into many (step 10d)
    1.7-Islands         island generator (step 13)
  2-Storage/          2  How a map is kept (uses 1)
    2.1-FormatAndVersions  map <-> JSON text, versions, migrations
    2.2-FilesAndSaving     safe saving, autosave, crash recovery
  3-Presentation/     3  How a map is seen and edited (uses 1, never 2)
    3.1-Rendering       drawing the map, zoom, picking
    3.2-EditingTools    pen, selection, split/merge
    3.3-Interface       windows and panels
    3.4-Export          SVG and PNG
    3.5-ObjectLists     the list used for characters, states, groups...
    3.6-Music           the ambient music player's rules
    3.7-Look            colours, icons and themes
    3.8-Wiki            reads the pages of docs/wiki
  4-AppHost/          4  Runs everything (uses 1, 2, 3)
    4.1-StartupAndWiring  program start, connects screens to storage
    4.2-OsServices        file dialogs, folders
    4.3-Settings          preferences
    4.4-Updates           new versions of the app, from GitHub
tests/                automatic checks (architecture rules, windows)
packaging/            installers for Windows and macOS (macOS once in a while)
music/                the ambient music, with its credits and licence
docs/                 the wiki, install guide, release steps, step reports
```

## Building it yourself
1. Install the .NET SDK version written in `global.json` (from https://dot.net).
2. In a terminal at the top of this folder:
   - `dotnet build` compiles everything;
   - `dotnet test` runs all automatic checks;
   - `dotnet run --project src/4-AppHost` starts the app.

Rules for anyone (human or AI) changing the code: [CLAUDE.md](CLAUDE.md).

## Licence
GPL-3.0-or-later (see [LICENSE](LICENSE)). Maps you make with the app are yours.
The music in `music/` is by several composers, under their own licences (CC BY 4.0
or CC0): see [music/README.md](music/README.md). The fonts in
`packaging/fonts/` are under the SIL Open Font License. Libraries: [docs/THIRD-PARTY-NOTICES.md](docs/THIRD-PARTY-NOTICES.md).
