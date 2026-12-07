using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Windows.Media.Imaging;

namespace DynamicIsland.Services;

/// <summary>One copy, as it is kept on disk: the kind, its content, and when it was copied.</summary>
public sealed class ClipEntry
{
    public string Kind { get; set; } = "text";   // text | image | files
    public string Text { get; set; } = "";
    public string[] Files { get; set; } = [];
    public string Image { get; set; } = "";      // file name inside the store's img folder
    public DateTime At { get; set; } = DateTime.Now;
}

/// <summary>
/// The clipboard history of the island, kept on disk so it survives a restart: Windows' own history (Win+V) has no
/// API a program may read, so the only way to have a history that is always there is to keep one.
/// Text and file lists live in one JSON file; pictures are written next to it as PNG (the preview size the island
/// shows, never the full picture). Bounded: the newest <see cref="MaxItems"/> entries, and no more than
/// <see cref="MaxImageBytes"/> of pictures — the oldest go first.
/// </summary>
public static class ClipboardStore
{
    public const int MaxItems = 50;
    private const long MaxImageBytes = 100L * 1024 * 1024;

    private static readonly object Gate = new();
    private static Timer? _debounce;

    /// <summary>Tests point this at a temporary folder; the real history lives in the app data.</summary>
    internal static string? FolderOverride;

    public static string Folder
    {
        get
        {
            if (FolderOverride is { Length: > 0 } custom)
            {
                Directory.CreateDirectory(custom);
                return custom;
            }
            string dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Verjot", "clips");
            Directory.CreateDirectory(dir);
            return dir;
        }
    }

    private static string FilePath => Path.Combine(Folder, "history.json");
    private static string ImageFolder { get { string d = Path.Combine(Folder, "img"); Directory.CreateDirectory(d); return d; } }

    /// <summary>What was copied before this run, newest first.</summary>
    public static List<ClipEntry> Load()
    {
        lock (Gate)
        {
            try
            {
                if (!File.Exists(FilePath)) return [];
                var items = JsonSerializer.Deserialize<List<ClipEntry>>(File.ReadAllBytes(FilePath)) ?? [];
                // a picture whose file went away (or cannot be read) is dropped rather than shown as a broken row
                return items
                    .Where(i => i.Kind != "image" || File.Exists(Path.Combine(ImageFolder, i.Image)))
                    .OrderByDescending(i => i.At)
                    .Take(MaxItems)
                    .ToList();
            }
            catch (Exception ex)
            {
                Log.Write("clips: read: " + ex.GetType().Name + ": " + ex.Message);
                return [];
            }
        }
    }

    /// <summary>
    /// Clipboard bitmaps (screenshots, WeChat pictures) often carry alpha = 0 in every pixel. Saved as PNG that
    /// is a fully transparent image — it has the right size and nothing on screen. A picture whose alpha is 0
    /// everywhere is treated as broken and made opaque; a picture with real transparency is left alone.
    /// </summary>
    public static BitmapSource EnsureVisible(BitmapSource src)
    {
        try
        {
            var conv = new System.Windows.Media.Imaging.FormatConvertedBitmap(src, System.Windows.Media.PixelFormats.Bgra32, null, 0);
            int w = conv.PixelWidth, h = conv.PixelHeight, stride = w * 4;
            var px = new byte[stride * h];
            conv.CopyPixels(px, stride, 0);
            bool anyAlpha = false;
            for (int i = 3; i < px.Length; i += 4) if (px[i] != 0) { anyAlpha = true; break; }
            if (anyAlpha) return src;
            for (int i = 3; i < px.Length; i += 4) px[i] = 255;
            var fixedBmp = BitmapSource.Create(w, h, 96, 96, System.Windows.Media.PixelFormats.Bgra32, null, px, stride);
            fixedBmp.Freeze();
            return fixedBmp;
        }
        catch (Exception ex) { Log.Write("clips: alpha: " + ex.GetType().Name); return src; }
    }

