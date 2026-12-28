// ReleaseList.cs (subset 4.4 Updates)
//
// WHAT: reads the list of published versions that GitHub gives as JSON
// text, and picks the newest one that this copy of the app can use.
// GitHub's description of that text:
// https://docs.github.com/en/rest/releases/releases#list-releases
//
// WHICH VERSIONS COUNT: not a draft, not a trial version ("prerelease"),
// newer than the running one, and with its file. WHY THE FILE: a version
// appears on GitHub some minutes before its installer is built; announcing it
// at once would lead to a page without a download.

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using Worldbuilder.Presentation.Interface;

namespace Worldbuilder.AppHost.Updates;

/// <summary>Picks an update from GitHub's list of versions (see the file header).</summary>
public static class ReleaseList
{
    /// <summary>The web address of the app's project: every page and file of a version must start with it.</summary>
    public const string ProjectAddress = "https://github.com/Livletown/worldbuilder/";

    // How GitHub writes the kind of fingerprint before the fingerprint itself.
    private const string Sha256Mark = "sha256:";

    /// <summary>Finds the newest version for a copy of the app.</summary>
    /// <param name="json">GitHub's answer: a list of versions.</param>
    /// <param name="copy">The running copy.</param>
    /// <returns>The update, or null when there is nothing newer.</returns>
    /// <exception cref="InvalidDataException">When the text is not such a list.</exception>
    public static AppUpdate? FindUpdate(string json, ThisCopy copy)
    {
        ArgumentNullException.ThrowIfNull(copy);
        AppUpdate? best = null;
        Version bestVersion = copy.Version;
        foreach (JsonNode? entry in Parse(json))
        {
            if (entry is not JsonObject release || IsTrue(release, "draft") || IsTrue(release, "prerelease"))
            {
                continue;
            }

            Version? version = VersionOf(TextOf(release, "tag_name"));
            if (version == null || version <= bestVersion)
            {
                continue;
            }

            AppUpdate? update = UpdateFrom(release, version, copy);
            if (update != null)
            {
                best = update;
                bestVersion = version;
            }
        }

        return best;
    }

    // The update a version offers to this copy, or null when its file is missing.
    private static AppUpdate? UpdateFrom(JsonObject release, Version version, ThisCopy copy)
    {
        string? page = TextOf(release, "html_url");
        if (!IsOfProject(page))
        {
            return null;
        }

        IReadOnlyList<VersionNews> news = NewsText.Read(TextOf(release, "body") ?? "", copy.Version, version);
        string start = "Worldbuilder-" + version + "-";
        if (copy.Kind != CopyKind.WindowsInstalled)
        {
            string wanted = copy.Kind == CopyKind.Mac ? start + "macOS-" : start + "Windows-Portable.zip";
            bool isThere = FindFile(release, name => name.StartsWith(wanted, StringComparison.OrdinalIgnoreCase)) != null;
            return isThere ? new AppUpdate(version.ToString(), page!, null, news) : null;
        }

        // The light installer when this copy already has the same music (make-windows.ps1 names it), else the whole one.
        string light = start + "Windows-Update-Music" + copy.MusicNumber + ".exe";
        AppUpdateFile? file = copy.MusicNumber == null ? null : FindFile(release, name => name.Equals(light, StringComparison.OrdinalIgnoreCase));
        file ??= FindFile(release, name => name.Equals(start + "Windows-Setup.exe", StringComparison.OrdinalIgnoreCase));
        return file == null ? null : new AppUpdate(version.ToString(), page!, file, news);
    }

    // The first file of a version whose name fits and that is complete, with its fingerprint; or null.
    private static AppUpdateFile? FindFile(JsonObject release, Func<string, bool> fits)
    {
        foreach (JsonNode? entry in release["assets"] as JsonArray ?? new JsonArray())
        {
            if (entry is not JsonObject asset || TextOf(asset, "name") is not string name || !fits(name))
            {
                continue;
            }

            string? address = TextOf(asset, "browser_download_url");
            string digest = TextOf(asset, "digest") ?? "";
            long size = asset["size"] is JsonValue number && number.TryGetValue(out long bytes) ? bytes : 0;
            if (IsOfProject(address) && TextOf(asset, "state") == "uploaded" && size > 0
                && digest.StartsWith(Sha256Mark, StringComparison.OrdinalIgnoreCase))
            {
                return new AppUpdateFile(name, address!, size, digest.Substring(Sha256Mark.Length));
            }
        }

        return null;
    }

    // "v0.96.0" gives 0.96.0; anything else gives null.
    private static Version? VersionOf(string? tag)
    {
        return tag != null && tag.StartsWith('v') ? NewsText.VersionOf(tag.Substring(1)) : null;
    }

    private static bool IsOfProject(string? address)
    {
        return address != null && address.StartsWith(ProjectAddress, StringComparison.OrdinalIgnoreCase);
    }

    private static JsonArray Parse(string json)
    {
        try
        {
            JsonDocumentOptions options = new JsonDocumentOptions { AllowDuplicateProperties = false };
            return JsonNode.Parse(json, null, options) as JsonArray ?? throw new InvalidDataException("GitHub gave an unexpected answer.");
        }
        catch (JsonException error)
        {
            throw new InvalidDataException("GitHub gave an unexpected answer.", error);
        }
    }

    private static string? TextOf(JsonObject item, string field)
    {
        return item[field] is JsonValue value && value.TryGetValue(out string? text) ? text : null;
    }

    private static bool IsTrue(JsonObject item, string field)
    {
        return item[field] is JsonValue value && value.TryGetValue(out bool yes) && yes;
    }
}
