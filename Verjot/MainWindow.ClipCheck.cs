#if DEBUG
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using DynamicIsland.Services;

namespace DynamicIsland;

/// <summary>
/// Test run <c>--run clipcheck &lt;dir&gt;</c>: the clipboard page's three rules —
/// a copy from another program enters the history; clicking a clip puts its content back without
/// creating a record of it; a picture comes back whole (the full file, not the preview).
/// The store is pointed at a temporary folder, so the user's own history is untouched.
/// </summary>
public partial class MainWindow
{
    private async Task ClipCheckAsync(string dir)
    {
        Directory.CreateDirectory(dir);
        var log = new List<string>();
        string file = Path.Combine(dir, "clipcheck.txt");
        void Say(string line) { log.Add(line); try { File.WriteAllLines(file, log); } catch { } }
        try
        {
            Settings.ReadOnly = true;
            NoClickOutside = true;
            _lastExternalWindow = IntPtr.Zero;   // the paste path must not type into the user's windows
            ClipboardStore.FolderOverride = Path.Combine(dir, "store");

            _clips.Clear();
            _ownClipText = null; _ownClipFiles = null; _ownClipWidth = _ownClipHeight = 0;
            _ownClipAt = DateTime.MinValue;

            // 1) a copy from the outside lands in the history
            Clipboard.SetText("外部复制的文本");
            for (int i = 0; i < 20 && _clips.Count == 0; i++) await Task.Delay(150);
            Say($"external copy: count={_clips.Count} text='{(_clips.Count > 0 ? _clips[0].Text : "")}' | " +
                $"{(_clips.Count == 1 && _clips[0].Text == "外部复制的文本" ? "PASS" : "FAIL")}");

            // 2) clicking that clip: the content goes back, no record is created
            int before = _clips.Count;
            var clicked = _clips[0];
            await PasteClipAsync(clicked);
            await Task.Delay(1500);
            Say($"click own clip: count={_clips.Count} (was {before}) clipboard='{Clipboard.GetText()}' | " +
                $"{(_clips.Count == before && Clipboard.GetText() == clicked.Text ? "PASS" : "FAIL")}");

            // 3) a picture: the full file goes back, the preview stays on the page
            int w = 1200, h = 600, stride = w * 4;
            var pixels = new byte[stride * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    pixels[y * stride + x * 4] = (byte)(x * 255 / w);
                    pixels[y * stride + x * 4 + 1] = 140;
                    pixels[y * stride + x * 4 + 2] = 200;
                    pixels[y * stride + x * 4 + 3] = 255;
                }
            var full = BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgra32, null, pixels, stride);
            full.Freeze();
            string name = ClipboardStore.SaveImage(full);
            Say($"store: file='{name}' decode={ClipboardStore.LoadImage(name)?.PixelWidth}x{ClipboardStore.LoadImage(name)?.PixelHeight} | " +
                $"{(ClipboardStore.LoadImage(name)?.PixelWidth == w ? "PASS" : "FAIL")}");

            var preview = Downscale(full, 800);
            var clip = new ClipItem(null, preview, null, DateTime.Now, Path.GetFileName(name));
            _clips.Insert(0, clip);
            before = _clips.Count;
            await PasteClipAsync(clip);
            await Task.Delay(1500);
            var back = Clipboard.ContainsImage() ? Clipboard.GetImage() : null;
            Say($"click image clip: whole={back?.PixelWidth}x{back?.PixelHeight} (full {w}x{h}) count={_clips.Count} (was {before}) | " +
                $"{(back != null && back.PixelWidth == w && back.PixelHeight == h && _clips.Count == before ? "PASS" : "FAIL")}");

            // 4) the preview really is smaller: the page never shows a 1200px picture
            Say($"preview: {clip.Image?.PixelWidth}x{clip.Image?.PixelHeight} | {(clip.Image!.PixelWidth <= 800 ? "PASS" : "FAIL")}");

            // 5) WeChat-style copy: a picture plus a "[图片]" placeholder text — the picture must win
            _ownClipText = null; _ownClipFiles = null; _ownClipWidth = _ownClipHeight = 0; _ownClipAt = DateTime.MinValue;
            var data = new DataObject();
            data.SetData(DataFormats.UnicodeText, "[图片]");
            data.SetImage(full);
            Clipboard.SetDataObject(data, true);
            for (int i = 0; i < 20 && (_clips.Count == 0 || _clips[0].Image == null); i++) await Task.Delay(150);
            var got = _clips.Count > 0 ? _clips[0] : null;
            // the item is the picture (preview size), the "[图片]" text is gone
            Say($"picture + placeholder: item={got?.Image != null} preview={(got?.Image != null ? $"{got.Image.PixelWidth}x{got.Image.PixelHeight}" : "-")} | " +
                $"{(got?.Image != null && got.Text == null && got.Image.PixelWidth == 800 ? "PASS" : "FAIL")}");
            _clips.Clear();

            // 6) what the page actually draws: one of each kind, then a picture of the clipboard tab
            _clips.Clear();
            _clips.Add(new ClipItem("短文本一条", null, null, DateTime.Now));
            _clips.Add(new ClipItem("很长的一段文字，用来检查换行与省略号的表现。" + string.Join("", Enumerable.Repeat("剪贴板页面需要能优雅地截断过长的段落，不能把岛体撑开，也不能吞掉后面的行。", 3)), null, null, DateTime.Now));
            _clips.Add(new ClipItem(null, preview, null, DateTime.Now, Path.GetFileName(name)));
            _clips.Add(new ClipItem(null, null, new[] { @"C://a//报告.docx", @"C://b//表格.xlsx" }, DateTime.Now));
            // keep the island open for the picture: no auto-rest, the tab opened through the normal path
            _settings.RestMode = "always";
            ApplyRestMode();
            _pinnedOpen = true;
            OpenTab(TabClip);
            await Task.Delay(1000);
            RenderClipboard();
            await Task.Delay(300);
            if (PresentationSource.FromVisual(Root) is System.Windows.Interop.HwndSource src2 && src2.RootVisual is FrameworkElement root2)
            {
                root2.UpdateLayout();
                int pw = (int)Math.Ceiling(root2.ActualWidth), ph = (int)Math.Ceiling(Math.Min(root2.ActualHeight, 900));
                var rtb = new RenderTargetBitmap(pw * 2, ph * 2, 192, 192, PixelFormats.Pbgra32);
                rtb.Render(root2);
                ScreenGrab.SavePng(rtb, Path.Combine(dir, "clip-page.png"));
                Say($"clip page rendered: rows={ClipList.Children.Count}");
            }
        }
        catch (Exception ex) { Say("FAILED: " + ex); }
        finally { ClipboardStore.FolderOverride = null; File.WriteAllLines(file, log); }
    }
}
#endif