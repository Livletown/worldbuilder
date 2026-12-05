# 2.3 Old file upgrades

**What it does.** Holds every piece of code that exists ONLY to open map files made by older app versions: the migrations, each upgrading a file of one older major format version to the next (1.x to 2.0, 2.x to 3.0...). Today it is empty, because every format so far is 1.x and needs no upgrade.

**What it may use / must not do.** May use: set 1 and 2.1 (a migration is a `FormatMigration`, defined in 2.1). Nothing else in the app uses it except the app host (4.1, `MapFilesConnector.OpenAsync`), which hands its chain to the file reader.

**Why it is built this way.** The project owner's rule (step 12): code for old versions must be separate, so someone can remove it for a lighter app. To remove it: delete this folder, its line in `tests/Architecture.Tests/ArchitectureTree.cs`, and in `src/4-AppHost/4.1-StartupAndWiring/MapFilesConnector.cs` replace `KnownMigrations.Chain()` with `null` and remove its `using` line. The app then still opens files of its own major version, and refuses older majors with a clear message.

**Rules.** Never edit or remove a migration once released. Each migration has a test with a stored file of the old version (`tests/Storage.Tests/TestFiles/old-versions/`). Whether a removed or changed feature's old data is converted (a migration here) or kept in the file but ignored is the owner's choice, each time (CLAUDE.md).
