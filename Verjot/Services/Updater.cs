using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Text.Json;

namespace DynamicIsland.Services;

/// <summary>
/// Updating without uninstalling anything.
///
/// The installer is a per-user Inno Setup file with one fixed AppId: running a newer one over an existing
/// install replaces the program in place, keeps every setting, note and meeting, and never asks for an
/// uninstall first. What used to be annoying was not the upgrade itself — it was having to find the new
/// file. This class finds it: GitHub's release list, the highest published version, and the setup asset.
///
/// Nothing is installed silently behind the user's back: a check only reports, and the download starts when
/// the button (or the toast) is clicked. The setup then runs with /SILENT /RELAUNCH=1, which is the same
/// in-place upgrade with its progress window showing, and the island comes back as the new version.
/// </summary>
internal static class Updater
{
    /// <summary>
    /// Two repos have shipped releases; the first one wins. Both are read because the project moved and old
    /// installs must still find a newer file wherever it happens to be published.
    /// </summary>
    private static readonly string[] Repos = ["Qjzn/dynamic-island-windows", "Qjzn/Verjot"];

    private static readonly HttpClient Http = CreateClient();

    private static HttpClient CreateClient()
    {
        var c = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
        // GitHub answers 403 without a user agent
        c.DefaultRequestHeaders.UserAgent.ParseAdd("Verjot-Updater/" + AppInfo.Version);
        c.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        return c;
    }

    /// <summary>One published release, reduced to what an updater needs.</summary>
    internal sealed record Release(string Version, string PageUrl, string Notes, string? AssetUrl, string? AssetName, long AssetSize)
    {
        public bool CanInstall => !string.IsNullOrEmpty(AssetUrl);
    }

    /// <summary>
    /// True when this copy came from the installer (it has an uninstaller next to it). A portable copy must
    /// not be "upgraded": running the setup would create a second installation somewhere else and leave the
    /// portable folder as stale as before, so that case gets the download page instead.
    /// </summary>
    internal static bool Installed
    {
        get
        {
            try
            {
                string? exe = Environment.ProcessPath;
                if (string.IsNullOrEmpty(exe)) return false;
                string? dir = Path.GetDirectoryName(exe);
                if (string.IsNullOrEmpty(dir)) return false;
                if (File.Exists(Path.Combine(dir, "unins000.exe"))) return true;
                string programs = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Verjot");
                return string.Equals(Path.GetFullPath(dir).TrimEnd('\\'), Path.GetFullPath(programs).TrimEnd('\\'),
                                     StringComparison.OrdinalIgnoreCase);
            }
            catch { return false; }
        }
    }

    /// <summary>
    /// The newest published release, or null when the network (or GitHub) says nothing. Drafts and
    /// pre-releases are skipped: only what a user could actually download counts.
    /// </summary>
    internal static async Task<Release?> LatestAsync(CancellationToken ct = default)
    {
        foreach (string repo in Repos)
        {
            try
            {
                string json = await Http.GetStringAsync(
                    $"https://api.github.com/repos/{repo}/releases?per_page=30", ct).ConfigureAwait(false);
                var release = PickNewest(json);
                if (release != null) return release;
            }
            catch (Exception ex) { Log.Write($"update: {repo} — {ex.GetType().Name}: {ex.Message}"); }
        }
        return null;
    }

    private static Release? PickNewest(string json)
    {
        using var doc = JsonDocument.Parse(json);
        if (doc.RootElement.ValueKind != JsonValueKind.Array) return null;
        Release? best = null;
        Version? bestV = null;
        foreach (var r in doc.RootElement.EnumerateArray())
        {
            if (r.TryGetProperty("draft", out var d) && d.ValueKind == JsonValueKind.True) continue;
            if (r.TryGetProperty("prerelease", out var p) && p.ValueKind == JsonValueKind.True) continue;
            string tag = r.TryGetProperty("tag_name", out var t) ? t.GetString() ?? "" : "";
            var v = ParseVersion(tag);
            if (v == null) continue;
            if (bestV != null && v <= bestV) continue;   // the list is not sorted by version: compare every entry

            string page = r.TryGetProperty("html_url", out var h) ? h.GetString() ?? "" : "";
            string notes = r.TryGetProperty("body", out var b) ? b.GetString() ?? "" : "";
            string? assetUrl = null, assetName = null;
            long size = 0;
            if (r.TryGetProperty("assets", out var assets) && assets.ValueKind == JsonValueKind.Array)
                foreach (var a in assets.EnumerateArray())
                {
                    string name = a.TryGetProperty("name", out var n) ? n.GetString() ?? "" : "";
                    if (!name.EndsWith("-setup.exe", StringComparison.OrdinalIgnoreCase)) continue;
                    assetName = name;
                    assetUrl = a.TryGetProperty("browser_download_url", out var u) ? u.GetString() : null;
                    if (a.TryGetProperty("size", out var s) && s.TryGetInt64(out long len)) size = len;
                    break;
                }
            best = new Release(v.ToString(3), page, notes, assetUrl, assetName, size);
            bestV = v;
        }
        return best;
    }