    public static BitmapSource? LoadImage(string name)
    {
        try
        {
            string path = Path.Combine(ImageFolder, name);
            if (!File.Exists(path)) return null;
            var image = new BitmapImage();
            using (var stream = File.OpenRead(path))
            {
                image.BeginInit();
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.StreamSource = stream;
                image.EndInit();
            }
            image.Freeze();
            return EnsureVisible(image);
        }
        catch (Exception ex)
        {
            Log.Write("clips: image: " + ex.GetType().Name + ": " + ex.Message);
            return null;
        }
    }

    /// <summary>The picture of a copy, as a file name; written once per distinct picture.</summary>
    public static string SaveImage(BitmapSource image)
    {
        try
        {
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(image));
            using var buffer = new MemoryStream();
            encoder.Save(buffer);
            var bytes = buffer.ToArray();
            string name = Convert.ToHexString(SHA256.HashData(bytes))[..24] + ".png";
            string path = Path.Combine(ImageFolder, name);
            if (!File.Exists(path)) File.WriteAllBytes(path, bytes);
            return name;
        }
        catch (Exception ex)
        {
            Log.Write("clips: save image: " + ex.GetType().Name + ": " + ex.Message);
            return "";
        }
    }

    /// <summary>Writes the list, a moment after the last change: copying quickly does not rewrite the file each time.</summary>
    public static void SaveSoon(List<ClipEntry> items)
    {
        lock (Gate)
        {
            _debounce?.Dispose();
            var copy = items.Take(MaxItems).ToList();
            _debounce = new Timer(_ => Save(copy), null, 700, Timeout.Infinite);
        }
    }

    /// <summary>Writes now (closing, clearing, or a test).</summary>
    public static void Save(List<ClipEntry> items)
    {
        lock (Gate)
        {
            try
            {
                var kept = Trim(items);
                var json = JsonSerializer.SerializeToUtf8Bytes(kept, new JsonSerializerOptions { WriteIndented = false });
                string temp = FilePath + ".tmp";
                File.WriteAllBytes(temp, json);
                File.Move(temp, FilePath, overwrite: true);
                PruneImages(kept);
            }
            catch (Exception ex)
            {
                Log.Write("clips: write: " + ex.GetType().Name + ": " + ex.Message);
            }
        }
    }

    /// <summary>Empties the history and deletes the pictures with it.</summary>
    public static void Clear()
    {
        lock (Gate)
        {
            try
            {
                if (File.Exists(FilePath)) File.Delete(FilePath);
                if (Directory.Exists(ImageFolder))
                    foreach (var file in Directory.EnumerateFiles(ImageFolder, "*.png")) File.Delete(file);
            }
            catch (Exception ex) { Log.Write("clips: clear: " + ex.GetType().Name + ": " + ex.Message); }
        }
    }

    private static List<ClipEntry> Trim(List<ClipEntry> items)
    {
        var kept = items.Where(i => i.Kind != "image" || i.Image.Length > 0).Take(MaxItems).ToList();
        long total = 0;
        for (int i = 0; i < kept.Count; i++)
        {
            if (kept[i].Kind != "image") continue;
            long size = 0;
            try { size = new FileInfo(Path.Combine(ImageFolder, kept[i].Image)).Length; } catch { }
            total += size;
            if (total <= MaxImageBytes) continue;
            kept.RemoveRange(i, kept.Count - i);   // over the picture budget: the older ones go
            break;
        }
        return kept;
    }

    private static void PruneImages(List<ClipEntry> kept)
    {
        try
        {
            var used = kept.Where(i => i.Image.Length > 0).Select(i => i.Image).ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (var file in Directory.EnumerateFiles(ImageFolder, "*.png"))
                if (!used.Contains(Path.GetFileName(file))) File.Delete(file);
        }
        catch (Exception ex) { Log.Write("clips: prune: " + ex.GetType().Name); }
    }
}
