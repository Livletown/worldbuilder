# Style fitting tool (step 6b, part B)

**What it does.** Fits the settings of each terrain style (version 2) to real borders, then draws a gallery so a person can judge the result by eye. It is a console program, run by hand; CI only builds it so it keeps compiling. Commands, run from the repository root after `dotnet build -c Release tools/StyleFitting`:
- `dotnet tools/StyleFitting/bin/Release/net10.0/StyleFitting.dll fit <style> [evaluations]` prints fitted settings, ready to paste into `src/1-Model/1.2-TerrainStyles/FittedStyles.cs`.
- `... compare <style>` prints the real, version 1 and current version 2 statistics side by side.
- `... gallery <output.html>` writes the gallery page (real windows mixed with generated ones).

**Method (simulated moments).** Each real window has a real line and the rough guide a person would draw for it. For each window, the style draws its own line from the same guide, and both are measured with the same 11 unitless "moments": length measured with 6 rulers (detail at each scale), mean turning angle, share of sharp turns, and how far the line strays from its guide (median, 90%, maximum). The fit chooses the settings whose average moments are closest to the real averages, each difference divided by the real spread. Nelder–Mead searches the settings, with fixed seeds (common random numbers) so the search is not fooled by luck. Reference: McFadden (1989), "A method of simulated moments for estimation of discrete response models", Econometrica 57(5).

**How the committed numbers were made.** Each style was fitted twice (step 6b): first with the 11 moments of 12-piece guides only (200 evaluations, from the plan's first guesses), then with all three coarsenesses (150 evaluations), warm-started from the first fit with CoarseAmount 0.3 (and CoarseInletGain 0.2 for coasts). `fit` always warm-starts from the settings in FittedStyles.cs, so a refit pulls towards the current values.

**What it must not do.** It must never change a released style version: fitted values go into a new version in `FittedStyles.cs`. It is not part of the app.

**Data** (`tests/Model.Tests/TerrainStyleTests/References/real-borders.json`, rebuilt by `Data/extract_real_borders.py`):
- GSHHG full-resolution shorelines, WDBII rivers and borders (Wessel and Smith), from the Python package basemap-data-hires 2.0.0, LGPL-3.0-or-later. Fjords: Norway, Baffin Island, Vancouver Island. Rocky coast: Brittany. Mountain borders: Pyrenees, Alps, Andes. Rivers: Mississippi, Juruá/Purus, Danube.
- Historical borders of 1783 ("historical-basemaps", A. Ourednik, GPL-3.0): Holy Roman Empire. Coarse: drawn for world maps, so fine detail is missing.
- Natural Earth 1:10m admin-1 lines (public domain): German states, as a modern stand-in with finer detail.

**Known limits.** Rivers and political borders are only measured down to 1/64 of a window: the data has no finer detail. Statistics say nothing about taste; the gallery is the final check.
