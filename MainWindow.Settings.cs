using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using DynamicIsland.Services;

namespace DynamicIsland;

/// <summary>Settings tab.</summary>
public partial class MainWindow
{

    /// <summary>The section menu: one section at a time, chosen from the top row of chips. The last one seen comes back.</summary>
    private void BuildSectionNav()
    {
        SettingsNavRow.Children.Clear();
        System.Windows.Controls.RadioButton? first = null, remembered = null;
        foreach (var section in SettingsSections.Children.OfType<System.Windows.Controls.StackPanel>())
        {
            var name = section.Tag as string ?? "";
            if (name.Length == 0) continue;
            var chip = new System.Windows.Controls.RadioButton { Style = (Style)FindResource("Segment"), GroupName = "SettingsNav", Content = name };
            var sec = section;
            var sectionName = name;
            chip.Checked += (_, _) =>
            {
                foreach (var s in SettingsSections.Children.OfType<System.Windows.Controls.StackPanel>())
                    s.Visibility = s == sec ? Visibility.Visible : Visibility.Collapsed;
                SettingsScroll.ScrollToTop();
                // the shortcuts section: refresh which combinations other programs own right now
                if (sectionName == "快捷键") MarkTakenHotkeys();
                if (!_settingsLoading && _settings.SettingsSection != sectionName)
                {
                    _settings.SettingsSection = sectionName;
                    _settings.SaveSoon();
                }
            };
            SettingsNavRow.Children.Add(chip);
            first ??= chip;
            if (name == _settings.SettingsSection) remembered = chip;
        }
        var chosen = remembered ?? first;
        if (chosen != null) chosen.IsChecked = true;
    }

    private bool _settingsLoading;

    /// <summary>One row of the language list: its own name, and the English name as a hint.</summary>
    public sealed record LanguageOption(string Code, string Name, string Hint);

    private static readonly Dictionary<string, string> EnglishNames = new()
    {
        ["en"] = "", ["ru"] = "Russian", ["uk"] = "Ukrainian", ["es"] = "Spanish", ["de"] = "German", ["pt"] = "Portuguese", ["zh"] = "Chinese",
    };

    private void BuildLanguageList()
    {
        var auto = Services.Loc.Resolve("");
        var autoName = Services.Loc.Languages.First(l => l.Code == auto).Name;
        var options = new List<LanguageOption> { new("", L.T("Как в Windows"), autoName) };
        options.AddRange(Services.Loc.Languages.Select(l => new LanguageOption(l.Code, l.Name, EnglishNames[l.Code])));
        LanguageBox.ItemsSource = options;
        LanguageSub.Visibility = Services.Loc.Lang == "en" ? Visibility.Collapsed : Visibility.Visible;
        LanguageBox.SelectedItem = options.FirstOrDefault(o => o.Code == _settings.Language) ?? options[0];
    }

