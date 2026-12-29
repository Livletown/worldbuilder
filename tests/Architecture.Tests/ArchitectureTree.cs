// ArchitectureTree.cs
//
// WHAT: the architecture tree from the design document, written as data:
// every subset (folder) of the code, and which other subsets it may use.
//
// WHY: the design document says "a node may only use the nodes it is allowed
// to", but a rule nobody checks is soon broken. The tests in this project read
// this table and fail if the real code disagrees with it. To change the
// architecture, change this table ON PURPOSE (and the design document).
//
// Interpretation (inferred, written down so it can be revisited): when the
// document says a subset "may use 1.5" (the map document), it may also use the
// rest of set 1, because the map document is made of geometry, styles,
// attributes and time. Hence "AllOfModel" below.
//
// Naming rule: no subset namespace may be the beginning of another (for
// example "Time" and "Timeline"), because the checking library compares
// namespaces by their beginning and would mix the two up.

using System.Collections.Generic;
using System.Linq;

namespace Worldbuilder.Architecture.Tests;

/// <summary>One subset of the tree: its folder, its C# namespace, and what it may use.</summary>
/// <param name="Folder">Path of the folder under src/, for example "1-Model/1.1-Geometry".</param>
/// <param name="Namespace">The C# namespace of every file in that folder.</param>
/// <param name="MayUse">Namespaces of the other subsets this one is allowed to use.</param>
public sealed record Subset(string Folder, string Namespace, IReadOnlyList<string> MayUse);

/// <summary>The whole tree, as a list of subsets.</summary>
public static class ArchitectureTree
{
    // Namespaces of the subsets, named once so the table below stays readable.
#pragma warning disable CS1591 // the names explain themselves
    public const string Geometry = "Worldbuilder.Model.Geometry";
    public const string TerrainStyles = "Worldbuilder.Model.TerrainStyles";
    public const string Attributes = "Worldbuilder.Model.Attributes";
    public const string Time = "Worldbuilder.Model.Time";
    public const string MapDocument = "Worldbuilder.Model.MapDocument";
    public const string Splitting = "Worldbuilder.Model.Splitting";
    public const string Islands = "Worldbuilder.Model.Islands";
    public const string Labels = "Worldbuilder.Model.Labels";
    public const string Characters = "Worldbuilder.Model.Characters";
    public const string Generators = "Worldbuilder.Model.Generators";
    public const string Parliaments = "Worldbuilder.Model.Parliaments";
    public const string Chronicle = "Worldbuilder.Model.Chronicle";
    public const string ListFolders = "Worldbuilder.Model.ListFolders";
    public const string Cartography = "Worldbuilder.Model.Cartography";
    public const string InkDrawings = "Worldbuilder.Model.InkDrawings";
    public const string Examples = "Worldbuilder.Model.Examples";
    public const string SuccessionRisks = "Worldbuilder.Model.SuccessionRisks";
    public const string Elections = "Worldbuilder.Model.Elections";
    public const string ElectionRuns = "Worldbuilder.Model.ElectionRuns";
    public const string MapElections = "Worldbuilder.Model.MapElections";
    public const string MainLines = "Worldbuilder.Model.MainLines";
    public const string ThroneHistories = "Worldbuilder.Model.ThroneHistories";
    public const string HouseTrees = "Worldbuilder.Model.HouseTrees";
    public const string Relatives = "Worldbuilder.Model.Relatives";
    public const string FamilyLinks = "Worldbuilder.Model.FamilyLinks";
    public const string Conquests = "Worldbuilder.Model.Conquests";
    public const string HistoricalElections = "Worldbuilder.Model.HistoricalElections";
    public const string FormatAndVersions = "Worldbuilder.Storage.FormatAndVersions";
    public const string FilesAndSaving = "Worldbuilder.Storage.FilesAndSaving";
    public const string OldFileUpgrades = "Worldbuilder.Storage.OldFileUpgrades";
    public const string Rendering = "Worldbuilder.Presentation.Rendering";
    public const string EditingTools = "Worldbuilder.Presentation.EditingTools";
    public const string Interface = "Worldbuilder.Presentation.Interface";
    public const string Export = "Worldbuilder.Presentation.Export";
    public const string ObjectLists = "Worldbuilder.Presentation.ObjectLists";
    public const string Music = "Worldbuilder.Presentation.Music";
    public const string Look = "Worldbuilder.Presentation.Look";
    public const string Wiki = "Worldbuilder.Presentation.Wiki";
    public const string StartupAndWiring = "Worldbuilder.AppHost.StartupAndWiring";
    public const string OsServices = "Worldbuilder.AppHost.OsServices";
    public const string Settings = "Worldbuilder.AppHost.Settings";
    public const string Updates = "Worldbuilder.AppHost.Updates";
#pragma warning restore CS1591

