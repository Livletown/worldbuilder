// UpdateTests.cs
//
// WHAT: tests of subset 4.4 without the internet: which version and file
// are picked from GitHub's list, that only the published file is accepted,
// and that the app and the installer agree on their names.
// The installer itself is tested by packaging/windows/test-update.ps1.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Worldbuilder.AppHost.OsServices;
using Worldbuilder.AppHost.Updates;
using Worldbuilder.Presentation.Interface;
using Xunit;

namespace Worldbuilder.AppHost.Tests;

/// <summary>Tests of finding, downloading and starting an update.</summary>
public sealed class UpdateTests : IDisposable
{
    private static readonly ThisCopy Installed = new ThisCopy(new Version(0, 96, 0), CopyKind.WindowsInstalled, "1");

    private readonly string folder = Path.Combine(Path.GetTempPath(), "worldbuilder-updates-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void The_newest_version_is_picked_by_number_and_not_by_place_in_the_list()
    {
        string list = List(Release("0.97.0"), Release("0.100.0"), Release("0.99.0"), Release("0.95.0"));
        Assert.Equal("0.100.0", ReleaseList.FindUpdate(list, Installed)!.Version);
    }

    [Fact]
    public void There_is_nothing_new_for_the_newest_version()
    {
        Assert.Null(ReleaseList.FindUpdate(List(Release("0.96.0"), Release("0.92.0")), Installed));
        Assert.Null(ReleaseList.FindUpdate("[]", Installed));
    }

    [Fact]
    public void Drafts_trials_and_versions_whose_files_are_not_built_yet_do_not_count()
    {
        string noFiles = "{ \"tag_name\": \"v0.99.0\", \"html_url\": \"" + ReleaseList.ProjectAddress + "releases/tag/v0.99.0\", \"assets\": [] }";
        string list = List(noFiles, Release("0.98.0", "\"draft\": true,"), Release("0.97.0", "\"prerelease\": true,"), Release("0.96.1"));
        Assert.Equal("0.96.1", ReleaseList.FindUpdate(list, Installed)!.Version);
    }

    [Theory]
    [InlineData("1", "Worldbuilder-0.97.0-Windows-Update-Music1.exe")]
    [InlineData("2", "Worldbuilder-0.97.0-Windows-Setup.exe")]
    [InlineData(null, "Worldbuilder-0.97.0-Windows-Setup.exe")]
    public void The_light_file_is_only_for_copies_with_the_same_music(string? music, string expected)
    {
        AppUpdate update = ReleaseList.FindUpdate(List(Release("0.97.0")), Installed with { MusicNumber = music })!;
        Assert.Equal(expected, update.File!.Name);
        Assert.Equal(new string('a', 64), update.File.Sha256);
    }

    [Fact]
    public void A_portable_copy_is_told_but_gets_no_installer_and_a_Mac_waits_for_a_Mac_version()
    {
        AppUpdate update = ReleaseList.FindUpdate(List(Release("0.97.0")), Installed with { Kind = CopyKind.WindowsPortable })!;
        Assert.Null(update.File);
        Assert.Equal(ReleaseList.ProjectAddress + "releases/tag/v0.97.0", update.PageAddress);
        Assert.Null(ReleaseList.FindUpdate(List(Release("0.97.0")), Installed with { Kind = CopyKind.Mac }));
    }

    [Fact]
    public void Files_from_elsewhere_or_without_a_fingerprint_are_refused()
    {
        string elsewhere = Release("0.97.0").Replace(ReleaseList.ProjectAddress + "releases/download", "https://example.org", StringComparison.Ordinal);
        string noFingerprint = Release("0.97.0").Replace("sha256:", "", StringComparison.Ordinal);
        Assert.Null(ReleaseList.FindUpdate(List(elsewhere), Installed));
        Assert.Null(ReleaseList.FindUpdate(List(noFingerprint), Installed));
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("{ \"message\": \"Not Found\" }")]
    public void An_unexpected_answer_is_said_in_words(string answer)
    {
        Assert.Throws<InvalidDataException>(() => ReleaseList.FindUpdate(answer, Installed));
    }

    [Fact]
    public async Task The_published_file_is_kept_and_progress_reaches_the_end()
    {
        byte[] content = RandomNumberGenerator.GetBytes(300_000);
        Reports reports = new Reports();
        string path = await Download(content, FileOf(content), reports, TestContext.Current.CancellationToken);
        Assert.Equal(content, File.ReadAllBytes(path));
        Assert.Equal(1.0, reports.All.Last());
        Assert.Equal(reports.All.Order(), reports.All);
        Assert.Single(Directory.GetFiles(folder));
    }

    [Fact]
    public async Task A_changed_cut_or_longer_file_is_thrown_away()
    {
        byte[] content = RandomNumberGenerator.GetBytes(300_000);
        byte[] changed = content.ToArray();
        changed[150_000] ^= 1;
        byte[] longer = content.Append((byte)0).ToArray();
        foreach (byte[] received in new[] { changed, content.Take(200_000).ToArray(), longer })
        {
            await Assert.ThrowsAsync<InvalidDataException>(() => Download(received, FileOf(content), new Reports(), TestContext.Current.CancellationToken));
            Assert.Empty(Directory.GetFiles(folder));
        }
    }

    [Fact]
    public async Task A_stopped_download_leaves_nothing()
    {
        byte[] content = RandomNumberGenerator.GetBytes(300_000);
        using CancellationTokenSource stop = new CancellationTokenSource();
        Reports stopAtOnce = new Reports { Do = stop.Cancel };
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Download(content, FileOf(content), stopAtOnce, stop.Token));
        Assert.Empty(Directory.GetFiles(folder));
    }

