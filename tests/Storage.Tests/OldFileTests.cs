// OldFileTests.cs
//
// WHAT: the promise "a newer app always opens files made by older apps"
// (the project owner's rule, 5 December 2026), checked on stored files.
// TestFiles/old-versions holds one file for every format version ever
// released, in the exact format of that version (rebuilt from the sample
// map, each with the features its version had). Each must open in this app
// with its content intact, also after being saved again.
//
// RULES FOR LATER VERSIONS (also in CLAUDE.md and docs/file-format.md):
//   - never change or delete a file in TestFiles/old-versions;
//   - when the format version is raised, add its file and its line in
//     ReleasedVersions below (a test fails otherwise);
//   - when a feature is removed or changed, the project owner chooses, each
//     time: CONVERT its old data to the new feature (a migration, in subset
//     2.3), or KEEP it in the file but ignore it in the app. Both ways are
//     shown by the last two tests.

using System.Collections.Generic;
using System.IO;
using System.Text.Json.Nodes;

using Worldbuilder.Storage.FormatAndVersions;
using Xunit;

using Map = Worldbuilder.Model.MapDocument.MapDocument;

namespace Worldbuilder.Storage.Tests;

public sealed class OldFileTests
{
    // Every format version ever released, oldest first. Add each new one.
    private static readonly string[] ReleasedVersions = { "1.0", "1.1", "1.2", "1.3", "1.4", "1.5", "1.6", "1.7", "1.8", "1.9", "1.10", "1.11", "1.12", "1.13", "1.14", "1.15", "1.16", "1.17", "1.18", "1.19", "1.20", "1.21", "1.22", "1.23", "1.24", "1.25", "1.26", "1.27", "1.28", "1.29", "1.30", "1.31", "1.32", "1.33", "1.34", "1.35", "1.36", "1.37", "1.38", "1.39", "1.40", "1.41", "1.42", "1.43" };

    /// <summary>The released versions, as test cases (xUnit's MemberData needs a public list).</summary>
    /// <returns>One case per version, such as "1.4".</returns>
    public static IEnumerable<object[]> Versions()
    {
        foreach (string version in ReleasedVersions)
        {
            yield return new object[] { version };
        }
    }

    // The main promise: every old file opens, with everything its version could hold.
    [Theory]
    [MemberData(nameof(Versions))]
    public void A_file_of_every_released_version_opens_with_its_content(string version)
    {
        CheckContent(MapJsonReader.Read(ReadOldFile(version)), Parse(version));
    }

    // Saving an old file again (in today's version) loses nothing.
    [Theory]
    [MemberData(nameof(Versions))]
    public void An_old_file_saved_again_keeps_its_content(string version)
    {
        string saved = MapJsonWriter.Write(MapJsonReader.Read(ReadOldFile(version)));
        Assert.Contains("\"formatVersion\": \"" + FormatVersion.Current + "\"", saved);
        CheckContent(MapJsonReader.Read(saved), Parse(version));
    }

    // Raising the version without adding its stored file fails here, and so
    // does deleting a stored file.
    [Fact]
    public void Every_released_version_has_its_stored_file()
    {
        Assert.Contains(FormatVersion.Current.ToString(), ReleasedVersions);
        foreach (string version in ReleasedVersions)
        {
            Assert.True(File.Exists(OldFilePath(version)), "Missing TestFiles/old-versions/format-" + version + ".map.json");
        }
    }

    // How a changed feature is CONVERTED. Pretend that 1.x files called
    // cities "towns" and that format 2 calls them "cities": the migration
    // converts the old data, so the old file opens with its cities.
    private sealed class TownsToCitiesMigration : FormatMigration
    {
        public override int FromMajor
        {
            get { return 1; }
        }

        public override string Description
        {
            get { return "Pretend: the old \"towns\" became \"cities\"."; }
        }

        public override void Upgrade(JsonObject root)
        {
            // A file without towns has nothing to convert: writing
            // "cities": null would make the file invalid.
            JsonNode? towns = root["towns"];
            if (towns == null)
            {
                return;
            }

            root.Remove("towns");
            root["cities"] = towns;
        }
    }