    private static readonly string[] AllOfModel = { Geometry, TerrainStyles, Attributes, Time, MapDocument, Splitting, Islands, Labels, Characters, Generators, Parliaments, Chronicle, ListFolders, Cartography, InkDrawings, Examples, SuccessionRisks, Elections, ElectionRuns, MapElections, MainLines, ThroneHistories, HouseTrees, Relatives, HistoricalElections, FamilyLinks, Conquests };
    private static readonly string[] AllOfStorage = { FormatAndVersions, FilesAndSaving, OldFileUpgrades };
    private static readonly string[] AllOfPresentation = { Rendering, EditingTools, Interface, Export, ObjectLists, Music, Look, Wiki };

    /// <summary>Every subset of the tree, in tree order.</summary>
    public static readonly IReadOnlyList<Subset> Subsets = new List<Subset>
    {
        // 1 Model: uses nothing outside itself.
        new("1-Model/1.1-Geometry", Geometry, new string[0]),
        new("1-Model/1.2-TerrainStyles", TerrainStyles, new[] { Geometry }),
        // 1.3 uses 1.1 only for province IDs, new IDs (StableIds) and
        // ExtraFields (fields from newer app versions, kept unchanged): step 7.
        new("1-Model/1.3-Attributes", Attributes, new[] { Geometry }),
        // 1.4 uses 1.1 only for ExtraFields (fields of a date from newer app
        // versions, kept unchanged): step 9, like 1.3 in step 7.
        new("1-Model/1.4-Time", Time, new[] { Geometry, Attributes }),
        // 1.5 uses 1.8 only for MapLook (how names and borders look, saved with the map: format 1.10),
        // and 1.9 for the characters it keeps and changes through commands (format 1.13).
        // and 1.12 for the history texts it keeps and changes through commands (format 1.25),
        // and 1.13 for the folders of the lists (format 1.30),
        // and 1.14 for the drawings of the Cartography layer (format 1.31),
        // and 1.18 for the countries of the election simulator (format 1.37).
        new("1-Model/1.5-MapDocument", MapDocument, new[] { Geometry, TerrainStyles, Attributes, Time, Labels, Characters, Chronicle, ListFolders, Cartography, Elections }),
        // 1.6 (step 10d) splits a province; its command implements IMapCommand of 1.5.
        new("1-Model/1.6-Splitting", Splitting, new[] { Geometry, TerrainStyles, Attributes, Time, MapDocument }),
        // 1.7 (step 13) draws coasts with 1.5's DrawLineCommand and cuts
        // islands into provinces with 1.6's split planner and command.
        new("1-Model/1.7-Islands", Islands, new[] { Geometry, TerrainStyles, Attributes, Time, MapDocument, Splitting }),
        // 1.8 (names on the map, format 1.10) places region names; it only
        // needs positions and provinces (1.1) and colours (1.3), and 1.5 holds
        // its MapLook, so it must not use 1.5.
        new("1-Model/1.8-Labels", Labels, new[] { Geometry, Attributes }),
        // 1.9 (characters and marriages, format 1.13) needs only IDs and
        // ExtraFields from 1.1: people know nothing of provinces or the
        // history's dates (their dates are plain numbers), and 1.5 holds
        // them, so it must not use 1.5. Lineages (format 1.14) also take a
        // colour (MapColour) from 1.3; 1.3 must therefore never use 1.9.
        new("1-Model/1.9-Characters", Characters, new[] { Geometry, Attributes }),
        // 1.10 (name generator, format 1.17) picks names for people,
        // lineages, states and provinces from the user's lists: it reads a
        // category value's list (1.3) and a person's family and lineage
        // (1.9). It changes nothing, so it needs no 1.5; 1.3 and 1.9 must
        // never use it. The lineage generator (spec 5.2) also takes new IDs
        // for the people it makes from 1.1 (StableIds), and the library of
        // name lists keeps the user's folders of lists (1.13, 0.59.0).
        new("1-Model/1.10-Generators", Generators, new[] { Geometry, Attributes, Characters, ListFolders }),
        // 1.11 (parliament view, format 1.24) places the seats of a function
        // and colours them by its holders' lineages or values: it reads the
        // characters (1.9) and the colours of values (1.3), and ExtraFields
        // (1.1). It changes nothing, so it needs no 1.5; 1.3 and 1.9 must
        // never use it.
        new("1-Model/1.11-Parliaments", Parliaments, new[] { Geometry, Attributes, Characters }),
        // 1.12 (history texts, format 1.25) stores one text per date's ID,
        // with ExtraFields from 1.1: it needs neither the dates (1.4) nor
        // the map; 1.5 holds the texts, so it must not use 1.5. The
        // timeline (format 1.26) also takes colours (MapColour) from 1.3
        // and new IDs from 1.1 (StableIds); 1.3 must never use 1.12.
        new("1-Model/1.12-Chronicle", Chronicle, new[] { Geometry, Attributes }),
        // 1.13 (folders of the lists of objects, format 1.30) stores IDs and
        // names, with ExtraFields from 1.1. It knows nothing of the objects
        // in the lists; 1.5 holds the folders, so it must not use 1.5.
        new("1-Model/1.13-ListFolders", ListFolders, new[] { Geometry }),
        // 1.14 (drawings of the Cartography layer, format 1.31) stores
        // positions and IDs (1.1) and places symbols with repeatable random
        // numbers (1.2). 1.5 holds the drawings, so it must not use 1.5.
        new("1-Model/1.14-Cartography", Cartography, new[] { Geometry, TerrainStyles }),
        // 1.15 (how those drawings look) turns them into ink strokes; from
        // 1.5 it only reads the map's cities and rivers. It changes nothing.
        new("1-Model/1.15-InkDrawings", InkDrawings, new[] { Geometry, TerrainStyles, Cartography, MapDocument }),
        // 1.16 (the example world of File > Demo map) is made with the same
        // commands as the user's maps, so it uses all their subsets.
        new("1-Model/1.16-Examples", Examples, new[] { Geometry, Attributes, Time, MapDocument, Islands, Characters, Chronicle, Cartography, InkDrawings }),
        // 1.17 (foreign inheritances and succession crises, 0.85.0) judges the
        // lines of succession of 1.10 against the states at a date (1.3, 1.4).
        // It changes nothing, so it needs no 1.5.
        new("1-Model/1.17-SuccessionRisks", SuccessionRisks, new[] { Geometry, Attributes, Time, Characters, Generators }),
        // 1.18 (what is saved of the election simulator, format 1.37) uses IDs
        // and ExtraFields (1.1) and colours (1.3). 1.5 holds it, so it must not
        // use 1.5.
        new("1-Model/1.18-Elections", Elections, new[] { Geometry, Attributes }),
        // 1.19 (the simulation) reads 1.18 and takes its luck from the
        // repeatable random numbers of 1.10. It changes nothing, so it needs no 1.5.
        new("1-Model/1.19-ElectionRuns", ElectionRuns, new[] { Geometry, Attributes, Generators, Elections }),
        // 1.20 joins the simulator and the map: the holders of offices, the
        // timeline and the states' attributes made from an election, and people
        // made from the map's provinces.
        new("1-Model/1.20-MapElections", MapElections, new[] { Geometry, Attributes, Time, MapDocument, Characters, Generators, Parliaments, Chronicle, Elections, ElectionRuns }),
        // 1.21 (a line of heads and heirs) asks 1.10 who inherits; 1.22 (the rulers
        // of a throne) and 1.23 (a tree of houses) are made of such lines. They
        // change nothing: a command of 1.5 adds what they made.
        new("1-Model/1.21-MainLines", MainLines, new[] { Geometry, Attributes, Characters, Generators }),
        // 1.22 also asks the simulator (1.18, 1.19) for the votes that give a throne.
        new("1-Model/1.22-ThroneHistories", ThroneHistories, new[] { Geometry, Attributes, Characters, Generators, MainLines, Elections, ElectionRuns }),
        new("1-Model/1.23-HouseTrees", HouseTrees, new[] { Geometry, Attributes, Characters, Generators, MainLines }),
        // 1.24 (the family around a person) makes couples and children as 1.21 does.
        new("1-Model/1.24-Relatives", Relatives, new[] { Geometry, Attributes, Characters, Generators, MainLines }),
        // 1.25 (elections taken from history) makes countries of 1.18 and fits them to a
        // state with 1.20. It changes nothing: a command of 1.20 adds what it made.
        new("1-Model/1.25-HistoricalElections", HistoricalElections, new[] { Geometry, Attributes, Characters, Elections, MapElections }),
        // 1.26 (ways to link two people) makes the people missing as 1.21 and 1.24 do.
        new("1-Model/1.26-FamilyLinks", FamilyLinks, new[] { Geometry, Attributes, Characters, Generators, MainLines, Relatives }),
        // 1.27 (what changed hands between two dates) reads the provinces, their
        // states at each date and the wars. It changes nothing, so it needs no 1.5.
        new("1-Model/1.27-Conquests", Conquests, new[] { Geometry, Attributes, Time, Characters }),

        // 2 Storage: uses set 1.
        new("2-Storage/2.1-FormatAndVersions", FormatAndVersions, AllOfModel),
        new("2-Storage/2.2-FilesAndSaving", FilesAndSaving, AllOfModel.Append(FormatAndVersions).ToArray()),
        // 2.3 (step 12) holds ONLY the code for opening older file versions,
        // so it can be removed in one go; only the app host (4.1) uses it.
        new("2-Storage/2.3-OldFileUpgrades", OldFileUpgrades, AllOfModel.Append(FormatAndVersions).ToArray()),

        // 3 Presentation: uses set 1, NEVER set 2.
        new("3-Presentation/3.1-Rendering", Rendering, AllOfModel),
        new("3-Presentation/3.2-EditingTools", EditingTools, AllOfModel.Concat(new[] { Rendering, Look }).ToArray()),
        new("3-Presentation/3.3-Interface", Interface, AllOfModel.Concat(new[] { Rendering, EditingTools, ObjectLists, Music, Look, Wiki }).ToArray()),
        new("3-Presentation/3.4-Export", Export, AllOfModel.Append(Rendering).ToArray()),
        new("3-Presentation/3.5-ObjectLists", ObjectLists, AllOfModel.Append(Look).ToArray()),
        // 3.6 (music player) knows nothing of maps: it uses no other subset.
        new("3-Presentation/3.6-Music", Music, new string[0]),
        // 3.7 (colours, icons and themes of the interface) uses nothing of the
        // app, so that any window or control may use it.
        new("3-Presentation/3.7-Look", Look, new string[0]),
        // 3.8 (the pages of docs/wiki) only reads texts and pictures.
        new("3-Presentation/3.8-Wiki", Wiki, new string[0]),

        // 4 Application host: uses sets 1, 2, 3. Startup (4.1) wires everything,
        // so it may also use 4.2, 4.3 and 4.4; those three must not use 4.1.
        new("4-AppHost/4.1-StartupAndWiring", StartupAndWiring,
            AllOfModel.Concat(AllOfStorage).Concat(AllOfPresentation).Concat(new[] { OsServices, Settings, Updates }).ToArray()),
        new("4-AppHost/4.2-OsServices", OsServices,
            AllOfModel.Concat(AllOfStorage).Concat(AllOfPresentation).ToArray()),
        new("4-AppHost/4.3-Settings", Settings,
            AllOfModel.Concat(AllOfStorage).Concat(AllOfPresentation).ToArray()),
        // 4.4 (new versions of the app) answers the window's questions (3.3)
        // and knows nothing of maps.
        new("4-AppHost/4.4-Updates", Updates, new[] { Interface }),
    };
}
