// CheckedDownload.cs (subset 4.4 Updates)
//
// WHAT: downloads a file and accepts it only if its SHA-256 fingerprint is
// the expected one (SHA-256: NIST standard FIPS 180-4; .NET computes it).
//
// WHY: the file is a program that will be run. A download cut short or
// changed on the way must never be.
//
// HOW: the bytes go into a ".part" file, which takes its real name only
// once checked. So a file with the real name is always a good one.

using System;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Worldbuilder.Presentation.Interface;

namespace Worldbuilder.AppHost.Updates;

/// <summary>Downloads a file and checks it (see the file header).</summary>
public static class CheckedDownload
{
    // A connection that gives nothing for this long is taken for dead.
    private static readonly TimeSpan LongestSilence = TimeSpan.FromSeconds(60);

    /// <summary>Downloads a file into a folder.</summary>
    /// <param name="web">The connection to use.</param>
    /// <param name="file">The file wanted, with its size and fingerprint.</param>
    /// <param name="folder">Where to put it; created if needed.</param>
    /// <param name="progress">Told how much is done, from 0 to 1, at each hundredth.</param>
    /// <param name="cancel">Stops the download; nothing is left on the disk.</param>
    /// <returns>The path of the checked file.</returns>
    /// <exception cref="InvalidDataException">When the file is not the published one.</exception>
    /// <exception cref="HttpRequestException">When the internet or GitHub does not answer.</exception>
    public static async Task<string> SaveAsync(HttpClient web, AppUpdateFile file, string folder, IProgress<double> progress, CancellationToken cancel)
    {
        ArgumentNullException.ThrowIfNull(web);
        ArgumentNullException.ThrowIfNull(file);
        ArgumentNullException.ThrowIfNull(progress);
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, Path.GetFileName(file.Name));  // GetFileName: a name can never lead out of the folder
        string part = path + ".part";
        try
        {
            string fingerprint = await CopyAsync(web, file, part, progress, cancel);
            if (!fingerprint.Equals(file.Sha256, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException("The file received is not the published one, so it was thrown away. Try again.");
            }

            File.Move(part, path, overwrite: true);
            return path;
        }
        catch
        {
            File.Delete(part);  // no error when there is none
            throw;
        }
    }

    // Writes the bytes received into a file and returns their fingerprint.
    private static async Task<string> CopyAsync(HttpClient web, AppUpdateFile file, string part, IProgress<double> progress, CancellationToken cancel)
    {
        using CancellationTokenSource silence = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        silence.CancelAfter(LongestSilence);
        try
        {
            using HttpResponseMessage answer = await web.GetAsync(file.Address, HttpCompletionOption.ResponseHeadersRead, silence.Token);
            answer.EnsureSuccessStatusCode();
            using Stream source = await answer.Content.ReadAsStreamAsync(silence.Token);
            using FileStream target = new FileStream(part, FileMode.Create, FileAccess.Write, FileShare.None);
            using IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            byte[] piece = new byte[81920];
            long done = 0;
            int shown = 0;
            int read = await source.ReadAsync(piece, silence.Token);
            while (read > 0)
            {
                done += read;
                if (done > file.Size)
                {
                    throw new InvalidDataException("The file received is larger than the published one, so it was thrown away.");
                }

                hash.AppendData(piece, 0, read);
                await target.WriteAsync(piece.AsMemory(0, read), silence.Token);
                int hundredths = (int)(done * 100 / file.Size);
                if (hundredths > shown)
                {
                    shown = hundredths;
                    progress.Report(hundredths / 100.0);
                }

                silence.CancelAfter(LongestSilence);  // something came: the wait starts again
                read = await source.ReadAsync(piece, silence.Token);
            }

            return Convert.ToHexString(hash.GetHashAndReset());
        }
        catch (OperationCanceledException) when (!cancel.IsCancellationRequested)
        {
            throw new HttpRequestException("The connection gave nothing for a minute.");
        }
    }
}