    [Fact]
    public void Data_of_a_changed_feature_can_be_converted_by_a_migration()
    {
        JsonObject root = JsonNode.Parse(ReadOldFile("1.7"))!.AsObject();
        JsonNode? cities = root["cities"];
        root.Remove("cities");
        root["towns"] = cities;

        MigrationChain chain = new MigrationChain(2, new List<FormatMigration> { new TownsToCitiesMigration() });
        Map map = MapJsonReader.Read(root.ToJsonString(), chain);
        Assert.Equal(2, map.Features.Cities.Count);
    }

    [Fact]
    public void Data_of_a_feature_the_app_no_longer_knows_is_kept_in_the_file_but_not_used()
    {
        // The other choice: the data stays in the file, the app ignores it
        // (not drawn, not editable). A field the app does not know is kept
        // unchanged when saving.
        JsonObject root = JsonNode.Parse(ReadOldFile("1.7"))!.AsObject();
        root["oldFeature"] = new JsonArray(1, 2, 3);
        Map map = MapJsonReader.Read(root.ToJsonString());
        Assert.Contains("\"oldFeature\": [1,2,3]", MapJsonWriter.Write(map));
    }

    // What each version's file holds (all files come from the same sample
    // map, so the numbers are the same; only features appear over versions).
    private static void CheckContent(Map map, FormatVersion version)
    {
        Assert.Equal(7, map.Points.Count);
        Assert.Equal(8, map.Borders.Count);
        Assert.Equal(2, map.Recipes.Count);
        Assert.Equal(2, map.Provinces.Count);
        Assert.Equal(AtLeast(version, 1), map.Background != null);
        Assert.Equal(AtLeast(version, 2), map.Attributes.Find("at-culture") != null);
        Assert.Equal(AtLeast(version, 2), map.Attributes.ValueOf("at-population", "pv-westmarch")?.Number == 12000);
        Assert.Equal(AtLeast(version, 3), map.Attributes.ValueOf("at-geography", "pv-westmarch")?.ChoiceId == "gr-lakeland");
        Assert.Equal(AtLeast(version, 4) ? 1 : 0, map.Features.Rivers.Count);
        Assert.Equal(AtLeast(version, 4) ? 2 : 0, map.Features.Cities.Count);
        Assert.Equal(AtLeast(version, 5) ? 3 : 0, map.Time.Timeline.Dates.Count);
        Assert.Equal(AtLeast(version, 5), map.Time.StateAt("dt-1066").ValueOf("at-population", "pv-westmarch")?.Number == 15000);
        Assert.Equal(AtLeast(version, 6), map.Features.CustomStyles.Count > 0);
        Assert.Equal(AtLeast(version, 7), map.Attributes.ValueOf("at-population", "ct-westhold") != null);
        Assert.Equal(AtLeast(version, 8) ? 1 : 0, map.OtherBackgrounds.Count);
        Model.Attributes.ProvinceGroup lakeland = map.Attributes.Find("at-geography")?.FindGroup("gr-lakeland")!;
        Assert.Equal(AtLeast(version, 9), AtLeast(version, 3) && lakeland.Favourite);
        Assert.Equal(AtLeast(version, 9) ? 3 : 0, AtLeast(version, 3) ? lakeland.LastUsed : 0);
        Assert.Equal(AtLeast(version, 10), map.Look.ShowNames && map.Look.Borders == Model.Labels.BorderDisplay.ValuesOnly);
        Assert.Equal(AtLeast(version, 10) ? "Palatino Linotype" : "Georgia", map.Look.FontFamily);
        // 1.11: a starred choice, an overlapping family (Lakeland also in a
        // second realm, which is hidden, and mainly in it from 1204), tags,
        // a hidden attribute.
        Assert.Equal(AtLeast(version, 11), AtLeast(version, 2) && map.Attributes.Find("at-culture")!.FindChoice("ch-westron")!.Favourite);
        Assert.Equal(AtLeast(version, 11), AtLeast(version, 3) && map.Attributes.Find("at-geography")!.GroupsMayOverlap);
        Assert.Equal(AtLeast(version, 11) ? 1 : 0, AtLeast(version, 3) ? lakeland.OtherParentIds.Count : 0);
        Assert.Equal(AtLeast(version, 11) ? 1 : 0, AtLeast(version, 3) ? lakeland.ParentChanges.Count : 0);
        Assert.Equal(AtLeast(version, 11), AtLeast(version, 2) && map.Attributes.Find("at-notes")!.Hidden);
        Assert.Equal(AtLeast(version, 11) ? 1 : 0, AtLeast(version, 2) ? map.Attributes.Find("at-notes")!.Tags.Count : 0);
        // 1.12: states (the duchy of Westmarch, a vassal of the High Kingdom,
        // becomes a substate in 1066 and independent in 1204).
        Model.Attributes.AttributeDefinition? states = map.Attributes.Find("at-states");
        Assert.Equal(AtLeast(version, 12), states != null && states.States.Count == 3 && states.LinkKinds.Count == 2);
        Assert.Equal(AtLeast(version, 12), map.Attributes.ValueOf("at-states", "pv-westmarch")?.ChoiceId == "st-westmarch");
        Assert.Equal(AtLeast(version, 12) ? "st-high-kingdom" : null,
            map.Time.StateAt("dt-1066").Find("at-states")?.FindState("st-westmarch")?.UpperId);
        Assert.Equal(AtLeast(version, 12) ? "lk-substate" : null,
            map.Time.StateAt("dt-1066").Find("at-states")?.FindState("st-westmarch")?.KindId);
        Assert.True(!AtLeast(version, 12) || map.Time.StateAt("dt-1204").Find("at-states")!.FindState("st-westmarch")!.UpperId == null);
        // 1.13: characters and marriages (Aldric and Matilda's family).
        Model.Characters.CharacterBook people = map.Characters;
        Assert.Equal(AtLeast(version, 13) ? 5 : 0, people.Characters.Count);
        Assert.Equal(AtLeast(version, 13) ? 2 : 0, people.Marriages.Count);
        Assert.Equal(AtLeast(version, 13) ? "c. 1010" : null, people.Find("ch-aldric")?.Birth.Shown);
        Assert.Equal(AtLeast(version, 13) ? "ch-matilda" : null, people.Find("ch-edwin")?.MotherId);
        Assert.Equal(AtLeast(version, 13), people.Find("ch-osric")?.OutOfWedlock == true);
        Assert.Equal(AtLeast(version, 13), people.Find("ch-wenna")?.AdoptiveParentIds.Count == 1);
        Assert.Equal(AtLeast(version, 13) ? "soon after" : null, people.FindMarriage("mg-edwin-first")?.Divorced.Shown);
        // 1.14: lineages (the Edwinings, a house of two lineages).
        Assert.Equal(AtLeast(version, 14) ? 3 : 0, people.Lineages.Count);
        Assert.Equal(AtLeast(version, 14) ? "ln-edwinings" : null, people.Find("ch-edwin")?.LineageId);
        Assert.Equal(AtLeast(version, 14) ? "ln-riverfolk" : null, people.FindLineage("ln-edwinings")?.SecondParentId);
        Assert.Equal(AtLeast(version, 14), people.FindLineage("ln-riverfolk")?.Rule == Model.Characters.LineageRule.Mother);
        // 1.15: functions of states (Aldric then Edwin rule Westmarch, a council of two).
        Assert.Equal(AtLeast(version, 15) ? 2 : 0, people.Functions.Count);
        Assert.Equal(AtLeast(version, 15) ? "fn-duke" : null, people.HeadOf("st-westmarch")?.Id);
        Assert.Equal(AtLeast(version, 15) ? 2 : 0, people.FindFunction("fn-council")?.Seats ?? 0);
        Assert.Equal(AtLeast(version, 15) ? "ch-edwin" : null, people.HoldersAt("fn-duke", 1066).Find(c => true)?.Id);
        Assert.Equal(AtLeast(version, 15) ? 3 : 0, people.Holdings.Count);
        // 1.16: character attributes (Aldric turns to the Sun Church in 1050; Edwin "the Builder" from 1070).
        Assert.Equal(AtLeast(version, 16) ? 4 : 0, people.CharacterAttributes.Count);
        Assert.Equal(AtLeast(version, 16) ? "cf-old-gods" : null, people.Find("ch-aldric")?.ValueAt("at-faith", 1040)?.ChoiceId);
        Assert.Equal(AtLeast(version, 16) ? "cf-sun" : null, people.Find("ch-aldric")?.ValueAt("at-faith", 1060)?.ChoiceId);
        Assert.Equal(AtLeast(version, 16) ? 40 : 0, people.Find("ch-aldric")?.ValueAt("at-prestige", 1060)?.Number ?? 0);
        Assert.Equal(AtLeast(version, 16) ? "the Builder" : null, people.Find("ch-edwin")?.ValueAt("at-epithet", 1070)?.Text);
        Assert.Null(people.Find("ch-edwin")?.ValueAt("at-epithet", 1069));
        Assert.Equal(AtLeast(version, 16), people.FindCharacterAttribute("at-epithet")?.Hidden == true);
        // 1.17: lists of names named by values (province and character attributes) and by a lineage.
        Assert.Equal(AtLeast(version, 17) ? "Westron names" : "", map.Attributes.Find("at-culture")?.FindChoice("ch-westron")?.NameList ?? "");
        Assert.Equal(AtLeast(version, 17) ? "Sun names" : "", people.FindCharacterAttribute("at-faith")?.FindChoice("cf-sun")?.NameList ?? "");
        Assert.Equal(AtLeast(version, 17) ? "River names" : "", people.FindLineage("ln-riverfolk")?.NameList ?? "");
        Assert.Equal("", people.FindLineage("ln-westmarch")?.NameList ?? "");
        // 1.18: state attributes (the High Kingdom is a monarchy; Westmarch elects its dukes from 1204).
        Assert.Equal(AtLeast(version, 18) ? 4 : 0, people.StateAttributes.Count);
        Assert.Equal(AtLeast(version, 18) ? 5 : 0, people.StateValues.Count);
        Assert.Equal(AtLeast(version, 18) ? "cs-monarchy" : null, people.StateValueAt("st-high-kingdom", "at-system", 1300)?.ChoiceId);
        Assert.Null(people.StateValueAt("st-westmarch", "at-system", 1203));
        Assert.Equal(AtLeast(version, 18) ? "cs-elective" : null, people.StateValueAt("st-westmarch", "at-system", 1204)?.ChoiceId);
        Assert.Equal(AtLeast(version, 18) ? 1200 : 0, people.StateValueAt("st-westmarch", "at-levy", 1100)?.Number ?? 0);
        Assert.Equal(AtLeast(version, 18), people.StateValueAt("st-estval", "at-serfdom", double.NegativeInfinity)?.Yes == true);
        Assert.Equal(AtLeast(version, 18), people.FindStateAttribute("at-motto")?.Hidden == true);
        // 1.19: relations (the High Kingdom and Westmarch allied from 1050; a war 1100 to 1110; the Northern League).
        Assert.Equal(AtLeast(version, 19) ? 2 : 0, people.RelationKinds.Count);
        Assert.Equal(AtLeast(version, 19) ? 3 : 0, people.Relations.Count);
        Assert.Equal(AtLeast(version, 19) ? 1 : 0, people.Leagues.Count);
        Assert.Equal(AtLeast(version, 19) ? 2 : 0, people.TiesAt("st-westmarch", 1105).Count);  // the pact and the war
        Assert.Equal(AtLeast(version, 19) ? 1 : 0, people.TiesAt("st-westmarch", 1110).Count);  // the war ended
        Assert.Equal(AtLeast(version, 19) ? 1 : 0, people.TiesAt("st-estval", 1030).FindAll(tie => tie.League != null).Count);
        Assert.Empty(people.TiesAt("st-estval", 1070).FindAll(tie => tie.League != null));  // left in 1060, back in 1080
        Assert.Equal(AtLeast(version, 19) ? 3 : 0, people.FindLeague("lg-north")?.Members.Count ?? 0);
        // 1.20: flags (Westmarch changes flag in 1204; a flag of a removed state is kept; an unknown field too).
        Assert.Equal(AtLeast(version, 20) ? 4 : 0, people.Flags.Count);
        Assert.Equal(AtLeast(version, 20) ? "flag-1a2b3c4d5e6f.svg" : null, people.FlagAt("st-westmarch", 1203)?.FileName);
        Assert.Equal(AtLeast(version, 20) ? "flag-0f9e8d7c6b5a.png" : null, people.FlagAt("st-westmarch", 1204)?.FileName);
        Assert.Equal(AtLeast(version, 20), people.FlagAt("st-westmarch", 1300)?.Extras.TryGet("fromNewerApp", out string _) == true);
        Assert.Equal(AtLeast(version, 20), people.FlagAt("st-removed-long-ago", double.NegativeInfinity) != null);
        // 1.21: the user's own order of map modes (a key of a mode that no longer exists is kept).
        Assert.Equal(AtLeast(version, 21) ? "at-states/rulers,provinces,at-gone-long-ago" : "", string.Join(",", map.Look.ModeOrder));
        // 1.22: the state panel is hidden and lists the political system and the faith.
        Assert.Equal(!AtLeast(version, 22), map.Look.ShowStatePanel);
        Assert.Equal(AtLeast(version, 22) ? new[] { "at-system", "at-faith" } : new string[0], map.Look.StatePanelAttributes);
        // 1.28: the names of the lowest substates are written, with the political system.
        Assert.Equal(AtLeast(version, 28), map.Look.Substates.Shown);
        Assert.Equal(AtLeast(version, 28) ? Model.Labels.SubstateDepth.Lowest : Model.Labels.SubstateDepth.NextLevel, map.Look.Substates.Depth);
        Assert.Equal(AtLeast(version, 28) ? new[] { "at-system" } : new string[0], map.Look.Substates.Attributes);
        // 1.29: Edwin has a portrait.
        Assert.Equal(AtLeast(version, 29) ? "portrait-1a2b3c4d5e6f.jpg" : null, people.Find("ch-edwin")?.PortraitFileName);
        // 1.30: tags of a person and a lineage; folders of the characters (one hidden inside another), one of a newer app's list.
        Assert.Equal(AtLeast(version, 30) ? new[] { "Builder", "crowned" } : new string[0], people.Find("ch-edwin")?.Tags ?? new string[0]);
        Assert.Equal(AtLeast(version, 30) ? new[] { "extinct" } : new string[0], people.FindLineage("ln-edwinings")?.Tags ?? new string[0]);
        Assert.Equal(AtLeast(version, 30) ? 3 : 0, map.Folders.Folders.Count);
        Assert.Equal(AtLeast(version, 30) ? "fd-dukes" : null, map.Folders.PlaceOf("ch-aldric"));
        Assert.Equal(AtLeast(version, 30) ? "fd-young" : null, map.Folders.PlaceOf("ch-edwin"));
        Assert.Equal(AtLeast(version, 30) ? "fd-dukes" : null, map.Folders.Find("fd-young")?.ParentId);
        Assert.Equal(AtLeast(version, 30), map.Folders.Find("fd-young")?.Hidden == true);
        Assert.Equal(AtLeast(version, 30), map.Folders.Find("fd-young")?.Extras.TryGet("fromNewerApp", out string _) == true);
        // 1.23: the background images are turned (a name that matches no image is ignored).
        Assert.Equal(AtLeast(version, 23) ? 12.5 : 0, map.Background?.AngleDegrees ?? 0);
        Assert.Equal(AtLeast(version, 23) ? -90 : 0, map.OtherBackgrounds.Count > 0 ? map.OtherBackgrounds[0].AngleDegrees : 0);
        // 1.24: the council's parliament view is two rows of square seats by faith (an unknown field kept).
        Model.Characters.ParliamentLook council = people.FindFunction("fn-council")?.Parliament ?? Model.Characters.ParliamentLook.Default;
        Assert.Equal(AtLeast(version, 24) ? "rows" : "hemicycle", council.Layout);
        Assert.Equal(AtLeast(version, 24) ? 2 : 0, council.Rows);
        Assert.Equal(AtLeast(version, 24) ? "square" : "round", council.SeatShape);
        Assert.Equal(AtLeast(version, 24) ? "value:at-faith" : "", council.ColourBy);
        Assert.Equal(AtLeast(version, 24) ? 1 : 0, council.Extras.Count);
        // 1.25: the history texts: one of a date (styled, with bullets and a newer field), the text
        // before the first date, and one of a date that no longer exists (kept).
        Model.Chronicle.HistoryNotes notes = map.Notes;
        Assert.Equal(AtLeast(version, 25) ? 3 : 0, notes.Count);
        Model.Chronicle.RichText crossing = notes.Find("dt-1066");
        Assert.Equal(AtLeast(version, 25) ? "The fleet crossed the strait.\n• Westhold burned\n    • The bishop fled" : "", crossing.Text);
        Assert.Equal(AtLeast(version, 25) ? Model.Chronicle.TextStyle.Bold : Model.Chronicle.TextStyle.None, crossing.StyleAt(4));
        Assert.Equal(AtLeast(version, 25) ? Model.Chronicle.TextStyle.Italic | Model.Chronicle.TextStyle.Underline : Model.Chronicle.TextStyle.None,
            crossing.StyleAt(16));
        Assert.Equal(AtLeast(version, 25) ? 1 : 0, crossing.Extras.Count);
        Assert.Equal(AtLeast(version, 25) ? "Before anything, the two kingdoms." : "", notes.Find(Model.Chronicle.HistoryNotes.BeforeFirstDate).Text);
        Assert.Equal(AtLeast(version, 25), !notes.Find("dt-deleted-long-ago").IsEmpty);
        // 1.26: the timeline: two periods (one on a second row), an event at a day and an event
        // over a span, and the rulers row of the High Kingdom.
        Model.Chronicle.TimelineBook timeline = map.TimelineBook;
        Assert.Equal(AtLeast(version, 26) ? 2 : 0, timeline.Periods.Count);
        Assert.Equal(AtLeast(version, 26) ? 2 : 0, timeline.Events.Count);
        Assert.Equal(AtLeast(version, 26) ? "st-high-kingdom" : null, timeline.RulersStateId);
        Assert.Equal(AtLeast(version, 26) ? 1 : 0, timeline.FindPeriod("tp-river-war")?.Row ?? 0);
        Assert.Equal(AtLeast(version, 26) ? 1 : 0, timeline.FindPeriod("tp-old-kingdoms")?.Extras.Count ?? 0);
        Assert.Equal(AtLeast(version, 26) ? "14/10/1066" : "", timeline.FindEvent("te-crossing")?.At.ToString() ?? "");
        Assert.Equal(AtLeast(version, 26), timeline.FindEvent("te-siege")?.IsSpan == true);
        // 1.27: the map was saved in view mode.
        Assert.Equal(AtLeast(version, 27), map.ViewMode);
        Assert.Equal(AtLeast(version, 16), people.Find("ch-edwin")?.ValueAt("at-crowned", double.NegativeInfinity)?.Yes == true);
        if (version.Major == 1 && version.Minor == 7)
        {
            Assert.Equal(9000, map.Time.StateAt("dt-1066").ValueOf("at-population", "ct-westhold")?.Number);
        }

        // 1.31: the Cartography layer: a mountain, a symbol of a newer app, a road and a text.
        Assert.Equal(AtLeast(version, 32) ? 6 : AtLeast(version, 31) ? 4 : 0, map.Cartography.Drawings.Count);
        Assert.Equal(AtLeast(version, 31), map.Cartography.Look.Shown && map.Cartography.Look.Coast == Model.Cartography.CoastChoice.Ripples);
        Assert.Equal(AtLeast(version, 31), map.Cartography.Find("dw-newer")?.Extras.Count == 1);

        // 1.32: a symbol showing the user's own picture, and a filled shape drawn with the pen.
        Assert.Equal(AtLeast(version, 32) ? new[] { "symbol-3f9a0c1d2e4b.png" } : new string[0], map.PictureFileNames().FindAll(name => name.StartsWith("symbol-", System.StringComparison.Ordinal)));
        Assert.Equal(AtLeast(version, 32), map.Cartography.Find("dw-lake") is Model.Cartography.DrawnLine { Filled: true, Colour: "blue" });

        // 1.33: how vassals look: a shade of their overlord's colour, and their overlord in their name.
        Model.Attributes.LinkKind? vassal = map.Attributes.Find("at-states")?.FindLinkKind("lk-vassal");
        Assert.Equal(AtLeast(version, 33), vassal?.Colouring == Model.Attributes.LinkColouring.UpperShade);
        Assert.Equal(AtLeast(version, 33), vassal?.NamedWithUpper == true);

        // 1.34: a title, a long name written by hand, and long names on the map. Before, the long name was the only one.
        Model.Attributes.PoliticalState? westmarch = map.Attributes.Find("at-states")?.FindState("st-westmarch");
        Assert.Equal(AtLeast(version, 12) ? "Duchy of Westmarch" : null, westmarch?.LongName);
        Assert.Equal(AtLeast(version, 34), westmarch?.Name == "Westmarch");
        Assert.Equal(AtLeast(version, 34), map.Attributes.Find("at-states")?.FindState("st-high-kingdom")?.LongName == "The High Kingdom of the North");
        Assert.Equal(AtLeast(version, 34), map.Look.StateNames is { Own: Model.Attributes.StateNameForm.Long, Overlord: Model.Attributes.StateNameForm.Long });

        // 1.35: Edwin has a nickname, written before the name of his dynasty.
        Model.Characters.Character? edwin = people.Find("ch-edwin");
        Assert.Equal(AtLeast(version, 35) ? "The Builder" : "", edwin?.Nickname ?? "");
        Assert.Equal(AtLeast(version, 38) ? "Edwin II “The Builder” Edwinings" : AtLeast(version, 35) ? "Edwin “The Builder” Edwinings" : AtLeast(version, 13) ? "Edwin" : null, edwin == null ? null : people.WholeNameOf(edwin));

        // 1.36: the duchy goes to the eldest man of the dynasty; the council has no law.
        Model.Characters.SuccessionLaw? law = people.FindFunction("fn-duke")?.Law;
        Assert.Equal(AtLeast(version, 36), law is { Rule: Model.Characters.SuccessionRule.EldestOfDynasty, Sexes: Model.Characters.SuccessionSexes.MenOnly, OutOfWedlock: true, Adopted: false, YoungestAge: 14 });
        Assert.Null(people.FindFunction("fn-council")?.Law);

        // 1.39: Matilda claims the duchy, with the law on her side; a claim by someone who is gone is kept.
        Assert.Equal(AtLeast(version, 39) ? 2 : 0, people.Claims.Count);
        Assert.Equal(AtLeast(version, 39), people.ClaimsOn("fn-duke") is [{ CharacterId: "ch-matilda", Start: 1066, End: 1075, IsLawful: true }]);

        // 1.37: the elections of the council of Westmarch, with a reform in 1150.
        Model.Elections.Society? society = map.Societies.Find("sy-westmarch");
        Assert.Equal(AtLeast(version, 37), society != null);
        if (society != null)
        {
            CheckSociety(society);

            // 1.40: a party has a long name and a short one. Before, its only name was the long one.
            Model.Elections.Party commons = society.FindParty("pa-commons")!;
            Assert.Equal(AtLeast(version, 40) ? ("Commons of Westmarch", "CW") : ("Commons", ""), (commons.Name, commons.ShortName));

            // It is an object of its own, with the parties it comes from, tags and notes; and each party has its own luck.
            Assert.Equal(AtLeast(version, 40) ? new[] { "pa-crown", "pa-gone" } : new string[0], commons.Replaces);
            Assert.Equal(AtLeast(version, 40) ? "towns / They met at the mill. / pa-elsewhere" : " /  / ", string.Join(",", commons.Tags) + " / " + commons.Notes + " / " + commons.LuckOf);
            Assert.Equal(AtLeast(version, 40) ? 2 : 1, society.Rules);

            CheckSenate(society.FindElection("el-senate"), AtLeast(version, 41), AtLeast(version, 42));

            // 1.43: from 1160 on, nobody prefers the Crown any more (a zero is written), and power wears faster.
            Model.Elections.Society later = Model.Elections.SettingsInTime.At(society, 1170);
            Assert.Equal(AtLeast(version, 43) ? 1 : 0, society.Dated.Count);
            Assert.Equal(AtLeast(version, 43) ? (0, 8, 7) : (0.5, 3, 2), (later.Leanings.Of("pa-crown|"), later.WearOfPower, later.FindTrait("tr-land")!.Moves.Of("|tv-owner|tv-tenant")));
        }

        // 1.38: Edwin is the second of his name (set by hand), and the council numbers its members too.
        Assert.Equal(AtLeast(version, 38) ? 2 : null, people.FindHolding("hd-edwin")?.RegnalNumber);
        Assert.Equal(AtLeast(version, 38) ? true : null, people.FindFunction("fn-council")?.NumbersNamesChoice);
    }