    [Fact]
    public void Old_installers_are_deleted_and_nothing_else()
    {
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "Worldbuilder-0.95.0-Windows-Setup.exe"), "old");
        File.WriteAllText(Path.Combine(folder, "mine.txt"), "mine");
        new AppUpdates(folder, folder).Dispose();
        Assert.Equal("mine.txt", Path.GetFileName(Assert.Single(Directory.GetFiles(folder))));
    }

    [Fact]
    public void The_app_and_the_installer_use_the_same_words()
    {
        string script = File.ReadAllText(Path.Combine(TopFolder(), "packaging", "windows", "Worldbuilder.iss"));
        Assert.Contains("AppMutex=" + RunningMark.Name, script);
        Assert.Contains("CheckForMutexes('" + RunningMark.Name + "')", script);
        Assert.Contains("music\\" + ThisCopy.MusicNumberFile, script);
        Assert.Contains("-Windows-Update-Music{#WithoutMusic}", script);

        ProcessStartInfo start = AppUpdates.InstallerStart(Path.Combine(folder, "setup.exe"), "C:\\My maps\\Europe.worldmap");
        Assert.Equal(new[] { "/SILENT", "/NORESTART", "/update=yes", "/map=C:\\My maps\\Europe.worldmap" }, start.ArgumentList);
        Assert.Contains("{param:update|no}", script);
        Assert.Contains("{param:map|}", script);
        Assert.Equal(3, AppUpdates.InstallerStart(Path.Combine(folder, "setup.exe"), null).ArgumentList.Count);
    }

    [Fact]
    public void What_changed_since_the_running_version_is_read_from_the_release_page()
    {
        // As release.yml writes it: the versions, then the install guide.
        string page = "## 0.99.0\\n\\n- One\\r\\n- Two\\n\\n## 0.97.0\\n\\n- Three\\n\\n## 0.96.0\\n\\n- Known\\n\\n# Installing\\n\\n- Not a change\\n";
        AppUpdate update = ReleaseList.FindUpdate(List(Release("0.99.0", "\"body\": \"" + page + "\",")), Installed)!;
        Assert.Equal(new[] { "0.99.0", "0.97.0" }, update.News.Select(news => news.Version));
        Assert.Equal(new[] { "One", "Two" }, update.News[0].Changes);
        Assert.Equal(new[] { "Three" }, update.News[1].Changes);
        Assert.Empty(ReleaseList.FindUpdate(List(Release("0.99.0")), Installed)!.News);  // a page without the list
    }

    [Fact]
    public void The_current_version_says_what_is_new()
    {
        string text = File.ReadAllText(Path.Combine(TopFolder(), "docs", "wiki", "8-app", "whats-new.md"));
        Version current = ThisCopy.Read(AppFolders.Music()).Version;
        IReadOnlyList<VersionNews> all = NewsText.Read(text, new Version(0, 0, 0), new Version(int.MaxValue, 0, 0));
        Assert.True(all[0].Version == current.ToString(), "Write what version " + current + " changes at the top of docs/wiki/8-app/whats-new.md.");
        Assert.All(all, news => Assert.NotEmpty(news.Changes));
        Assert.All(all.SelectMany(news => news.Changes), change => Assert.DoesNotMatch("[*`<\\[]", change));  // the app shows the words as they are
        List<Version> order = all.Select(news => Version.Parse(news.Version)).ToList();
        Assert.Equal(order.Distinct().OrderDescending(), order);
    }

    // WHY: a light update does not carry the music. If the tracks change under
    // the same number, people who update would never get them.
    [Fact]
    public void The_number_of_the_music_library_changes_with_the_music()
    {
        // Each number ever used, with the fingerprint of its tracks. After a change of the
        // music: add 1 in music/library-number.txt and a line here (the failing test shows the fingerprint).
        Dictionary<string, string> known = new Dictionary<string, string>
        {
            ["1"] = "DB2448252610154C953A211715CA57D0AD0A42534B06AB69DC3F3893DBB97496",
        };

        StringBuilder all = new StringBuilder();
        foreach (string path in Directory.GetFiles(AppFolders.Music(), "*.mp3").OrderBy(path => Path.GetFileName(path), StringComparer.Ordinal))
        {
            all.Append(Path.GetFileName(path)).Append(':').Append(Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)))).Append('\n');
        }

        string fingerprint = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(all.ToString())));
        string number = ThisCopy.Read(AppFolders.Music()).MusicNumber!;
        Assert.Equal(known[number], fingerprint);
    }

    private Task<string> Download(byte[] received, AppUpdateFile file, IProgress<double> progress, CancellationToken cancel)
    {
        HttpClient web = new HttpClient(new PretendWeb(received));
        return CheckedDownload.SaveAsync(web, file, folder, progress, cancel);
    }

    private static AppUpdateFile FileOf(byte[] content)
    {
        return new AppUpdateFile("Worldbuilder-0.97.0-Windows-Setup.exe", "https://example.org/setup.exe", content.Length, Convert.ToHexString(SHA256.HashData(content)));
    }

    private static string List(params string[] releases)
    {
        return "[" + string.Join(",", releases) + "]";
    }

    // One version as GitHub describes it, with the three files of a release.
    private static string Release(string version, string more = "")
    {
        string[] names = { "Windows-Portable.zip", "Windows-Setup.exe", "Windows-Update-Music1.exe" };
        IEnumerable<string> assets = names.Select(name => "Worldbuilder-" + version + "-" + name).Select(name =>
            "{ \"name\": \"" + name + "\", \"state\": \"uploaded\", \"size\": 1000, \"digest\": \"sha256:" + new string('a', 64)
            + "\", \"browser_download_url\": \"" + ReleaseList.ProjectAddress + "releases/download/v" + version + "/" + name + "\" }");
        return "{ " + more + " \"tag_name\": \"v" + version + "\", \"html_url\": \"" + ReleaseList.ProjectAddress + "releases/tag/v" + version
            + "\", \"assets\": [" + string.Join(",", assets) + "] }";
    }

    private static string TopFolder()
    {
        DirectoryInfo? here = new DirectoryInfo(AppContext.BaseDirectory);
        while (here != null && !File.Exists(Path.Combine(here.FullName, "global.json")))
        {
            here = here.Parent;
        }

        return here!.FullName;
    }

    // Answers every request with the same bytes.
    private sealed class PretendWeb(byte[] content) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(content) });
        }
    }

    // Unlike Progress<T>, reports at once, in order.
    private sealed class Reports : IProgress<double>
    {
        public List<double> All { get; } = new List<double>();

        public Action? Do { get; init; }

        public void Report(double value)
        {
            All.Add(value);
            Do?.Invoke();
        }
    }
}
