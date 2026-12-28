# 4.1 Startup and wiring

**What it does.** Starts the app (Program.Main) and, from step 1 on, connects the interface to storage.

**What it may use / must not do.** May use: sets 1 to 3, and 4.2, 4.3 and 4.4.

**Why it is built this way.** Wiring in one place keeps the other sets independent of each other.

Program.cs starts Avalonia with the App from 3.3, giving it a `MapFilesConnector` (step 6): the window's `IMapFiles` (3.3) carried out by `MapFileStore` and `AutosaveStore` (2.2). A map file given on the command line is opened at start.

Step 11: `MapExportConnector` carries out the window's `IMapExport` (3.3): it turns the Export window's choices into `ExportSettings`, has subset 3.4 make the SVG or PNG bytes, and writes them with `SafeFileWriter` (2.2).