    // What format 1.41 brought: a senate renewed by thirds, then electors, then a drawing by lot.
    private static void CheckSenate(Model.Elections.OfficeElection? senate, bool isThere, bool isOnlyForOwners)
    {
        Assert.Equal(isThere, senate != null);
        if (senate != null)
        {
            Assert.Equal(new[] { Model.Elections.VotingSystem.RegionsFirst, Model.Elections.VotingSystem.Electors, Model.Elections.VotingSystem.ByLot }, new List<Model.Elections.ElectionLaw>(senate.Laws).ConvertAll(law => law.System));
            Assert.Equal((Model.Elections.SeatSharing.Chosen, 4, 3), (senate.Laws[0].Sharing, senate.Laws[0].SeatsOf.Of("tv-hills"), senate.Laws[0].Parts));
            Assert.Equal((2, 20, 1), (senate.Laws[1].SeatsForEach, senate.Laws[1].ElectorCount, senate.Laws[1].Parts));

            // 1.42: only owners can sit.
            Assert.Equal(isOnlyForOwners ? (1, 40) : (0, 0), (senate.Laws[0].WhoCanSit.Blocks.Count, senate.Laws[0].LikeThemselves));
        }
    }

    // What format 1.37 brought: the election simulator.
    private static void CheckSociety(Model.Elections.Society society)
    {
        Assert.Equal((1100, 1200, 2, 77), (society.Start, society.End, society.CycleYears, society.Seed));
        Assert.Equal(90, society.FindTrait("tr-land")!.Starts.Of("tv-plain|tv-tenant"));
        Assert.Equal(2, society.FindTrait("tr-land")!.Moves.Of("|tv-owner|tv-tenant"));
        Assert.Equal(1190, society.FindParty("pa-commons")!.Until);
        Assert.Equal(1.5, society.Leanings.Of("pa-commons|tv-tenant"));
        Assert.Equal(-3, society.Events[0].Strength);
        Model.Elections.OfficeElection council = society.Elections[0];
        Assert.Equal("fn-council", council.OfficeId);
        Assert.Equal(Model.Elections.VotingSystem.Proportional, council.LawAt(1149).System);
        Assert.Equal(Model.Elections.VotingSystem.DistrictsTwoRounds, council.LawAt(1150).System);
        Assert.Equal(2, council.LawAt(1150).WhoVotes.Blocks.Count);
        Assert.Equal(1, society.Extras.Count);

        // The same file always tells the same history.
        Assert.Equal(13, Model.ElectionRuns.ElectionRun.Of(society, TestContext.Current.CancellationToken).Elections[0].Outcomes.Count);
    }

    // True when the file's version is 1.minor or later (every 2.x file holds all 1.x features).
    private static bool AtLeast(FormatVersion version, int minor)
    {
        return version.Major > 1 || version.Minor >= minor;
    }

    private static FormatVersion Parse(string version)
    {
        Assert.True(FormatVersion.TryParse(version, out FormatVersion parsed));
        return parsed;
    }

    private static string OldFilePath(string version)
    {
        return Path.Combine(TestMaps.TestFilesFolder, "old-versions", "format-" + version + ".map.json");
    }

    private static string ReadOldFile(string version)
    {
        return File.ReadAllText(OldFilePath(version)).Replace("\r\n", "\n");
    }
}
