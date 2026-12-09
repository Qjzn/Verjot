using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using DynamicIsland.Services;

namespace DynamicIsland;

/// <summary>
/// The update card in Settings, and the one toast that announces a newer version.
///
/// The upgrade itself was never the problem — a newer installer simply replaces the old install in place,
/// settings and notes stay. The problem was that finding that file meant opening GitHub. So this file only
/// does the finding: check, tell, and start the downloaded setup with /SILENT /RELAUNCH=1. It never installs
/// without a click.
/// </summary>
public partial class MainWindow
{
    private Updater.Release? _updateFound;
    private bool _updateBusy;
    private CancellationTokenSource? _updateCts;
    /// <summary>The automatic check runs once per launch, and at most once a day.</summary>
    private bool _autoUpdateRan;

    private static readonly TimeSpan CheckEvery = TimeSpan.FromHours(6);

    /// <summary>Called once from the settings page setup: fills the card with the version that is running.</summary>
    private void InitUpdateCard()
    {
        if (UpdateLine == null) return;
        AutoUpdateSwitch.IsChecked = _settings.AutoUpdateCheck;
        UpdateNotesBtn.Content = V.T("更新说明", "Release notes");
        UpdateLine.Text = V.T($"当前版本 v{AppInfo.Version}。新版直接覆盖安装，设置和笔记都会保留。",
                              $"You are on v{AppInfo.Version}. A newer installer replaces it in place — settings and notes stay.");
        UpdateBar.Visibility = Visibility.Collapsed;
        if (UpdateWhen != null) UpdateWhen.Text = LastCheckedText();
        UpdateBtnLabel();
    }

    /// <summary>"上次检查：今天 13:20" — a check the user cannot see is a check they have to take on faith.</summary>
    private string LastCheckedText()
    {
        long ticks = _settings.LastUpdateCheck;
        if (ticks <= 0) return V.T("还没检查过", "Not checked yet");
        DateTime at = new DateTime(ticks);
        string when;
        if (at.Date == DateTime.Today) when = V.F("今天 {0:HH:mm}", "today {0:HH:mm}", at);
        else if (at.Date == DateTime.Today.AddDays(-1)) when = V.F("昨天 {0:HH:mm}", "yesterday {0:HH:mm}", at);
        else when = at.ToString("MM-dd HH:mm");
        return V.F("上次检查：{0}", "Last checked: {0}", when);
    }

    /// <summary>
    /// The sentence to say on the first start after an update, or null when there is nothing to say: an
    /// empty stamp (this copy has never been read before), the same version, or a *newer* one than this
    /// build (a downgrade or a portable copy being swapped back — not worth a word).
    /// </summary>
    private static string? VersionChangeGreeting(string seen, string current)
    {
        if (string.IsNullOrWhiteSpace(seen) || seen == current) return null;
        return Updater.IsNewer(current, seen) ? V.F("已更新到 v{0}", "Updated to v{0}", current) : null;
    }

    /// <summary>
    /// First start after an update: say so once. Without this the island came back from an upgrade exactly
    /// as it left, and the only way to know it worked was to go and look at the version number.
    /// </summary>
    private void NoteVersionChange()
    {
        if (Settings.ReadOnly) return;
        string seen = _settings.SeenVersion;
        _settings.SeenVersion = AppInfo.Version;
        _settings.Save();
        string? greeting = VersionChangeGreeting(seen, AppInfo.Version);
        if (greeting == null) return;
        Log.Write($"start: updated {seen} -> {AppInfo.Version}");
        ShowToast("\uE896", greeting,
                  V.F("从 v{0} 上来，设置、速记、会议录音都在原处。新版说了什么：设置 → 版本更新。",
                      $"from v{0} — settings, notes and meetings all stayed. What changed: Settings → Version.",
                      seen),
                  ms: 12000, keep: true);
    }

