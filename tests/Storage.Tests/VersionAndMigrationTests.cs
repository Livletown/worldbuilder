// VersionAndMigrationTests.cs
//
// WHAT: checks the version rules of the design document, section 5:
//   - a file of a newer MAJOR version is refused with a message naming it;
//   - a file of an older major version is upgraded step by step (tested with
//     pretend migrations, since 1.0 is the first real format);
//   - a file without the right marker or version is refused.

using System.Collections.Generic;
using System.Text.Json.Nodes;

using Worldbuilder.Storage.FormatAndVersions;
using Worldbuilder.Storage.OldFileUpgrades;
using Xunit;

using Map = Worldbuilder.Model.MapDocument.MapDocument;

namespace Worldbuilder.Storage.Tests;

public sealed class VersionAndMigrationTests
{
    // A pretend migration that records its passage in a map-level field, so
    // the test can check which migrations ran and in which order.
    private sealed class RecordingMigration : FormatMigration
    {
        private readonly int fromMajor;

        public RecordingMigration(int fromMajor)
        {
            this.fromMajor = fromMajor;
        }

        public override int FromMajor
        {
            get { return fromMajor; }
        }

        public override string Description
        {
            get { return "Test step from " + fromMajor; }
        }

        public override void Upgrade(JsonObject root)
        {
            string before = root["history"]?.GetValue<string>() ?? "";
            root["history"] = before + "[" + fromMajor + "->" + (fromMajor + 1) + "]";
        }
    }

    [Theory]
    [InlineData("1.0", 1, 0)]
    [InlineData("2.13", 2, 13)]
    public void Valid_versions_are_read(string text, int major, int minor)
    {
        Assert.True(FormatVersion.TryParse(text, out FormatVersion version));
        Assert.Equal(new FormatVersion(major, minor), version);
    }

    [Theory]
    [InlineData("1")]
    [InlineData("1.0.0")]
    [InlineData("-1.0")]
    [InlineData("one.zero")]
    [InlineData(" 1.0")]
    [InlineData("")]
    public void Invalid_versions_are_refused(string text)
    {
        Assert.False(FormatVersion.TryParse(text, out _));
    }

    [Fact]
    public void A_newer_major_version_is_refused_with_a_clear_message()
    {
        string text = MinimalFiles.Triangle.Replace("\"formatVersion\": \"1.0\"", "\"formatVersion\": \"2.0\"");
        MapFileException error = Assert.Throws<MapFileException>(() => MapJsonReader.Read(text));
        Assert.Contains("newer version of the app", error.Problems[0]);
        Assert.Contains("format 2.x", error.Problems[0]);
    }

    [Fact]
    public void A_newer_minor_version_is_accepted()
    {
        string text = MinimalFiles.Triangle.Replace("\"formatVersion\": \"1.0\"", "\"formatVersion\": \"1.18\"");
        Map map = MapJsonReader.Read(text);
        Assert.Single(map.Provinces);
    }

    [Fact]
    public void A_file_of_another_app_is_refused()
    {
        string text = MinimalFiles.Triangle.Replace("worldbuilder-map", "some-other-app");
        MapFileException error = Assert.Throws<MapFileException>(() => MapJsonReader.Read(text));
        Assert.Contains("not a map file", error.Problems[0]);
    }

    [Fact]
    public void A_bad_version_text_is_refused()
    {
        string text = MinimalFiles.Triangle.Replace("\"formatVersion\": \"1.0\"", "\"formatVersion\": \"v1\"");
        Assert.Throws<MapFileException>(() => MapJsonReader.Read(text));
    }

    [Fact]
    public void Old_files_are_upgraded_one_major_version_at_a_time()
    {
        // Pretend the app reads format 3: a 1.x file must go 1 -> 2 -> 3.
        // The migrations are given out of order on purpose.
        MigrationChain chain = new MigrationChain(3, new List<FormatMigration> { new RecordingMigration(2), new RecordingMigration(1) });
        Map map = MapJsonReader.Read(MinimalFiles.Triangle, chain);

        Assert.True(map.Extras.TryGet("history", out string history));
        Assert.Equal("\"[1->2][2->3]\"", history);
    }

    [Fact]
    public void The_chain_writes_the_new_version_into_the_file()
    {
        MigrationChain chain = new MigrationChain(2, new List<FormatMigration> { new RecordingMigration(1) });
        JsonObject root = new JsonObject { ["formatVersion"] = "1.4" };
        FormatVersion result = chain.Upgrade(root, new FormatVersion(1, 4));
        Assert.Equal(new FormatVersion(2, 0), result);
        Assert.Equal("2.0", root["formatVersion"]!.GetValue<string>());
    }

    [Fact]
    public void A_missing_migration_is_reported()
    {
        MigrationChain chain = new MigrationChain(3, new List<FormatMigration> { new RecordingMigration(1) });
        MapFileException error = Assert.Throws<MapFileException>(() => MapJsonReader.Read(MinimalFiles.Triangle, chain));
        Assert.Contains("no migration from major version 2", error.Problems[0]);
    }

    [Fact]
    public void The_real_app_has_no_migrations_yet_and_writes_format_1_23()
    {
        Assert.Equal(new FormatVersion(1, 23), FormatVersion.Current);
        Assert.Empty(KnownMigrations.All());
    }
}
