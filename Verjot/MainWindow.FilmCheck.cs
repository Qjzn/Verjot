#if DEBUG
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using DynamicIsland.Services;

namespace DynamicIsland;

/// <summary>
/// Test run <c>--run film &lt;dir&gt;</c>: the 30-second product film — 900 lossless PNGs at 1920×1080, 30 fps,
/// nine beats: the pill, notices, the clipboard, the sticky sheet, a meeting, a download in progress, the two
/// themes, the tab slide, and the title. Every beat is captured once as a settled still of the real window;
/// the frames between are composed here with camera moves, cross-fades, captions, beat labels and a cursor.
/// </summary>
public partial class MainWindow
{
    private const int FilmW = 1920, FilmH = 1080, Fps = 30, FilmSeconds = 30;

    private string? _filmDir;
    private BitmapSource? _pCompact, _pNotify, _pClip, _pMeeting, _pLight, _pNotes;
    private readonly List<BitmapSource> _pProgress = [];
    private BitmapSource? _stickyCard;

    private async Task FilmRunAsync(string dir)
    {
        Directory.CreateDirectory(dir);
        _filmDir = dir;
        var log = new List<string>();
        void Say(string s) { log.Add(s); try { File.WriteAllLines(Path.Combine(dir, "film.txt"), log); } catch { } }
        try
        {
            Settings.ReadOnly = true;
            NoClickOutside = true;
            _settings.MirrorNotifications = false;
            _settings.SmartIsland = false;
            _settings.RestMode = "always";
            ApplyRestMode();
            if (_hidden) ShowIsland();
            _pinnedOpen = true;

            _clips.Clear();
            _clips.Add(new ClipItem("https://github.com/Qjzn/Verjot/releases/tag/v1.0.0", null, null, DateTime.Now, ""));
            _clips.Add(new ClipItem(null, null, new[] { @"C:\报告\会议纪要.docx", @"C:\报告\数据.xlsx" }, DateTime.Now));
            _clips.Add(new ClipItem("评审结论：交互再顺一点，图片要能直接粘贴", null, null, DateTime.Now, ""));
            _clips.Insert(0, new ClipItem(null, MakeThumb(480, 300), null, DateTime.Now, "截图.png"));
            _clips.Insert(0, new ClipItem("下周一定稿：把灵动岛的交互再做顺一点", null, null, DateTime.Now, ""));

            var wecom = AppLogo(@"C:\Users\Admin\AppData\Roaming\Tencent\WXWork\upgrade\WXWork.exe");
            var wechat = AppLogo(@"C:\Users\Admin\AppData\Roaming\Tencent\xwechat\update\patch\4.2.1.11\Weixin.exe");
            var chrome = AppLogo(@"C:\Program Files\Google\Chrome\Application\chrome.exe");
            var typora = AppLogo(@"C:\Users\Admin\AppData\Local\Programs\Typora\Typora.exe");
            Say($"logos: wecom={wecom != null} wechat={wechat != null} chrome={chrome != null} typora={typora != null}");
            _alerts.Add(new Notice { Id = 910001, Sender = new Sender { Name = "企业微信", Source = NoticeSource.WeCom, Logo = wecom }, Title = "产品评审改到 15:30", Body = "张伟：会议室 3F-东，材料已上传", At = DateTime.Now.AddMinutes(-6) });
            _alerts.Add(new Notice { Id = 910002, Sender = new Sender { Name = "微信", Source = NoticeSource.WeChat, Logo = wechat }, Title = "项目群 · 3 条新消息", Body = "李工 @你 看一下接口文档", At = DateTime.Now.AddMinutes(-14) });
            _alerts.Add(new Notice { Id = 910003, Sender = new Sender { Name = "Chrome", Logo = chrome }, Title = "下载完成", Body = "Verjot-1.0.0.0.zip · 75.6 MB", At = DateTime.Now.AddMinutes(-23) });
            _alerts.Add(new Notice { Id = 910004, Sender = new Sender { Name = "Typora", Logo = typora }, Title = "文档已保存", Body = "评审纪要.md", At = DateTime.Now.AddMinutes(-31) });

            SetMode(Mode.Compact);
            await Settle(1300);
            _pCompact = Crop(GrabRoot());
            Say("compact " + Size(_pCompact));

            SetMode(Mode.Expanded);
            TabClip.IsChecked = true;          // a real switch: the notify tab is already the default
            await Task.Delay(500);
            TabNotify.IsChecked = true;
            await Settle(1600);
            NotifyStatus.Visibility = Visibility.Collapsed;   // a config warning would read as a defect in the film
            await Task.Delay(500);
            Say($"notify page: vis={NotifyPage.Visibility} items={_alerts.Items.Count} listKids={NotifyList.Children.Count}");
            _pNotify = Crop(GrabRoot());
            Say("notify " + Size(_pNotify));

            TabClip.IsChecked = true;
            await Settle(1600);
            _pClip = Crop(GrabRoot());
            Say("clip " + Size(_pClip));

            TabNotes.IsChecked = true;
            await Settle(1600);
            _pNotes = Crop(GrabRoot());
            Say("notes " + Size(_pNotes));

            TabMeeting.IsChecked = true;
            await Settle(1400);
            MeetState.Text = "录音中";
            MeetStartButton.Content = "结束";
            MeetStartButton.Style = (Style)FindResource("DangerPill");
            MeetRing.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty, "Danger");
            MeetWave.Drive(() => ((float)(0.35 + 0.4 * Math.Abs(Math.Sin(Environment.TickCount / 260.0))), 0f));
            await Settle(1000);
            _pMeeting = Crop(GrabRoot());
            MeetWave.Cease();
            Say("meeting " + Size(_pMeeting));

            // the light theme, on the clipboard page
            TabClip.IsChecked = true;
            await Settle(1200);
            ToggleTheme();
            await Settle(1500);
            _pLight = Crop(GrabRoot());
            Say("light " + Size(_pLight));
            ToggleTheme();
            await Settle(1000);

            // the download, three moments
            SetMode(Mode.Compact);
            await Settle(800);
            foreach (int percent in new[] { 18, 57, 93 })
            {
                _progress.Demo("Chrome", percent);
                await Settle(900);
                _pProgress.Add(Crop(GrabRoot())!);
            }
            _progress.Demo(null, 0);
            Say("progress frames " + _pProgress.Count);

            EnsureSticky();
            OpenStickyNote();
            for (int i = 0; i < 40 && (_sticky == null || !_sticky.EditorReady); i++) await Task.Delay(150);
            if (_sticky != null && _sticky.EditorReady)
            {
                _sticky.FilmSetText("评审要点：\n1. 岛体再轻一点，常驻控制在 70MB 以内\n2. 剪贴板里的图片要能直接粘回去\n3. 会议录完自动归档，文件名带日期\n4. 通知用应用自己的 logo\n");
                await Task.Delay(900);
                _stickyCard = GrabWindow(_sticky, 1.0);
                if (_stickyCard != null)
                {
                    try
                    {
                        var paper = new CroppedBitmap(_stickyCard, new Int32Rect(1, 48, Math.Max(1, _stickyCard.PixelWidth - 2), Math.Max(1, _stickyCard.PixelHeight - 100)));
                        paper.Freeze();
                        _stickyCard = paper;
                    }
                    catch { }
                }
                Say("sticky " + Size(_stickyCard));
                _sticky.Hide();
            }
            _alerts.Clear(null);
            SetMode(Mode.Compact);
            await Settle(800);

            var beats = new (double To, string Tag, string L1, string L2)[]
            {
                (2.6, "01 / 灵动岛", "你的桌面，", "缺一块会呼吸的地方"),
                (5.4, "02 / 通知", "通知来了，", "看一眼就够"),
                (8.6, "03 / 剪贴板", "复制过的东西，", "永远找得回来"),
                (11.6, "04 / 速记", "灵感来了，", "30 秒写完"),
                (15.0, "05 / 会议", "开会不用记，", "它替你录好"),
                (18.4, "06 / 任务进度", "复制 · 下载 · 解压，", "都在岛上看着"),
                (21.8, "07 / 主题", "深色亮色，", "都好看"),
                (25.4, "08 / 轻量", "常驻只占 70MB，", "轻到忘了它的存在"),
                (30.0, "岛记", "安静，但一直在", "所有数据只在本机"),
            };

            var sw = Stopwatch.StartNew();
            int frames = Fps * FilmSeconds;
            for (int f = 0; f < frames; f++)
            {
                double t = f / (double)Fps;
                int beat = 0;
                while (beat < beats.Length - 1 && t >= beats[beat].To) beat++;
                double from = beat == 0 ? 0 : beats[beat - 1].To;
                double to = beats[beat].To;
                double p = Math.Min(1, Math.Max(0, (t - from) / (to - from)));
                var (tag, l1, l2) = (beats[beat].Tag, beats[beat].L1, beats[beat].L2);

                double capAlpha = Math.Max(0, Math.Min(1, Math.Min((t - from) / 0.3, (to - t) / 0.3)));
                double titleAlpha = beat == 8 ? Math.Min(1, Math.Max(0, (t - 25.4 - 0.3) / 0.8)) : 0;

                BitmapSource? shot;
                switch (beat)
                {
                    case 0: shot = _pCompact; break;
                    case 1: shot = _pNotify; break;
                    case 2: shot = _pClip; break;
                    case 3: shot = _pNotify; break;
                    case 4: shot = _pMeeting; break;
                    case 5:
                        {
                            double q = p * 3;
                            int i = Math.Min(2, (int)q);
                            shot = _pProgress.Count > i ? _pProgress[i] : _pCompact;
                            break;
                        }
                    case 6: shot = p > 0.5 ? _pLight : _pClip; break;
                    case 7: shot = p < 0.5 ? _pNotes : _pClip; break;
                    default: shot = _pCompact; break;
                }

                double stickyRise = beat == 3 ? Math.Min(1, Math.Max(0, (t - from) / 0.5)) * Math.Max(0, Math.Min(1, (to - t) / 0.4)) : 0;
                BitmapSource? sticky = beat == 3 ? _stickyCard : null;

                Compose(f, shot, sticky, stickyRise, p, tag, l1, l2, capAlpha, t, titleAlpha, beat);
                if (f % 90 == 0) Say($"frame {f} t={t:0.0}s beat={beat}");
            }
            Say($"done: {frames} frames in {sw.Elapsed.TotalSeconds:0}s");
        }
        catch (Exception ex) { Say("FAILED: " + ex); }
        finally { File.WriteAllLines(Path.Combine(dir, "film.txt"), log); }
    }


    [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    private static extern uint PrivateExtractIcons(string file, int index, int cx, int cy, IntPtr[] icons, uint[] ids, uint count, uint flags);
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool DestroyIcon(IntPtr icon);

    /// <summary>The application's own icon, at 256 px when the exe carries one — a notice wears the real logo.</summary>
    private static BitmapSource? AppLogo(string exe)
    {
        try
        {
            if (!File.Exists(exe)) return null;
            var handles = new IntPtr[1];
            var ids = new uint[1];
            uint got = PrivateExtractIcons(exe, 0, 256, 256, handles, ids, 1, 0);
            if (got == 0 || handles[0] == IntPtr.Zero) return null;
            try
            {
                using var icon = System.Drawing.Icon.FromHandle(handles[0]);
                using var bmp = icon.ToBitmap();
                using var ms = new MemoryStream();
                bmp.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
                ms.Position = 0;
                var image = new BitmapImage();
                image.BeginInit();
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.StreamSource = ms;
                image.EndInit();
                image.Freeze();
                return image;
            }
            finally { DestroyIcon(handles[0]); }
        }
        catch { return null; }
    }


    /// <summary>Keeps only the painted part of a still (the window is mostly transparent): a tall page
    /// then sits where the layout wants it instead of pushing the captions off the frame.</summary>
    private static BitmapSource? Crop(BitmapSource? source)
    {
        if (source == null) return null;
        try
        {
            int w = source.PixelWidth, h = source.PixelHeight, stride = w * 4;
            var pixels = new byte[stride * h];
            source.CopyPixels(pixels, stride, 0);
            int minX = w, minY = h, maxX = -1, maxY = -1;
            for (int y = 0; y < h; y += 2)
            {
                int row = y * stride;
                for (int x = 0; x < w; x += 2)
                {
                    if (pixels[row + x * 4 + 3] > 8)
                    {
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
                }
            }
            if (maxX <= minX || maxY <= minY) return source;
            minX = Math.Max(0, minX - 8); minY = Math.Max(0, minY - 8);
            maxX = Math.Min(w - 1, maxX + 8); maxY = Math.Min(h - 1, maxY + 8);
            var box = new Int32Rect(minX, minY, maxX - minX + 1, maxY - minY + 1);
            var cropped = new CroppedBitmap(source, box);
            cropped.Freeze();
            return cropped;
        }
        catch { return source; }
    }


    /// <summary>Test run <c>--run shoot &lt;dir&gt;</c>: the clean product stills for the Remotion film —
    /// transparent background, 2×, cropped to the painted pixels, with a manifest of sizes.</summary>
    private async Task ShootRunAsync(string dir)
    {
        Directory.CreateDirectory(dir);
        var log = new List<string>();
        void Say(string s) { log.Add(s); try { File.WriteAllLines(Path.Combine(dir, "shoot.txt"), log); } catch { } }
        var manifest = new List<string> { "{" };
        void Save(string name, BitmapSource? shot)
        {
            if (shot == null) { Say(name + ": none"); return; }
            ScreenGrab.SavePng(shot, Path.Combine(dir, name + ".png"));
            manifest.Add($"  \"{name}\": {{\"w\": {shot.PixelWidth}, \"h\": {shot.PixelHeight}}},");
            Say($"{name}: {shot.PixelWidth}x{shot.PixelHeight}");
        }
        try
        {
            Settings.ReadOnly = true;
            NoClickOutside = true;
            _settings.MirrorNotifications = false;
            _settings.SmartIsland = false;
            _settings.RestMode = "always";
            ApplyRestMode();
            if (_hidden) ShowIsland();
            _pinnedOpen = true;

            _alerts.Clear(null);
            _settings.MirrorNotifications = false;   // no live toast while the pill is being shot
            ToastView.Visibility = Visibility.Collapsed;   // the pill is shot bare: the toast layer would cover it
            _clips.Clear();
            _clips.Add(new ClipItem("https://github.com/Qjzn/Verjot/releases/tag/v1.0.0", null, null, DateTime.Now, ""));
            _clips.Add(new ClipItem(null, null, new[] { @"C://报告//会议纪要.docx", @"C://报告//数据.xlsx" }, DateTime.Now));
            _clips.Add(new ClipItem("评审结论：交互再顺一点，图片要能直接粘贴", null, null, DateTime.Now, ""));
            _clips.Insert(0, new ClipItem(null, MakeThumb(480, 300), null, DateTime.Now, "截图.png"));
            _clips.Insert(0, new ClipItem("下周一定稿：把灵动岛的交互再做顺一点", null, null, DateTime.Now, ""));

            Save("app-wecom", AppLogo(@"C://Users//Admin//AppData//Roaming//Tencent//WXWork//upgrade//WXWork.exe"));
            Save("app-wechat", AppLogo(@"C://Users//Admin//AppData//Roaming//Tencent//xwechat//update//patch//4.2.1.11//Weixin.exe"));
            Save("app-chrome", AppLogo(@"C://Program Files//Google//Chrome//Application//chrome.exe"));

            _settings.PillClock = "time";   // the pill shows a real clock in the film, not a counter
            SetMode(Mode.Compact);
            await Settle(600);
            // wait out any toast that was already on screen, so the pill is shot bare
            for (int i = 0; i < 30 && ToastView.Visibility == Visibility.Visible; i++) await Task.Delay(200);
            await Settle(900);
            CompactTime.Text = DateTime.Now.ToString("HH:mm");   // a real clock, not this session's counter
            await Task.Delay(40);
            Save("pill", Crop(GrabHi()));

            // the key pills: Caps Lock and the volume level, posed through the app's own overlay
            CompactTime.Text = DateTime.Now.ToString("HH:mm");
            ShowKeyPill("", "Caps Lock 已开启", "大小写已切换", System.Windows.Media.Color.FromRgb(0xFF, 0x9F, 0x0A));
            await Task.Delay(700);
            Save("pill-caps", Crop(GrabHi()));
            await Task.Delay(1600);
            ShowKeyPill("\uE995", "音量", "62%", null, 0.62, "volume");
            await Task.Delay(700);
            Save("pill-volume", Crop(GrabHi()));
            await Task.Delay(1600);
            _settings.MirrorNotifications = true;
            _alerts.Add(new Notice { Id = 920001, Sender = new Sender { Name = "企业微信", Source = NoticeSource.WeCom, Logo = AppLogo(@"C://Users//Admin//AppData//Roaming//Tencent//WXWork//upgrade//WXWork.exe") }, Title = "产品评审改到 15:30", Body = "张伟：会议室 3F-东", At = DateTime.Now.AddMinutes(-6) });
            _alerts.Add(new Notice { Id = 920002, Sender = new Sender { Name = "微信", Source = NoticeSource.WeChat, Logo = AppLogo(@"C://Users//Admin//AppData//Roaming//Tencent//xwechat//update//patch//4.2.1.11//Weixin.exe") }, Title = "项目群 · 3 条新消息", Body = "李工 @你 看一下接口文档", At = DateTime.Now.AddMinutes(-14) });
            _alerts.Add(new Notice { Id = 920003, Sender = new Sender { Name = "Chrome", Logo = AppLogo(@"C://Program Files//Google//Chrome//Application//chrome.exe") }, Title = "下载完成", Body = "Verjot-1.0.0.0.zip · 75.6 MB", At = DateTime.Now.AddMinutes(-23) });


            SetMode(Mode.Expanded);
            TabClip.IsChecked = true;
            await Task.Delay(500);
            TabNotify.IsChecked = true;
            await Settle(1500);
            NotifyStatus.Visibility = Visibility.Collapsed;
            await Task.Delay(400);
            Save("notify", Crop(GrabRoot()));

            TabClip.IsChecked = true;
            await Settle(1500);
            Save("clip", Crop(GrabRoot()));

            TabMeeting.IsChecked = true;
            await Settle(1400);
            MeetState.Text = "录音中";
            MeetStartButton.Content = "结束";
            MeetStartButton.Style = (Style)FindResource("DangerPill");
            MeetRing.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty, "Danger");
            MeetWave.Drive(() => ((float)(0.35 + 0.4 * Math.Abs(Math.Sin(Environment.TickCount / 260.0))), 0f));
            await Settle(1000);
            Save("meeting", Crop(GrabRoot()));
            MeetWave.Cease();

            TabClip.IsChecked = true;
            await Settle(1200);
            ToggleTheme();
            await Settle(1500);
            Save("clip-light", Crop(GrabRoot()));
            ToggleTheme();
            await Settle(900);

            SetMode(Mode.Compact);
            await Settle(800);
            int k = 0;
            foreach (int percent in new[] { 18, 57, 93 })
            {
                _progress.Demo("Chrome", percent);
                await Settle(900);
                Save("progress" + (++k), Crop(GrabRoot()));
            }
            _progress.Demo(null, 0);

            EnsureSticky();
            OpenStickyNote();
            for (int i = 0; i < 40 && (_sticky == null || !_sticky.EditorReady); i++) await Task.Delay(150);
            if (_sticky != null && _sticky.EditorReady)
            {
                _sticky.FilmSetText("评审要点：\n1. 岛体再轻一点，常驻 70MB 以内\n2. 剪贴板里的图片要能直接粘回去\n3. 会议录完自动归档，文件名带日期\n4. 通知用应用自己的 logo\n");
                await Task.Delay(900);
                var card = GrabWindow(_sticky, 1.0);
                if (card != null)
                {
                    try
                    {
                        var paper = new CroppedBitmap(card, new Int32Rect(1, 48, Math.Max(1, card.PixelWidth - 2), Math.Max(1, card.PixelHeight - 100)));
                        paper.Freeze();
                        card = paper;
                    }
                    catch { }
                }
                Save("sticky", card);
                _sticky.Hide();
            }
            SetMode(Mode.Compact);
            await Task.Delay(500);
            manifest[^1] = manifest[^1].TrimEnd(',');
            manifest.Add("}");
            File.WriteAllLines(Path.Combine(dir, "manifest.json"), manifest);
            Say("done");
        }
        catch (Exception ex) { Say("FAILED: " + ex); }
        finally { File.WriteAllLines(Path.Combine(dir, "shoot.txt"), log); }
    }


    /// <summary>Test run <c>--run states &lt;dir&gt;</c>: the island's real states, captured at 4× —
    /// compact with the live character, a toast, the emoji reactions, and the expanded panel.</summary>
    private async Task StatesRunAsync(string dir)
    {
        Directory.CreateDirectory(dir);
        var log = new List<string>();
        void Say(string s) { log.Add(s); try { File.WriteAllLines(Path.Combine(dir, "states.txt"), log); } catch { } }
        async Task Shot(string name)
        {
            await Settle(500);
            CompactTime.Text = DateTime.Now.ToString("HH:mm");
            await Task.Delay(60);
            ScreenGrab.SavePng(Crop(GrabHi())!, Path.Combine(dir, name + ".png"));
            Say(name);
        }
        try
        {
            Settings.ReadOnly = true;
            NoClickOutside = true;
            _settings.MirrorNotifications = true;
            _settings.SmartIsland = false;
            _settings.Sounds = false;
            _settings.PillClock = "time";
            _settings.DarkTheme = true;
            _settings.LiquidWaves = true;
            ApplyTheme();
            ApplyLook();
            _settings.RestMode = "always";
            ApplyRestMode();
            if (_hidden) ShowIsland();
            _pinnedOpen = true;

            var wecom = AppLogo(@"C://Users//Admin//AppData//Roaming//Tencent//WXWork//upgrade//WXWork.exe");
            var wechat = AppLogo(@"C://Users//Admin//AppData//Roaming//Tencent//xwechat//update//patch//4.2.1.11//Weixin.exe");
            var chrome = AppLogo(@"C://Program Files//Google//Chrome//Application//chrome.exe");

            // ── 灌满数据：4 条通知、4 条剪贴、1 条速记、1 个进度
            _alerts.Clear(null);
            _alerts.Add(new Notice { Id = 970001, Sender = new Sender { Name = "企业微信", Source = NoticeSource.WeCom, Logo = wecom }, Title = "产品评审改到 15:30", Body = "张伟：会议室 3F-东", At = DateTime.Now });
            _alerts.Add(new Notice { Id = 970002, Sender = new Sender { Name = "企业微信", Source = NoticeSource.WeCom, Logo = wecom }, Title = "李工 @了你", Body = "接口文档我看完了，有两条注释要补", At = DateTime.Now.AddMinutes(-4) });
            _alerts.Add(new Notice { Id = 970003, Sender = new Sender { Name = "微信", Source = NoticeSource.WeChat, Logo = wechat }, Title = "项目群 · 3 条新消息", Body = "王敏：评审材料我传到群文件了", At = DateTime.Now.AddMinutes(-7) });
            _alerts.Add(new Notice { Id = 970004, Sender = new Sender { Name = "Chrome", Source = NoticeSource.Other, Logo = chrome }, Title = "素材包.zip 已下载", Body = "48.2 MB · 双击打开", At = DateTime.Now.AddMinutes(-12) });

            _clips.Clear();
            _clips.Add(new ClipItem("下周一定稿：把灵动岛的交互再做顺一点", null, null, DateTime.Now, ""));
            _clips.Add(new ClipItem(null, MakeThumb(480, 300), null, DateTime.Now.AddMinutes(-3), "截图.png"));
            _clips.Add(new ClipItem("https://github.com/Qjzn/Verjot/releases/tag/v1.0.0", null, null, DateTime.Now.AddMinutes(-8), ""));
            _clips.Add(new ClipItem(null, null, new[] { @"C://报告//会议纪要.docx", @"C://报告//数据.xlsx" }, DateTime.Now.AddMinutes(-15)));

            _progress.Demo("Chrome", 62);

            // ── 拍：收起（眼睛在）
            SetMode(Mode.Compact);
            await Task.Delay(1400);
            await Shot("compact");

            // ── 拍：单条 Toast
            await Settle(400);
            await Shot("toast1");

            // ── 拍：表情两连
            Character.Emote(DynamicIsland.Views.Emotion.Surprised);
            await Task.Delay(450);
            await Shot("emote-surprised");
            await Task.Delay(2300);
            Character.Emote(DynamicIsland.Views.Emotion.Laugh);
            await Task.Delay(450);
            await Shot("emote-laugh");
            await Task.Delay(2300);

            // ── 拍：展开 · 通知页（带 4 条真实通知）
            SetMode(Mode.Expanded);
            TabNotify.IsChecked = false;      // already checked: re-toggling fires Checked, which reveals the page
            await Task.Delay(80);
            TabNotify.IsChecked = true;
            for (int i = 0; i < 14 && NotifyPage.Visibility != Visibility.Visible; i++) await Task.Delay(100);
            await Task.Delay(2500);
            Say($"notify page={NotifyPage.Visibility} alerts={_alerts.Items.Count} unread={_alerts.Unread} mode={_mode}");
            await Shot("expanded-notify");

            // ── 拍：展开 · 剪贴板页（4 条）
            TabClip.IsChecked = true;
            await Task.Delay(1100);
            await Shot("expanded-clip");

            // ── 拍：展开 · 速记页（有内容）
            TabNotes.IsChecked = true;
            await Task.Delay(1100);
            await Shot("expanded-note");

            // ── 拍：展开 · 会议页
            TabMeeting.IsChecked = true;
            await Task.Delay(1100);
            await Shot("expanded-meeting");

            // ── 拍：设置页（浅色）与切到深色之后
            TabSettings.IsChecked = false; await Task.Delay(60); TabSettings.IsChecked = true;
            await Task.Delay(1400);
            await Shot("settings-light");
            DarkSwitch_Click(DarkSwitch, new RoutedEventArgs());
            await Task.Delay(1500);
            await Shot("settings-dark");

            // ── 拍：Toast · 剪贴板 / 进度 / 会议（岛上的实时状态）
            TabClip.IsChecked = true;
            await Task.Delay(800);
            SetMode(Mode.Compact);
            await Task.Delay(700);
            await Shot("toast-clip");
            _progress.Demo("Chrome", 84);
            await Task.Delay(500);
            await Shot("toast-progress");
            SetMode(Mode.Compact);
            await Task.Delay(600);
            await Shot("compact-2");
        }
        catch (Exception ex) { Say("FAILED " + ex); }
        finally { File.WriteAllLines(Path.Combine(dir, "states.txt"), log); }
    }

    private static string Size(BitmapSource? b) => b == null ? "none" : b.PixelWidth + "x" + b.PixelHeight;

    private async Task Settle(int ms)
    {
        await Task.Delay(ms);
        for (int i = 0; i < 30 && !(_w.IsSettled && _h.IsSettled); i++) await Task.Delay(60);
        Island.UpdateLayout();
        await Task.Delay(350);
        Island.UpdateLayout();
    }

    /// <summary>4× — the pill is shown large in the film, and a 2× still would soften.</summary>
    private BitmapSource? GrabHi()
    {
        try
        {
            if (PresentationSource.FromVisual(Island) is System.Windows.Interop.HwndSource src && src.RootVisual is FrameworkElement root)
            {
                root.UpdateLayout();
                return Grab(root, 4.0);
            }
        }
        catch { }
        return Grab(Island, 4.0);
    }

    private BitmapSource? GrabRoot()
    {
        try
        {
            if (PresentationSource.FromVisual(Island) is System.Windows.Interop.HwndSource src && src.RootVisual is FrameworkElement root)
            {
                root.UpdateLayout();
                return Grab(root, 2.0);
            }
        }
        catch { }
        return Grab(Island, 2.0);
    }

    private static BitmapSource Grab(FrameworkElement element, double scale)
    {
        int w = Math.Max(1, (int)Math.Ceiling(element.ActualWidth * scale));
        int h = Math.Max(1, (int)Math.Ceiling(element.ActualHeight * scale));
        var rtb = new RenderTargetBitmap(w, h, 96 * scale, 96 * scale, PixelFormats.Pbgra32);
        rtb.Render(element);
        rtb.Freeze();
        return rtb;
    }

    private static BitmapSource? GrabWindow(System.Windows.Forms.Form form, double scale)
    {
        try
        {
            using var bmp = new System.Drawing.Bitmap(
                Math.Max(1, (int)(form.Width * scale)), Math.Max(1, (int)(form.Height * scale)));
            form.DrawToBitmap(bmp, new System.Drawing.Rectangle(0, 0, bmp.Width, bmp.Height));
            using var ms = new MemoryStream();
            bmp.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
            ms.Position = 0;
            var frame = new BitmapImage();
            frame.BeginInit();
            frame.CacheOption = BitmapCacheOption.OnLoad;
            frame.StreamSource = ms;
            frame.EndInit();
            frame.Freeze();
            return frame;
        }
        catch { return null; }
    }

    private static BitmapSource MakeThumb(int w, int h)
    {
        var dv = new DrawingVisual();
        using (var dc = dv.RenderOpen())
        {
            var brush = new LinearGradientBrush(Color.FromRgb(0x3A, 0x2A, 0x52), Color.FromRgb(0xB8, 0x5A, 0x2A), 25);
            dc.DrawRectangle(brush, null, new Rect(0, 0, w, h));
            dc.DrawEllipse(new SolidColorBrush(Color.FromArgb(0x66, 0xFF, 0xD9, 0x8A)), null, new Point(w * 0.72, h * 0.34), w * 0.16, w * 0.16);
        }
        var rtb = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
        rtb.Render(dv);
        rtb.Freeze();
        return rtb;
    }

    private static readonly Typeface Face = new(new FontFamily("Microsoft YaHei UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
    private static readonly Typeface Light = new(new FontFamily("Microsoft YaHei UI"), FontStyles.Normal, FontWeights.Light, FontStretches.Normal);

    private static FormattedText Ft(string s, double size, Brush brush, Typeface face)
        => new(s, System.Globalization.CultureInfo.GetCultureInfo("zh-CN"), FlowDirection.LeftToRight, face, size, brush, 1.0)
        { TextAlignment = TextAlignment.Left };

    private void Compose(int frame, BitmapSource? shot, BitmapSource? sticky, double stickyRise, double progress,
        string tag, string line1, string line2, double capAlpha, double t, double titleAlpha, int beat)
    {
        var dv = new DrawingVisual();
        using (var dc = dv.RenderOpen())
        {
            var bg = new LinearGradientBrush(Color.FromRgb(0x0B, 0x0E, 0x15), Color.FromRgb(0x1B, 0x23, 0x31), 90);
            dc.DrawRectangle(bg, null, new Rect(0, 0, FilmW, FilmH));

            var dot = new SolidColorBrush(Color.FromArgb(0x14, 0xFF, 0xFF, 0xFF));
            for (int y = 40; y < FilmH; y += 48)
                for (int x = 40; x < FilmW; x += 48)
                    dc.DrawRectangle(dot, null, new Rect(x, y, 2, 2));

            var glow = new RadialGradientBrush(Color.FromArgb(0x46, 0x6F, 0xA8, 0xFF), Color.FromArgb(0, 0x0B, 0x0E, 0x15));
            dc.DrawEllipse(glow, null, new Point(FilmW / 2.0, 210), 860, 360);

            if (shot != null)
            {
                double push = 1.0 + 0.03 * progress;
                double cap = 700;                                        // the band reserved for the product
                double fit = Math.Min(1.0, cap / shot.PixelHeight);
                double w = shot.PixelWidth * push * fit, h = shot.PixelHeight * push * fit;
                double fade = beat == 8 ? Math.Max(0.12, 1 - (t - 25.7) / 1.0) : beat == 3 ? 0.0 : 1;
                dc.PushOpacity(fade);
                dc.DrawImage(shot, new Rect(FilmW / 2.0 - w / 2.0, 56 - (push - 1) * 40, w, h));
                dc.Pop();
            }

            if (capAlpha > 0 && beat != 8)
            {
                var accent = new SolidColorBrush(Color.FromArgb((byte)(210 * capAlpha), 0x7F, 0xB2, 0xFF));
                var label = Ft(tag, 24, accent, Light);
                dc.DrawText(label, new Point(84, 84));
                dc.DrawLine(new Pen(new SolidColorBrush(Color.FromArgb((byte)(90 * capAlpha), 0x7F, 0xB2, 0xFF)), 2), new Point(84, 122), new Point(130, 122));
            }

            if (sticky != null && stickyRise > 0)
            {
                double ease = 1 - Math.Pow(1 - stickyRise, 3);
                double fit = Math.Min(1.6, 430.0 / sticky.PixelHeight);        // the paper, never over the captions
                double sw = sticky.PixelWidth * fit, sh = sticky.PixelHeight * fit;
                double x = FilmW / 2.0 - sw / 2.0, y = 150 + 60 * (1 - ease);
                dc.PushOpacity(ease);
                dc.DrawRoundedRectangle(new SolidColorBrush(Color.FromArgb(0x55, 0, 0, 0)), null,
                    new Rect(x + 14, y + 18, sw, sh), 26, 26);
                dc.DrawImage(sticky, new Rect(x, y, sw, sh));
                dc.Pop();
            }

            if (capAlpha > 0 && line1.Length > 0)
            {
                var brush = new SolidColorBrush(Color.FromArgb((byte)(255 * capAlpha), 0xF3, 0xF6, 0xFB));
                if (line2.Length > 0)
                {
                    var t1 = Ft(line1, 40, brush, Face);
                    dc.DrawText(t1, new Point((FilmW - t1.Width) / 2, 792));
                    var t2 = Ft(line2, 58, brush, Face);
                    dc.DrawText(t2, new Point((FilmW - t2.Width) / 2, 854));
                }
                else
                {
                    var t1 = Ft(line1, 58, brush, Face);
                    dc.DrawText(t1, new Point((FilmW - t1.Width) / 2, 854));
                }
            }

            if (titleAlpha > 0)
            {
                var white = new SolidColorBrush(Color.FromArgb((byte)(255 * titleAlpha), 0xF7, 0xF9, 0xFC));
                var accent = new SolidColorBrush(Color.FromArgb((byte)(255 * titleAlpha), 0x7F, 0xB2, 0xFF));
                var name = Ft("岛记", 150, white, Face);
                dc.DrawText(name, new Point((FilmW - name.Width) / 2, 372));
                var sub = Ft("轻量 · 高效 · 顺滑", 42, accent, Light);
                dc.DrawText(sub, new Point((FilmW - sub.Width) / 2, 574));
                var foot = Ft("v" + System.Reflection.Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) + "   ·   轻量高效 · 所有数据只在本机", 26,
                    new SolidColorBrush(Color.FromArgb((byte)(180 * titleAlpha), 0xCB, 0xD5, 0xE2)), Light);
                dc.DrawText(foot, new Point((FilmW - foot.Width) / 2, 652));
            }

            double rail = FilmW - 160;
            dc.DrawRectangle(new SolidColorBrush(Color.FromArgb(0x22, 0xFF, 0xFF, 0xFF)), null, new Rect(80, FilmH - 46, rail, 2));
            dc.DrawRectangle(new SolidColorBrush(Color.FromArgb(0xAA, 0x7F, 0xB2, 0xFF)), null, new Rect(80, FilmH - 46, rail * (t / 30.0), 2));

            DrawCursor(dc, t);
        }
        var rtb = new RenderTargetBitmap(FilmW, FilmH, 96, 96, PixelFormats.Pbgra32);
        rtb.Render(dv);
        ScreenGrab.SavePng(rtb, Path.Combine(_filmDir!, $"f{frame:0000}.png"));
    }

    /// <summary>A real arrow pointer with a soft shadow and a click ripple.</summary>
    private static void DrawCursor(DrawingContext dc, double t)
    {
        var (cx, cy, press) = CursorAt(t);
        if (cx <= 0) return;
        var arrow = new StreamGeometry();
        using (var g = arrow.Open())
        {
            g.BeginFigure(new Point(cx, cy), true, true);
            g.LineTo(new Point(cx, cy + 27), true, false);
            g.LineTo(new Point(cx + 7.5, cy + 19.5), true, false);
            g.LineTo(new Point(cx + 12.5, cy + 30), true, false);
            g.LineTo(new Point(cx + 17.5, cy + 28), true, false);
            g.LineTo(new Point(cx + 12.5, cy + 18), true, false);
            g.LineTo(new Point(cx + 21.5, cy + 17.5), true, false);
        }
        arrow.Freeze();
        dc.PushTransform(new TranslateTransform(2.5, 3));
        dc.DrawGeometry(new SolidColorBrush(Color.FromArgb(0x33, 0, 0, 0)), null, arrow);
        dc.Pop();
        dc.DrawGeometry(Brushes.White, new Pen(new SolidColorBrush(Color.FromRgb(0x14, 0x18, 0x22)), 1.6), arrow);
        if (press > 0.02)
            dc.DrawEllipse(null, new Pen(new SolidColorBrush(Color.FromArgb((byte)(200 * press), 0x7F, 0xB2, 0xFF)), 3),
                new Point(cx + 4, cy + 6), 10 + 32 * (1 - press), 10 + 32 * (1 - press));
    }

    private static (double X, double Y, double Press) CursorAt(double t)
    {
        (double X, double Y) from, to; double a;
        if (t < 0.8) return (0, 0, 0);
        if (t < 2.4) { from = (1480, 820); to = (980, 150); a = (t - 0.8) / 1.4; }
        else if (t < 5.2) { from = (980, 150); to = (1010, 260); a = (t - 2.4) / 1.6; }
        else if (t < 8.4) { from = (1010, 260); to = (890, 330); a = (t - 5.2) / 1.6; }
        else if (t < 11.4) { from = (890, 330); to = (1230, 470); a = (t - 8.4) / 1.6; }
        else if (t < 14.8) { from = (1230, 470); to = (1080, 360); a = (t - 11.4) / 1.6; }
        else if (t < 18.2) { from = (1080, 360); to = (1010, 200); a = (t - 14.8) / 1.6; }
        else if (t < 21.6) { from = (1010, 200); to = (1460, 300); a = (t - 18.2) / 1.6; }
        else if (t < 25.2) { from = (1460, 300); to = (1180, 250); a = (t - 21.6) / 1.6; }
        else if (t < 28.6) { from = (1180, 250); to = (1010, 620); a = (t - 25.2) / 1.8; }
        else return (0, 0, 0);
        a = Math.Min(1, Math.Max(0, a));
        double ease = a * a * (3 - 2 * a);
        double click = 1 - Math.Min(1, Math.Abs(a - 0.85) / 0.12);
        return (from.X + (to.X - from.X) * ease, from.Y + (to.Y - from.Y) * ease, Math.Max(0, click));
    }
}
#endif