    /// <summary>
    /// Twenty seconds after the island settles, look for a newer release — once, and only if the check has
    /// not run in the last few hours. Late enough that a cold start is not competing with it, and quiet:
    /// no toast when there is nothing new.
    /// </summary>
    private void StartUpdateWatch()
    {
        if (!_settings.AutoUpdateCheck) return;
        long last = _settings.LastUpdateCheck;
        if (last > 0 && new TimeSpan(DateTime.Now.Ticks - last) < CheckEvery) return;
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(20) };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            if (_autoUpdateRan || _updateBusy || Settings.Safe) return;
            _autoUpdateRan = true;
            _ = CheckForUpdatesAsync(manual: false);
        };
        timer.Start();
    }

    private void AutoUpdate_Click(object sender, RoutedEventArgs e)
    {
        _settings.AutoUpdateCheck = AutoUpdateSwitch.IsChecked == true;
        _settings.Save();
        if (!_settings.AutoUpdateCheck) return;
        StartUpdateWatch();
        ShowToast("\uE895", V.T("会检查新版本", "Update checks on"),
                  V.T("发现新版时提醒你，装不装还是你定", "You will be told when there is one — nothing installs by itself"));
    }

    /// <summary>
    /// The version in the corner is the shortest way in: it jumps to the version card and asks GitHub right
    /// away. People look at a version number when they wonder whether they are behind — so it answers.
    /// </summary>
    private void VersionLine_Click(object sender, MouseButtonEventArgs e)
    {
        var chip = SettingsNavRow?.Children.OfType<RadioButton>()
                                 .FirstOrDefault(c => (c.Content as string) == "行为");
        if (chip != null) chip.IsChecked = true;
        // the section is only built when it is shown: give it a frame, then put the card under the eye
        Dispatcher.InvokeAsync(async () =>
        {
            await Task.Delay(220);
            try { UpdateLine?.BringIntoView(); } catch { }
            await CheckForUpdatesAsync(manual: true);
        }, DispatcherPriority.Background);
    }

    private async void UpdateBtn_Click(object sender, RoutedEventArgs e)
    {
        if (_updateBusy) return;
        if (_updateFound is { } found)
        {
            await InstallAsync(found);
            return;
        }
        await CheckForUpdatesAsync(manual: true);
    }

    private void UpdateNotes_Click(object sender, RoutedEventArgs e)
    {
        if (_updateFound is { } found) Updater.OpenPage(found);
        else SafeShell.OpenUrl("https://github.com/Qjzn/dynamic-island-windows/releases");
    }

    private void UpdateBtnLabel()
    {
        if (UpdateBtn == null) return;
        // 有新版时它是这一格的主按钮（实心），平时只是个描边的小按钮：不该一直很显眼
        bool found = _updateFound != null;
        UpdateBtn.Style = (Style)FindResource(found ? "AccentPill" : "ToolChip");
        UpdateBtn.Padding = new Thickness(12, 5, 12, 5);
        UpdateBtn.Content = _updateFound is { } f
            ? (Updater.Installed ? V.T($"更新到 v{f.Version}", $"Update to v{f.Version}")
                                 : V.T("打开下载页", "Open downloads"))
            : V.T("检查更新", "Check for updates");
    }

    // ================================================================ checking

    private async Task CheckForUpdatesAsync(bool manual)
    {
        if (_updateBusy) return;
        _updateBusy = true;
        try
        {
            if (UpdateBtn != null) UpdateBtn.IsEnabled = false;
            if (UpdateLine != null) UpdateLine.Text = V.T("正在检查…", "Checking…");

            _updateCts?.Cancel();
            _updateCts = new CancellationTokenSource();
            var release = await Updater.LatestAsync(_updateCts.Token);

            if (release == null)
            {
                if (UpdateLine != null)
                    UpdateLine.Text = V.T("没能连上 GitHub，稍后再试。也可以自己到 Releases 页面下载。",
                                          "Could not reach GitHub. You can also download from the Releases page.");
                if (manual)
                    ShowToast("\uE783", V.T("检查失败", "Check failed"),
                              V.T("网络不通，或 GitHub 暂时无法访问", "No network, or GitHub is unreachable"));
                return;
            }

            // a finished check is what the "once a day" clock measures — a check that never reached GitHub
            // must not silence the next one, so the stamp is only written on a real answer
            _settings.LastUpdateCheck = DateTime.Now.Ticks;
            _settings.Save();
            if (UpdateWhen != null) UpdateWhen.Text = LastCheckedText();

            if (!Updater.IsNewer(release.Version, AppInfo.Version))
            {
                _updateFound = null;
                if (UpdateLine != null)
                    UpdateLine.Text = V.T($"已是最新版 v{AppInfo.Version}。", $"You are up to date on v{AppInfo.Version}.");
                if (UpdateNotesBtn != null) UpdateNotesBtn.Visibility = Visibility.Collapsed;
                UpdateBtnLabel();
                if (manual)
                    ShowToast("\uE73E", V.T("已是最新版", "Up to date"), $"v{AppInfo.Version}");
                return;
            }

            Announce(release, manual);
        }
        catch (Exception ex)
        {
            Log.Error("update: check", ex);
            if (UpdateLine != null) UpdateLine.Text = V.T("检查时出错了，稍后再试。", "The check ran into an error — try again later.");
        }
        finally
        {
            _updateBusy = false;
            if (UpdateBtn != null) UpdateBtn.IsEnabled = true;
        }
    }

    private void Announce(Updater.Release release, bool manual)
    {
        _updateFound = release;
        UpdateBtnLabel();
        if (UpdateNotesBtn != null) UpdateNotesBtn.Visibility = string.IsNullOrWhiteSpace(release.Notes) ? Visibility.Collapsed : Visibility.Visible;
        if (UpdateLine != null)
            UpdateLine.Text = Updater.Installed
                ? V.T($"发现 v{release.Version}（当前 v{AppInfo.Version}）。点下面的按钮下载并自动重启，设置、速记、会议录音都不会动。",
                      $"v{release.Version} is out (you have v{AppInfo.Version}). One click downloads it and restarts — settings and notes stay.")
                : V.T($"发现 v{release.Version}（当前 v{AppInfo.Version}）。便携版请到 Releases 页面下载新压缩包，解压覆盖原文件夹。",
                      $"v{release.Version} is out (you have v{AppInfo.Version}). The portable build updates by unzipping the new archive over the old folder.");

        if (manual)
        {
            ShowToast("\uE895", V.T($"有新版 v{release.Version}", $"v{release.Version} is out"),
                      Updater.Installed ? V.T("设置 → 版本更新 里一键升级", "Settings → Version says more")
                                        : V.T("到 Releases 下载新压缩包", "Grab the new archive from Releases"),
                      ms: 9000, keep: true);
            return;
        }

        // the automatic check: one toast, and it is the button — clicking it upgrades, nothing else does
        if (Updater.Installed)
            ShowToast("\uE896", V.T($"岛记 v{release.Version} 可以更新", $"Verjot v{release.Version} is available"),
                      V.T("点这里下载并重启，设置和笔记都保留", "Tap to download and restart — your data stays"),
                      onClick: () => _ = InstallAsync(release), ms: 16000, keep: true);
        else
            ShowToast("\uE896", V.T($"岛记 v{release.Version} 可以更新", $"Verjot v{release.Version} is available"),
                      V.T("点这里打开下载页", "Tap to open the download page"),
                      onClick: () => Updater.OpenPage(release), ms: 16000, keep: true);
    }

    // ================================================================ installing

    private async Task InstallAsync(Updater.Release release)
    {
        if (_updateBusy) return;
        if (!Updater.Installed)
        {
            // a portable copy: replacing files under the running app is nobody's business but the user's
            Updater.OpenPage(release);
            return;
        }
        _updateBusy = true;
        bool started = false;
        try
        {
            if (UpdateBtn != null) UpdateBtn.IsEnabled = false;
            if (UpdateBar != null) { UpdateBar.Value = 0; UpdateBar.Visibility = Visibility.Visible; }
            if (UpdateLine != null) UpdateLine.Text = V.T($"正在下载 v{release.Version}…", $"Downloading v{release.Version}…");

            _updateCts?.Cancel();
            _updateCts = new CancellationTokenSource();
            var progress = new Progress<double>(p =>
            {
                if (UpdateBar != null) UpdateBar.Value = p;
                if (UpdateLine != null)
                    UpdateLine.Text = V.T($"正在下载 v{release.Version} · {p * 100:0}%", $"Downloading v{release.Version} · {p * 100:0}%");
            });

            string? file = await Updater.DownloadAsync(release, progress, _updateCts.Token);
            if (file == null)
            {
                if (UpdateLine != null)
                    UpdateLine.Text = V.T("下载没成功。可以点「更新说明」到 Releases 页面手动下载。",
                                          "The download did not work. Use Release notes to get it from GitHub instead.");
                ShowToast("\uE783", V.T("更新下载失败", "Update download failed"),
                          V.T("网络不稳，或文件没能下全", "The network dropped, or the file came back incomplete"));
                return;
            }

            if (UpdateLine != null) UpdateLine.Text = V.T("正在安装，岛记马上用新版本回来…", "Installing — Verjot comes back as the new version…");
            _settings.Save();   // everything typed until now belongs to the old run: keep it before the app closes
            if (!Updater.RunInstaller(file))
            {
                if (UpdateLine != null)
                    UpdateLine.Text = V.T("安装程序没能启动，可能被安全软件拦住了。文件在临时文件夹 Verjot-update 里。",
                                          "The setup could not start — security software may have blocked it. The file is in the Temp folder, Verjot-update.");
                ShowToast("\uE7BA", V.T("安装没能开始", "The setup did not start"),
                          V.T("文件已下载，可从临时文件夹手动运行", "It is downloaded; run it from the Temp folder"));
                return;
            }
            // the setup's own first step closes this process; exit now so it does not have to
            started = true;
        }
        catch (Exception ex)
        {
            Log.Error("update: install", ex);
            if (UpdateLine != null) UpdateLine.Text = V.T("更新出错了，可以到 Releases 页面手动下载。", "The update failed — download it from Releases instead.");
        }
        finally
        {
            _updateBusy = false;
            if (UpdateBtn != null) UpdateBtn.IsEnabled = true;
            if (UpdateBar != null) UpdateBar.Visibility = Visibility.Collapsed;
        }
        if (!started) return;
        Log.Write($"update: setup started for v{release.Version}, closing this run");
        Close();   // 安装程序第一步就会杀掉这个进程，自己先退，退出更干净
    }
}
