#if DEBUG
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows;
using System.Windows.Media.Imaging;
using DynamicIsland.Services;

namespace DynamicIsland;

/// <summary>
/// Test run <c>--run stickyrescue &lt;dir&gt;</c>: a picture pasted into the note editor without going through the
/// image queue used to stop the save ("存在未识别的图片"). Now the save exports the picture into the note's own
/// folder and keeps going. The store is pointed at a temporary folder.
/// </summary>
public partial class MainWindow
{
    private async Task StickyRescueCheckAsync(string dir)
    {
        Directory.CreateDirectory(dir);
        var log = new List<string>();
        string file = Path.Combine(dir, "stickyrescue.txt");
        void Say(string line) { log.Add(line); try { File.WriteAllLines(file, log); } catch { } }
        try
        {
            Settings.ReadOnly = true;
            NoClickOutside = true;
            string temp = Path.Combine(Path.GetTempPath(), "atoll-rescue-" + Guid.NewGuid().ToString("N"), "速记");
            _settings.NotesFolder = temp;   // in memory only: the user's own notes are untouched
            _settings.ClipHistory = false;

            OpenStickyNote();   // Toggle loads the note (the last one, or today's empty one)
            for (int i = 0; i < 40 && (_sticky == null || !_sticky.EditorReady); i++) await Task.Delay(200);
            if (_sticky == null || _sticky.IsDisposed) { Say("FAILED: no sticky window"); return; }
            Say($"editor ready={_sticky.EditorReady} file={Path.GetFileName(_sticky.CurrentFile)}");

            // a small gradient picture, as PNG bytes
            int w = 64, h = 40, stride = w * 4;
            var pixels = new byte[stride * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    pixels[y * stride + x * 4] = (byte)(x * 255 / w);
                    pixels[y * stride + x * 4 + 1] = 120;
                    pixels[y * stride + x * 4 + 2] = 200;
                    pixels[y * stride + x * 4 + 3] = 255;
                }
            var bitmap = BitmapSource.Create(w, h, 96, 96, System.Windows.Media.PixelFormats.Bgra32, null, pixels, stride);
            bitmap.Freeze();
            byte[] png;
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using (var ms = new MemoryStream()) { encoder.Save(ms); png = ms.ToArray(); }

            // paste it the way a program that bypasses the queue would leave it: a raw object, no reference
            string markdown = "";
            try { markdown = _sticky.RescueTest(png); Say("serialize: no exception"); }
            catch (Exception ex) { Say($"serialize threw: {ex.GetType().Name}: {ex.Message}"); }

            bool hasReference = markdown.Contains("![图片](<");
            Say($"markdown: {(hasReference ? markdown : markdown.Length > 0 ? markdown[..Math.Min(60, markdown.Length)] : "(empty)")}");
            Say($"rescue: reference={hasReference} | {(hasReference ? "PASS" : "FAIL")}");

            // the picture file really is in the store's folder
            string target = System.Text.RegularExpressions.Regex.Match(markdown, "<([^>]+)>").Groups[1].Value;
            string? stored = null;
            if (target.Length > 0)
            {
                string vault = Path.GetDirectoryName(temp)!;
                stored = Directory.EnumerateFiles(vault, Path.GetFileName(target), SearchOption.AllDirectories).FirstOrDefault();
            }
            Say($"stored picture: {stored ?? "(missing)"} | {(stored != null ? "PASS" : "FAIL")}");

            _sticky.Hide();
            try { Directory.Delete(Path.GetDirectoryName(temp)!, true); } catch (IOException) { }
        }
        catch (Exception ex) { Say("FAILED: " + ex.GetType().Name + ": " + ex.Message); }
        finally { File.WriteAllLines(file, log); }
    }
}
#endif