    private void LanguageBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_settingsLoading || LanguageBox.SelectedItem is not LanguageOption opt || opt.Code == _settings.Language) return;
        SwitchLanguage(opt.Code);
    }

    /// <summary>Save the language and, if it really changes, relaunch: the interface is translated at start-up.</summary>
    private void SwitchLanguage(string code)
    {
        _settings.Language = code;
        _settings.Save();
        if (Services.Loc.Resolve(code) == Services.Loc.Lang) return;
        // say it before the restart, so the closing window is not a surprise
        ShowToast("", V.T("语言已切换，岛记将重启", "Language changed — Verjot will restart"), null, ms: 2500);
        try
        {
            ((App)Application.Current).ReleaseSingleInstance();   // let the new copy start right away
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Environment.ProcessPath!, "--restart") { UseShellExecute = false });
            Dispatcher.InvokeAsync(async () => { await Task.Delay(900); Close(); }, System.Windows.Threading.DispatcherPriority.Background);
        }
        catch (Exception ex) { ShowToast("", L.T("Не получилось"), ex.Message); }
    }

    private void InitSettingsPage()
    {
        BuildSectionNav();
        BuildLanguageList();
        BuildRestList();
        BuildHotkeyRows();
        BuildThemeGallery();
        foreach (var hex in Theme.Palette)
        {
            var b = new Button
            {
                Style = (Style)FindResource("Swatch"),
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex)),
                ToolTip = hex,
            };
            b.Click += (_, _) => SetIslandColor(hex);
            SwatchPanel.Children.Add(b);
        }

        BuildLayoutPage();
        ApplyTabLayout();
        BuildAuraChips();
        RefreshSettingsPage();
    }


    private void RefreshSettingsPage()
    {
        _settingsLoading = true;
        DarkSwitch.IsChecked = _settings.DarkTheme;
        LiquidSwitch.IsChecked = _settings.LiquidWaves;
        ScaleSlider.Label = L.T("Размер острова"); LiquidSlider.Label = L.T("Сила волн");
        ScaleSlider.Format = LiquidSlider.Format = v => $"{v:0}%";
        LiquidSlider.Value = Math.Clamp(_settings.LiquidStrength, 10, 100);
        LiquidSlider.Visibility = _settings.LiquidWaves ? Visibility.Visible : Visibility.Collapsed;
        RefreshLookControls();

        LockSwitch.IsChecked = _settings.LockPosition;
        SmartSwitch.IsChecked = _settings.SmartIsland;
        ClipHistorySwitch.IsChecked = _settings.ClipHistory;
        VersionLine.Text = "岛记 v" + System.Reflection.Assembly.GetExecutingAssembly().GetName().Version?.ToString(3);
        DataPathsLine.Text = $"速记 {VerjotFiles.NotesFolder}\n会议 {VerjotFiles.MeetingsFolder}\n设置 {Settings.FilePath}";
        DataOpenBtn.Content = V.T("打开数据文件夹", "Open data folder");
        DataBackupBtn.Content = V.T("备份数据", "Back up data");
        DiagOpenLog.Content = V.T("日志", "Log");
        DiagCopy.Content = V.T("复制诊断", "Copy diagnostics");
        ClipHistoryClear.Content = V.T("清空剪贴板历史", "Clear clipboard history");
        ClipHistoryClear.Visibility = _settings.ClipHistory ? Visibility.Visible : Visibility.Collapsed;
        FillHideAppPicker();
        CapsSwitch.IsChecked = _settings.ShowCapsLock;
        LayoutSwitch.IsChecked = _settings.ShowKeyboardLayout;
        LevelsSwitch.IsChecked = _settings.ShowLevels;
        ProgressSwitch.IsChecked = _settings.ShowProgress;
        MonitorSwitch.IsChecked = _settings.FollowMonitor;
        BuildThemeEditor();
        CaptureSwitch.IsChecked = HideFromCapture;
        ScaleSlider.Value = Math.Clamp(_settings.IslandScale, 80, 130);
        LiteSwitch.IsChecked = Lite;
        RefreshHotkeyRows();
        NotifySwitch.IsChecked = _settings.MirrorNotifications;
        NoticeDurationBox.SelectedIndex = _settings.NoticeToastSeconds switch { 5 => 0, 10 => 1, 30 => 2, 60 => 3, 300 => 4, 0 => 5, _ => 1 };
        if (RestBox.ItemsSource == null) BuildRestList();
        RestBox.SelectedItem = RestBox.ItemsSource.Cast<RestOption>().FirstOrDefault(o => o.Code == _settings.RestMode);
        RefreshNotifyHint();
        ColorBox.Text = _settings.IslandColor;
        HoverSwitch.IsChecked = _settings.ExpandOnHover;
        YieldSwitch.IsChecked = _settings.YieldToCursor;
        PlacePerAppSwitch.IsChecked = _settings.PlacePerApp;
        FullscreenSwitch.IsChecked = _settings.HideInFullscreen;
        AutostartSwitch.IsChecked = Autostart.IsEnabled;
        RefreshFolderRows();
        _settingsLoading = false;
    }

    /// <summary>The two folders, as they are really used ("not chosen" shows where the default lands).</summary>
    private void RefreshFolderRows()
    {
        FoldersTitle.Text = V.T("保存位置", "Where it is kept");
        NotesPathBtn.Content = V.T("更改…", "Change…");
        MeetingsPathBtn.Content = V.T("更改…", "Change…");
        NotesPathBox.Text = VerjotFiles.NotesFolder;
        MeetingsPathBox.Text = VerjotFiles.MeetingsFolder;
        NotesPathBox.ToolTip = NotesPathBox.Text;
        MeetingsPathBox.ToolTip = MeetingsPathBox.Text;
    }

    private void NotesPath_Click(object sender, RoutedEventArgs e) => PickFolder(notes: true);

    private void MeetingsPath_Click(object sender, RoutedEventArgs e) => PickFolder(notes: false);

    /// <summary>Pick the folder the notes (or the meetings) are written to, and move to it from now on.</summary>
    private void PickFolder(bool notes)
    {
        try
        {
            string current = notes ? VerjotFiles.NotesFolder : VerjotFiles.MeetingsFolder;
            using var dialog = new System.Windows.Forms.FolderBrowserDialog
            {
                Description = notes ? V.T("速记保存在哪里", "Where the notes are kept") : V.T("会议保存在哪里", "Where the meetings are kept"),
                UseDescriptionForTitle = true,
                ShowNewFolderButton = true,
                SelectedPath = Directory.Exists(current) ? current : VerjotFiles.Root,
            };
            string? chosen = null;
            RunWithIslandHidden(() => { if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK) chosen = dialog.SelectedPath; });
            if (chosen == null) return;
            if (notes) _settings.NotesFolder = chosen; else _settings.MeetingsFolder = chosen;
            _settings.Save();
            NotesStore.Resync();   // the day's file may be somewhere else now
            if (_mode == Mode.Expanded && TabNotes.IsChecked == true) RenderNotes();
            if (_mode == Mode.Expanded && TabMeeting.IsChecked == true) RenderMeeting();
            RefreshFolderRows();
            Log.Write($"folder: {(notes ? "notes" : "meetings")} -> {chosen}");
        }
        catch (Exception ex)
        {
            Log.Write("folder: pick: " + ex.GetType().Name + ": " + ex.Message);
            ShowToast("\uE7BA", V.T("没能更改文件夹", "Could not change the folder"), ex.Message, ms: 5000, keep: true);
        }
    }

    private void DarkSwitch_Click(object sender, RoutedEventArgs e)
    {
        if (_settingsLoading) return;
        if ((DarkSwitch.IsChecked == true) != _settings.DarkTheme) ToggleTheme();
    }

    private void SetIslandColor(string hex)
    {
        if (Theme.Parse(hex) == null)
        {
            ColorBox.Text = _settings.IslandColor;
            return;
        }
        _settings.IslandColor = hex;
        _settings.ThemeId = "";
        _settings.Save();
        ColorBox.Text = hex;
        ApplyTheme();
        Kick(4);
    }

    private void Liquid_Click(object sender, RoutedEventArgs e)
    {
        _settings.LiquidWaves = LiquidSwitch.IsChecked == true;
        _settings.Save();
        LiquidSlider.Visibility = _settings.LiquidWaves ? Visibility.Visible : Visibility.Collapsed;
        Remeasure();
        if (_settings.LiquidWaves) Kick(5);
        else
        {
            _ripple = 0;
            _skew.Snap(0);
            _sx.Snap(1);
            _sy.Snap(1);
            UpdateShape(false);
        }
    }

    private void ColorApply_Click(object sender, RoutedEventArgs e) => SetIslandColor(NormalizeHex(ColorBox.Text));

    private void ColorBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) SetIslandColor(NormalizeHex(ColorBox.Text));
    }

    private static string NormalizeHex(string s)
    {
        s = s.Trim();
        return s.StartsWith('#') ? s : "#" + s;
    }

    /// <summary>The notice toast stays for the chosen time; "始终" keeps it until the user acts.</summary>
    private void NoticeDuration_Changed(object sender, RoutedEventArgs e)
    {
        if (NoticeDurationBox == null || _settings == null) return;   // during InitializeComponent
        _settings.NoticeToastSeconds = NoticeDurationBox.SelectedIndex switch { 0 => 5, 1 => 10, 2 => 30, 3 => 60, 4 => 300, 5 => 0, _ => 10 };
        _settings.Save();
    }

    private void Behavior_Click(object sender, RoutedEventArgs e)
    {
        _settings.ExpandOnHover = HoverSwitch.IsChecked == true;
        _settings.YieldToCursor = YieldSwitch.IsChecked == true;
        if (_settings.PlacePerApp != (PlacePerAppSwitch.IsChecked == true))
        {
            _settings.PlacePerApp = PlacePerAppSwitch.IsChecked == true;
            if (!_settings.PlacePerApp && _placeOwner != null) { _placeOwner = null; FloatToPlace(); }   // off: back to the usual place
        }
        _settings.HideInFullscreen = FullscreenSwitch.IsChecked == true;
        _settings.LockPosition = LockSwitch.IsChecked == true;
        _settings.SmartIsland = SmartSwitch.IsChecked == true;
        if (_settings.ClipHistory != (ClipHistorySwitch.IsChecked == true))
        {
            _settings.ClipHistory = ClipHistorySwitch.IsChecked == true;
            if (!_settings.ClipHistory) { ClipboardStore.Clear(); _clips.Clear(); RenderClipboard(); }   // off: nothing kept
            else SaveClipHistory();
        }
        _settings.ShowCapsLock = CapsSwitch.IsChecked == true;
        _settings.ShowKeyboardLayout = LayoutSwitch.IsChecked == true;
        _settings.ShowLevels = LevelsSwitch.IsChecked == true;
        _settings.ShowProgress = ProgressSwitch.IsChecked == true;
        _settings.FollowMonitor = MonitorSwitch.IsChecked == true;
        if (HideFromCapture != (CaptureSwitch.IsChecked == true))
        {
            _settings.CaptureHidden = CaptureSwitch.IsChecked == true;
            ApplyCaptureExclusion();
            CaptureFrost();
            UpdateGlassFill();
        }
        _settings.MirrorNotifications = NotifySwitch.IsChecked == true;
        _settings.NoticeToastSeconds = NoticeDurationBox.SelectedIndex switch { 0 => 5, 1 => 10, 2 => 30, 3 => 60, 4 => 300, 5 => 0, _ => 10 };
        RefreshNotifyHint();
        _settings.Save();
    }

    /// <summary>Why the notification text may not show up: the centre is off, or no access.</summary>

    /// <summary>The clipboard page lost its clear button by request; here is the lasting way to wipe it.</summary>
    private void ClipHistoryClear_Click(object sender, RoutedEventArgs e)
    {
        ClipboardStore.Clear();
        _clips.Clear();
        RenderClipboard();
        ShowToast("", V.T("剪贴板历史已清空", "Clipboard history cleared"), null);
    }


    /// <summary>The log lives deep in LocalAppData: a button beats a walk there.</summary>
    private void DiagOpenLog_Click(object sender, RoutedEventArgs e)
    {
        try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("explorer.exe", $"/select,\"{Log.FilePath}\"") { UseShellExecute = true }); }
        catch (Exception ex) { Log.Error("settings: open log", ex); }
    }

    /// <summary>Everything a bug report needs, on the clipboard in one go.</summary>
    private void DiagCopy_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var os = System.Runtime.InteropServices.RuntimeInformation.OSDescription;
            string text = $"岛记 v{System.Reflection.Assembly.GetExecutingAssembly().GetName().Version?.ToString(3)}\n" +
                $"{os}\n" +
                $"模式={_mode} 声音镜像={_settings.MirrorNotifications} 剪贴板历史={_settings.ClipHistory}\n" +
                $"设置={Settings.FilePath}\n日志={Log.FilePath}";
            Clipboard.SetText(text);
            ShowToast("", V.T("诊断信息已复制", "Diagnostics copied"), null);
        }
        catch (Exception ex) { Log.Error("settings: diagnostics", ex); }
    }


    /// <summary>The data home in Explorer — where the notes, the meetings and the stores live.</summary>
    private void DataOpen_Click(object sender, RoutedEventArgs e)
    {
        try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("explorer.exe", $"\"{VerjotFiles.Root}\"") { UseShellExecute = true }); }
        catch (Exception ex) { Log.Error("settings: data folder", ex); }
    }

    /// <summary>Settings + notes into one zip the user chooses a place for. The meeting MP3s stay out: a
    /// recording is already a file on disk, and one can outweigh a hundred notes.</summary>
    private void DataBackup_Click(object sender, RoutedEventArgs e)
    {
        RunWithIslandHidden(() => DataBackupInner());
    }

    private void DataBackupInner()
    {
        try
        {
            var dlg = new Microsoft.Win32.SaveFileDialog
            {
                Title = V.T("备份数据", "Back up data"),
                Filter = "ZIP|*.zip",
                FileName = $"岛记备份-{DateTime.Today:yyyyMMdd}.zip",
            };
            if (dlg.ShowDialog(this) != true) return;
            using var zip = System.IO.Compression.ZipFile.Open(dlg.FileName, System.IO.Compression.ZipArchiveMode.Create);
            void AddFile(string path, string entry)
            {
                if (File.Exists(path)) System.IO.Compression.ZipFileExtensions.CreateEntryFromFile(zip, path, entry, System.IO.Compression.CompressionLevel.Optimal);
            }
            AddFile(Settings.FilePath, "settings.json");
            foreach (var file in Directory.EnumerateFiles(VerjotFiles.NotesFolder, "*.md", SearchOption.AllDirectories))
                AddFile(file, "速记/" + Path.GetFileName(file));
            AddFile(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Verjot", "log.txt"), "log.txt");
            ShowToast("", V.T("备份已保存", "Backup saved"), dlg.FileName, ms: 6000);
        }
        catch (Exception ex) { ShowToast("\uE7BA", V.T("备份失败", "Backup failed"), ex.Message, ms: 8000, keep: true); Log.Error("settings: backup", ex); }
    }

    private void RefreshNotifyHint()
    {
        string? hint = null;
        if (_settings.MirrorNotifications)
        {
            if (ToastReader.CenterDisabled())
                hint = V.T("Windows 的通知中心被关闭了（常是“优化”软件设置的），所以读不到系统通知的文字。微信和企业微信本来就不发系统通知，岛上只提示“有新消息”。",
                    "The Windows notification centre is switched off (often by \"tweak\" tools), so system toasts cannot be read. WeChat and WeCom send no toasts anyway — the island only says \"new message\".");
            else if (!_toasts.Available)
                hint = V.T("还没有通知访问权限，只能看到“有新消息”。到「设置 → 通知」里点上面的提示去允许。",
                    "No access to notifications yet — only \"new message\" is shown. Allow it in the Windows settings (see the notice above).");
        }
        NotifyHint.Text = hint ?? "";
        NotifyHint.Visibility = hint == null ? Visibility.Collapsed : Visibility.Visible;
    }

    /// <summary>Where donations go; the button stays hidden while this is empty.</summary>
    private const string DonateUrl = "";



    private void LiquidSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_settingsLoading || !IsLoaded) return;
        _settings.LiquidStrength = (int)Math.Round(LiquidSlider.Value);
        _settings.SaveSoon();
        Kick(4);   // a wave to show the new strength
    }

    private void ScaleSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_settingsLoading || !IsLoaded) return;
        _settings.IslandScale = (int)Math.Round(ScaleSlider.Value);
        _settings.SaveSoon();
        ApplyIslandScale();
    }

    private void Lite_Click(object sender, RoutedEventArgs e)
    {
        _settings.LiteGraphics = LiteSwitch.IsChecked == true;
        _rescueLite = false;   // an explicit choice (either way) replaces the one-run rescue
        _settings.Save();
        ApplyGlass();
        CaptureFrost();
        UpdateAuraVisibility();
        UpdateShape(false);
    }

    private void Autostart_Click(object sender, RoutedEventArgs e)
    {
        try { Autostart.Set(AutostartSwitch.IsChecked == true); }
        catch (Exception ex) { ShowToast("", L.T("Автозапуск не изменён"), ex.Message); }
        AutostartSwitch.IsChecked = Autostart.IsEnabled;
    }

    private sealed record RestOption(string Code, string Label);

    private void BuildRestList()
    {
        RestBox.ItemsSource = new[]
        {
            new RestOption("always", V.T("始终常驻在顶部", "Always at the top")),
            new RestOption("idle", V.T("空闲几秒后收起", "Fold when quiet")),
            new RestOption("3", V.T("3 分钟后自动收起", "Fold after 3 minutes")),
            new RestOption("10", V.T("10 分钟后自动收起", "Fold after 10 minutes")),
        };
        // the SoftCombo template shows SelectionBoxItemTemplate, so the label comes from the ItemTemplate
        // in XAML (DisplayMemberPath alone would print the record's ToString here).
    }

    private void Rest_Changed(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (_settingsLoading || RestBox.SelectedItem is not RestOption opt || opt.Code == _settings.RestMode) return;
        _settings.RestMode = opt.Code;
        _settings.Save();
        ApplyRestMode();
    }
}
