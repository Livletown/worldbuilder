# 2.1 Format and versions

**What it does.** JSON writer and reader, validation with precise error messages, the format version number and the chain of migrations, and the unknown-field keeper.

**What it may use / must not do.** May use: set 1. Does not touch the disk (that is 2.2).

**Why it is built this way.** The version rules (major.minor, migrations, keeping fields it does not understand) let friends on different app versions share maps without losing data.

**Where to start reading.** `MapJsonReader.cs` (file to map), `MapJsonWriter.cs` (map to file), `MapValidator.cs` (does the map make sense), `MigrationChain.cs` + `KnownMigrations.cs` (upgrading old files), `BackgroundJson.cs` (the optional "background" field, format 1.1), `AttributesJson.cs` and `ProvinceValuesJson.cs` (the attributes the user created and each province's values, format 1.2, step 7; attributes of a kind made by a newer app are kept unchanged), `AttributesJsonGroups.cs` (group families, format 1.3, step 7 part B), `MapValidatorAttributes.cs` (unique attribute, choice, level and group IDs), `FeaturesJson.cs` and `MapValidatorFeatures.cs` (rivers and cities, format 1.4, step 7b), `CustomStylesJson.cs` (the map's custom border styles, format 1.6, step 6c), `RecipeJson.cs` (a recipe, written the same for borders and rivers), `HistoryJson.cs` (writing) and `HistoryJsonRead.cs` (reading) for the history dates and each province's dated values (format 1.5, step 9). Format 1.7 (step 10c): cities may have `values` and `history`, read with the provinces' values (`FeaturesJson.cs`); wrong city values are left out instead of refusing the file, because a 1.6 app keeps them without understanding them. The file layout itself is described in `docs/file-format.md`.