    /// <summary>"daoji-v2.0.4" / "v1.0" / "2.0.4" → 2.0.4</summary>
    private static Version? ParseVersion(string tag)
    {
        int i = 0;
        while (i < tag.Length && !char.IsDigit(tag[i])) i++;
        int start = i;
        while (i < tag.Length && (char.IsDigit(tag[i]) || tag[i] == '.')) i++;
        string digits = tag[start..i].TrimEnd('.');
        if (digits.Length == 0) return null;
        if (Version.TryParse(digits, out var v)) return v;
        return int.TryParse(digits, out int major) ? new Version(major, 0) : null;
    }

    /// <summary>True when <paramref name="candidate"/> is a later version than <paramref name="current"/>.</summary>
    internal static bool IsNewer(string candidate, string current)
    {
        var a = ParseVersion(candidate);
        var b = ParseVersion(current);
        if (a == null) return false;
        if (b == null) return true;
        return a > b;
    }

    /// <summary>
    /// Downloads the setup next to the temp folder and returns its path, or null when what arrived cannot be
    /// the installer (a truncated file, an error page, a proxy that answered instead of GitHub).
    /// </summary>
    internal static async Task<string?> DownloadAsync(Release release, IProgress<double>? progress, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(release.AssetUrl)) return null;
        string dir = Path.Combine(Path.GetTempPath(), "Verjot-update");
        Directory.CreateDirectory(dir);
        string file = Path.Combine(dir, string.IsNullOrEmpty(release.AssetName)
            ? $"Daoji-{release.Version}-setup.exe"
            : release.AssetName!);
        try
        {
            using var resp = await Http.GetAsync(release.AssetUrl, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
            resp.EnsureSuccessStatusCode();
            long total = resp.Content.Headers.ContentLength ?? release.AssetSize;
            await using (var src = await resp.Content.ReadAsStreamAsync(ct).ConfigureAwait(false))
            await using (var dst = File.Create(file))
            {
                var buffer = new byte[81920];
                long done = 0;
                int read;
                while ((read = await src.ReadAsync(buffer, ct).ConfigureAwait(false)) > 0)
                {
                    await dst.WriteAsync(buffer.AsMemory(0, read), ct).ConfigureAwait(false);
                    done += read;
                    if (total > 0) progress?.Report(Math.Min(1.0, (double)done / total));
                }
            }
            long length = new FileInfo(file).Length;
            // the setup is ~55 MB; anything smaller is an error message saved under its name
            if (length < 5_000_000)
            {
                Log.Write($"update: what came back is not the installer ({length} bytes)");
                TryDelete(file);
                return null;
            }
            return file;
        }
        catch (Exception ex)
        {
            Log.Write($"update: download failed — {ex.GetType().Name}: {ex.Message}");
            TryDelete(file);
            return null;
        }
    }

    private static void TryDelete(string file)
    {
        try { if (File.Exists(file)) File.Delete(file); } catch { }
    }

    /// <summary>
    /// Hands the setup to Windows with the flags the installer understands: /SILENT shows its progress
    /// window without a wizard, /RELAUNCH=1 starts the new version when it is done. Returns false when the
    /// file could not be started at all.
    /// </summary>
    internal static bool RunInstaller(string file)
    {
        try
        {
            var psi = new ProcessStartInfo(file)
            {
                Arguments = "/SILENT /RELAUNCH=1",
                UseShellExecute = true,     // no console window, and the setup may show its own UI
                WorkingDirectory = Path.GetDirectoryName(file) ?? Path.GetTempPath(),
            };
            return Process.Start(psi) != null;
        }
        catch (Exception ex)
        {
            Log.Write($"update: could not start the setup — {ex.GetType().Name}: {ex.Message}");
            return false;
        }
    }

    /// <summary>The release page in the browser: the portable copy's only honest upgrade path.</summary>
    internal static bool OpenPage(Release release) =>
        SafeShell.OpenUrl(string.IsNullOrEmpty(release.PageUrl)
            ? "https://github.com/Qjzn/dynamic-island-windows/releases"
            : release.PageUrl);
}
