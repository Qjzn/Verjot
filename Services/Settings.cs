using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace DynamicIsland.Services;

public sealed class WidgetTodo
{
    public string Text { get; set; } = "";
    public bool Done { get; set; }
}

public sealed class Reminder
{
    public string Title { get; set; } = "";
    public DateTime When { get; set; }
}

public sealed class CustomTheme
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public bool Dark { get; set; } = true;
    public string Island { get; set; } = "#000000";
    public string Accent { get; set; } = "#30D158";
    public string Aura { get; set; } = "none";
    public string Scene { get; set; } = "clear";
}

public sealed class Settings
{
    /// <summary>No settings file yet: the very first start on this computer.</summary>
    public static bool FirstRun { get; private set; }

    private static readonly Lazy<Settings> _current = new(Load);
    /// <summary>The settings of this run, read on first use (tests never read the user's file).</summary>
    public static Settings Current => _current.Value;

    // weather
    public string City { get; set; } = "";

    // position: island centre X and window top, in DIPs (null = top centre of primary screen)
    public double? CenterX { get; set; }
    public double? Top { get; set; }
    public bool Hidden { get; set; }

    // look
    public bool DarkTheme { get; set; } = true;
    public string IslandColor { get; set; } = "#0B0B14";
    /// <summary>Accent colour of the chosen theme ("" = the default green).</summary>
    public string AccentColor { get; set; } = "#B9A4FF";
    public string ThemeId { get; set; } = "clear";
    /// <summary>The animated scene of a season theme: spring, summer, autumn, winter (empty: none).</summary>
    public string Scene { get; set; } = "";
    /// <summary>Your own photo inside the island (a copy is kept in the settings folder).</summary>
    public bool IslandPhoto { get; set; }
    /// <summary>1 = solid (readable). Kept for old settings files.</summary>
    public double GlassOpacity { get; set; } = 1;
    /// <summary>Jelly / ripple physics (off = calm, smooth animation).</summary>
    public bool LiquidWaves { get; set; }
    /// <summary>How strong the live waves are, 10…100.</summary>
    public int LiquidStrength { get; set; } = 20;
    /// <summary>Which creature lives in the pill (see CharacterView.All).</summary>
    public string Character { get; set; } = "eyes";
    /// <summary>Edge reaches for the cursor, breathes with music, glows on events.</summary>
    public bool Reactive { get; set; } = true;
    /// <summary>The edge moves with the music (drips with the waves, a swell with live response); off = only touches move it.</summary>
    public bool MusicWaves { get; set; } = true;

    /// <summary>Orange light under the island while a Claude character is on.</summary>
    public bool ClaudeGlow { get; set; } = true;
    /// <summary>Characters look hand-drawn: ink outlines that "boil", animated on twos (12 fps).</summary>
    public bool HandDrawn { get; set; }
    /// <summary>Frosted glass: the desktop behind the island, blurred, under a tint.</summary>
    public bool Glass { get; set; } = true;
    public bool ShowCapsLock { get; set; } = true;
    /// <summary>Volume and screen brightness: a level beside the island while they change.</summary>
    public bool ShowLevels { get; set; } = true;
    /// <summary>Copying, unpacking, rendering… (programs that show a percentage in their window title) as a live activity.</summary>
    public bool ShowProgress { get; set; } = true;
    /// <summary>The island moves to the monitor the mouse is on.</summary>
    public bool FollowMonitor { get; set; }
    /// <summary>Extra width of the folded pill (pulled by its edge), in pixels; negative makes it narrower.</summary>
    public int PillExtra { get; set; }
    /// <summary>The middle of the idle pill: "time", "timedate" or "date".</summary>
    public string PillClock { get; set; } = "time";
    /// <summary>The right side of the idle pill: "weather", "battery" or "none".</summary>
    public string PillRight { get; set; } = "battery";
    /// <summary>The user's order of the page tabs (names), and the ones switched off.</summary>
    public List<string> TabOrder { get; set; } = [];
    public List<string> HiddenTabs { get; set; } = [];
    /// <summary>How round the corners are, 0 (nearly square) … 100 (a pill).</summary>
    public int Roundness { get; set; } = 90;
    /// <summary>How solid the folded island is while the cursor is away, 30 … 100 percent.</summary>
    public int IdleOpacity { get; set; } = 100;
    /// <summary>The shadow under the island.</summary>
    public bool ShowShadow { get; set; } = true;
    /// <summary>A ☰ button in the open island's header for the island's menu (besides the right click).</summary>
    public bool MenuButton { get; set; }
    /// <summary>Font family for the whole island ("" = the system one).</summary>
    public string Font { get; set; } = "";
    /// <summary>The clock: 12-hour, with seconds.</summary>
    public bool Clock12 { get; set; }
    public bool ClockSeconds { get; set; }
    /// <summary>How long the cursor rests on the pill before it opens, in milliseconds.</summary>
    public int HoverDelay { get; set; } = 300;
    /// <summary>The chime of a finished timer, a reminder, an event.</summary>
    public bool Sounds { get; set; } = true;
    /// <summary>The welcome steps have been shown. On from the start in Verjot (they are Atoll's).</summary>
    public bool Onboarded { get; set; } = true;
    /// <summary>The version whose "what's new" the user has seen.</summary>
    public string SeenVersion { get; set; } = "";
    /// <summary>Themes the user made: id, name, colours, aura, scene.</summary>
    public List<CustomTheme> CustomThemes { get; set; } = [];
    /// <summary>The smart island: opens on what matters now, learns your habits, keeps quiet while you type.</summary>
    public bool SmartIsland { get; set; } = true;
    /// <summary>How often each tab was used, per hour of the day (24 counts per tab). Stays on this PC.</summary>
    public Dictionary<string, int[]> TabHabits { get; set; } = [];
    /// <summary>Keep the island out of screenshots, recordings and screen sharing (Zoom, Discord, OBS).</summary>
    /// <remarks>
    /// null = automatic: hidden, except while NVIDIA's recorder (ShadowPlay / NVIDIA app overlay) runs — it refuses
    /// to record the desktop when any window hides itself ("Atoll prevents desktop recording").
    /// </remarks>
    public bool? CaptureHidden { get; set; }
    public bool ShowKeyboardLayout { get; set; } = true;
    /// <summary>The island stays where it is: no dragging, no swipe-away.</summary>
    public bool LockPosition { get; set; }
    /// <summary>Size of the island, 80…130 %.</summary>
    public int IslandScale { get; set; } = 100;
    /// <summary>Programs (exe names without .exe) in front of which the island hides.</summary>
    public List<string> HideInApps { get; set; } = [];
    /// <summary>Shortcut that opens / folds the island: "Ctrl+Alt+O", "Ctrl+Alt+A", "Alt+Q", "Ctrl+Shift+Space" or "" (off).</summary>
    public string OpenHotkey { get; set; } = "";


    /// <summary>Where each liked track was playing (a service's name, see MusicSources): a click opens it there.</summary>
    public Dictionary<string, string> LikedFrom { get; set; } = [];
    /// <summary>Light graphics for weak PCs: no frosted glass, glow, colour split or bulge. Null = decide by the hardware.</summary>
    public bool? LiteGraphics { get; set; } = true;
    /// <summary>Tint strength over the frosted glass, 20…100 %.</summary>
    public int GlassTint { get; set; } = 72;
    /// <summary>Liquid glass: from clear (0) to nearly opaque (100). Its own value: GlassTint belongs to the other themes.</summary>
    public int LiquidTint { get; set; } = 35;
    /// <summary>The same for the "Полупрозрачная" and "Матовая" themes.</summary>
    public int ClearTint { get; set; } = 78;
    public int NoticeToastSeconds { get; set; } = 10;
    /// <summary>Look for a newer release now and then and say so. It never installs anything by itself.</summary>
    public bool AutoUpdateCheck { get; set; } = true;
    /// <summary>When the last check finished (DateTime ticks; 0 = never), so it runs at most once a day.</summary>
    public long LastUpdateCheck { get; set; }
    public int MatteTint { get; set; } = 50;
    /// <summary>Lower half of the island fades to see-through. Off for Verjot: its pages are lists to read.</summary>
    public bool BottomFade { get; set; } = false;
    /// <summary>Shimmering colour along the lower edge when idle: none, aurora, sunset, ocean, neon, mono.</summary>
    public string Aura { get; set; } = "aurora";
    /// <summary>Panels land with a small springy hop.</summary>
    public bool Bouncy { get; set; } = true;
    public bool FastAnimations { get; set; }
    /// <summary>Header: "hover" = page dots that turn into icons under the cursor, "always" = icons.</summary>
    public string TabIcons { get; set; } = "always";
    public int Version { get; set; }

    // live activities & extras
    /// <summary>The FPS pill only for the programs in <see cref="GameStatsApps"/>, not for every full-screen one.</summary>
    public bool GameStatsOnlyListed { get; set; }
    /// <summary>Programs (exe names without .exe) that get the FPS pill when <see cref="GameStatsOnlyListed"/> is on.</summary>
    public List<string> GameStatsApps { get; set; } = [];
    public bool Karaoke { get; set; } = true;
    /// <summary>The clipboard history is kept on disk, so it is there again after a restart.</summary>
    public bool ClipHistory { get; set; } = true;
    public string BookmarkHotkey { get; set; } = "";
    public string HideHotkey { get; set; } = "";
    public string ThemeHotkey { get; set; } = "";
    public string MeetingHotkey { get; set; } = "Ctrl+Alt+L";
    public string NoteHotkey { get; set; } = "Ctrl+Alt+J";
    public string RestMode { get; set; } = "idle";
    public string SettingsSection { get; set; } = "行为";
    public bool HideHintShown { get; set; } = false;
    public bool MirrorNotifications { get; set; } = true;
    /// <summary>Focus points picked by hand: file → (x, y), 0..1 of the picture.</summary>
    public Dictionary<string, double[]> PhotoFocus { get; set; } = [];

    // behaviour
    public bool HideInFullscreen { get; set; } = true;
    /// <summary>Verjot: the folder of the notes ("速记") and the meetings; "" = Documents\Verjot.</summary>
    /// <summary>Verjot chat: the Hermes endpoint (OpenAI-compatible chat completions) and its key.</summary>
    public string HermesUrl { get; set; } = "http://127.0.0.1:8642/v1/chat/completions";
    public string HermesKey { get; set; } = "";
    public string HermesModel { get; set; } = "hermes-agent";
    public string VerjotFolder { get; set; } = "";
    /// <summary>Where the quick notes go; "" = "速记" inside <see cref="VerjotFolder"/>.</summary>
    public string NotesFolder { get; set; } = "";
    /// <summary>Where a meeting's folder (its MP3 and notes) goes; "" = inside <see cref="VerjotFolder"/>.</summary>
    public string MeetingsFolder { get; set; } = "";
    /// <summary>Attached to the top edge of the screen like a notch (true) or floating pill (false).</summary>
    public bool Docked { get; set; }
    public bool ExpandOnHover { get; set; } = true;
    /// <summary>A cursor flying onto the island over another window (a game, a hand on its way to the tabs) goes through it.</summary>
    public bool YieldToCursor { get; set; } = true;
    /// <summary>The island remembers where it was moved for each program in front, and floats there.</summary>
    public bool PlacePerApp { get; set; }
    /// <summary>Process name (lower case) → [centre x, top] in DIPs.</summary>
    public Dictionary<string, double[]> AppPlaces { get; set; } = [];

    // Home tab, "build it yourself"
    public List<string> Actions { get; set; } =
        ["region", "full", "ocr", "qr", "picker", "cleantext", "record", "command"];

    // actions
    public string Command { get; set; } = "";
    public string TranslateTo { get; set; } = "";
    /// <summary>Where "Translate" goes: the chosen language, or the interface language when not set.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string TranslateTarget => string.IsNullOrWhiteSpace(TranslateTo) ? Loc.Lang : TranslateTo;
    /// <summary>Interface language: "" = like Windows, or en / ru / uk / es / de / pt / zh.</summary>
    public string Language { get; set; } = "";


    // chat
    private string _geminiKey = "", _geminiKeySealed = "";

    /// <summary>The Gemini key itself: kept in memory only, never written as text (see <see cref="GeminiVoiceApiKeySealed"/>).</summary>
    [JsonIgnore]
    public string GeminiVoiceApiKey
    {
        get => _geminiKey;
        set
        {
            value ??= "";
            if (value == _geminiKey) return;
            _geminiKey = value;
            _geminiKeySealed = Seal(value);
            Log.Hide(value);
        }
    }

    /// <summary>The Gemini key as written to the file: encrypted for this Windows user (DPAPI), base64.</summary>
    public string GeminiVoiceApiKeySealed
    {
        get => _geminiKeySealed;
        set
        {
            _geminiKeySealed = value ?? "";
            _geminiKey = Unseal(_geminiKeySealed);
            Log.Hide(_geminiKey);
        }
    }

    private static string Seal(string text) => text.Length == 0 ? ""
        : Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(text), null, DataProtectionScope.CurrentUser));

    private static string Unseal(string sealedText)
    {
        if (sealedText.Length == 0) return "";
        try { return Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(sealedText), null, DataProtectionScope.CurrentUser)); }
        catch (Exception ex)
        {
            // another Windows user's or another PC's file: the key has to be entered again
            Log.Write("settings: the Gemini key can't be decrypted (" + ex.GetType().Name + ")");
            return "";
        }
    }
    public Dictionary<string, double[]> WidgetPlaces { get; set; } = [];
    public Dictionary<string, string> WidgetThemeOf { get; set; } = [];
    /// <summary>Per widget: its size (S, M, L), accent (hex), how much glass (0..1); the world clock's cities.</summary>
    public Dictionary<string, string> WidgetSizeOf { get; set; } = [];
    public Dictionary<string, string> WidgetAccentOf { get; set; } = [];
    public Dictionary<string, double> WidgetGlassOf { get; set; } = [];
    public Dictionary<string, double[]> EqCustom { get; set; } = [];
    /// <summary>Where the widgets are, per set of monitors (key: positions and resolutions of the monitors).</summary>
    public Dictionary<string, Dictionary<string, double[]>> WidgetLayouts { get; set; } = [];

    /// <summary>The settings file; tests point it elsewhere.</summary>
    internal static string FilePath { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "Verjot", "settings.json");

    private const int CurrentVersion = 4;
    /// <summary>Documents\Verbit → Documents\Verjot (the folder was renamed in 1.0.0).</summary>
    private static string FixLegacyPath(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return path;
        if (path.IndexOf("Verbit", StringComparison.OrdinalIgnoreCase) < 0) return path;
        Log.Write("settings: legacy folder path rewritten: " + path);
        return System.Text.RegularExpressions.Regex.Replace(path, @"Verbit", "Verjot",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);
    }

    /// <summary>
    /// Older builds wrote recording folders into Documents\Verbit. If that folder holds nothing but our own
    /// "Verjot*" folders, move them next to the current ones and drop the empty leftover — so the ghost folder
    /// stops appearing. Anything else in there means it is the user's, and is left untouched.
    /// </summary>
    public static void MergeLegacyFolder()
    {
        try
        {
            string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            string legacy = Path.Combine(docs, "Verbit", "");
            string current = Path.Combine(docs, "Verjot");
            if (!Directory.Exists(legacy)) return;
            var entries = Directory.GetFileSystemEntries(legacy);
            if (entries.Any(e => !Path.GetFileName(e).StartsWith("Verjot", StringComparison.OrdinalIgnoreCase)))
            {
                Log.Write("legacy folder: Verbit has foreign entries, left alone");
                return;
            }
            Directory.CreateDirectory(current);
            int moved = 0;
            foreach (var e in entries)
            {
                string target = Path.Combine(current, Path.GetFileName(e));
                if (Directory.Exists(target) || File.Exists(target)) continue;
                if (Directory.Exists(e)) Directory.Move(e, target); else File.Move(e, target);
                moved++;
            }
            if (Directory.GetFileSystemEntries(legacy).Length == 0) Directory.Delete(legacy);
            Log.Write($"legacy folder: merged {moved} item(s) from Documents\\Verbit");
        }
        catch (Exception ex)
        {
            Log.Write("legacy folder: " + ex.GetType().Name + ": " + ex.Message);
        }
    }


    internal static Settings Load()
    {
        Settings s;
        bool existed = File.Exists(FilePath);
        FirstRun = !existed;
        string? plainKey = null;
        try
        {
            if (existed)
            {
                var text = File.ReadAllText(FilePath);
                s = JsonSerializer.Deserialize<Settings>(text) ?? new Settings();
                // up to 2.0.0 the Gemini key was written as plain text
                plainKey = (JsonNode.Parse(text) as JsonObject)?["GeminiVoiceApiKey"]?.GetValue<string>();
            }
            else s = new Settings();
        }
        catch (Exception ex)
        {
            Log.Write("settings: unreadable, starting fresh (" + ex.GetType().Name + ")");
            s = new Settings();
        }
        if (!string.IsNullOrEmpty(plainKey))
        {
            if (s.GeminiVoiceApiKey.Length == 0) s.GeminiVoiceApiKey = plainKey;
            s.Save();   // written again without the plain key
        }

        // up to 1.0.0 the default folder was called "Verbit": settings carried it forward and every start
        // recreated the folder. Rewrite such paths and fold the leftovers into the real folder.
        s.VerjotFolder = FixLegacyPath(s.VerjotFolder);
        s.NotesFolder = FixLegacyPath(s.NotesFolder);
        s.MeetingsFolder = FixLegacyPath(s.MeetingsFolder);

        if (existed) s.Onboarded = true;   // people who already use it never get the welcome steps
        if (s.Version < CurrentVersion)
        {
            // v3: glass was unreadable and the waves too much → solid & calm
            s.GlassOpacity = 1;
            s.LiquidWaves = false;
            // v4: a place kept per program read as "it moved by itself"; off once, and the places go with it
            if (s.Version < 4)
            {
                s.PlacePerApp = false;
                s.AppPlaces.Clear();
            }
            s.Version = CurrentVersion;
        }
        return s;
    }

    // ------------------------------------------------------------------ --safe

    /// <summary>--safe: what 1.8.0 added is off for this run. Only in memory: the file keeps the user's values.</summary>
    public static bool Safe { get; private set; }

    /// <summary>Per setting: the user's own value and the one --safe put in its place.</summary>
    private Dictionary<string, (JsonNode? Own, JsonNode? Safe)>? _safeSwaps;

    public void EnterSafeMode()
    {
        Safe = true;
        var own = JsonSerializer.SerializeToNode(this) as JsonObject;
        ShowLevels = false;
        ShowProgress = false;
        FollowMonitor = false;
        Karaoke = false;
        PillExtra = 0;
        Roundness = 100;
        IdleOpacity = 100;
        Font = "";
        GeminiVoiceApiKey = "";
        Onboarded = true;
        SeenVersion = AppInfo.Version;
        var safe = JsonSerializer.SerializeToNode(this) as JsonObject;
        _safeSwaps = [];
        if (own == null || safe == null) return;
        foreach (var (name, value) in safe)
            if (!JsonNode.DeepEquals(own[name], value)) _safeSwaps[name] = (own[name]?.DeepClone(), value?.DeepClone());
        Log.Write("safe mode: " + (_safeSwaps.Count == 0 ? "nothing to switch off" : "off for this run: " + string.Join(", ", _safeSwaps.Keys)));
    }

    /// <summary>Demo / screenshot mode: never touch the user's files.</summary>
    public static bool ReadOnly { get; set; }

    private static readonly object WriteLock = new();
    private Timer? _saveSoon;
    private int _saveSoonPending;

    public void Save()
    {
        Interlocked.Exchange(ref _saveSoonPending, 0);
        _saveSoon?.Change(Timeout.Infinite, Timeout.Infinite);
        if (ReadOnly) return;
        Write(Snapshot());
    }

    /// <summary>
    /// Saves after 500 ms without changes, off the UI thread, the latest state: for sliders and scrubbers, which
    /// change many times a second (each change used to write the file).
    /// </summary>
    public void SaveSoon()
    {
        if (ReadOnly) return;
        Interlocked.Exchange(ref _saveSoonPending, 1);
        _saveSoon ??= new Timer(_ => SaveSoonNow());
        _saveSoon.Change(500, Timeout.Infinite);
    }

    /// <summary>A pending <see cref="SaveSoon"/> is written now (on exit).</summary>
    public void Flush()
    {
        if (Interlocked.Exchange(ref _saveSoonPending, 0) == 1) Save();
    }

    private void SaveSoonNow()
    {
        if (Interlocked.Exchange(ref _saveSoonPending, 0) == 0) return;
        // the values are read where they are changed (the UI thread), the file is written here
        var dispatcher = System.Windows.Application.Current?.Dispatcher;
        string? json = null;
        try { json = dispatcher == null || dispatcher.CheckAccess() ? Snapshot() : dispatcher.Invoke(Snapshot); }
        catch (Exception ex) { Log.Write("settings: save soon: " + ex.GetType().Name); }
        if (json != null) Write(json);
    }

    private string Snapshot()
    {
        var json = JsonSerializer.SerializeToNode(this) as JsonObject ?? [];
        // a value --safe changed goes back to the user's own, unless the user changed it in this run
        foreach (var (name, (own, safe)) in _safeSwaps ?? [])
            if (JsonNode.DeepEquals(json[name], safe)) json[name] = own?.DeepClone();
        return json.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
    }

    private static void Write(string json)
    {
        lock (WriteLock)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
                // write to a temp file and swap: a kill in the middle can't leave a half-written settings file
                var tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, json);
                File.Move(tmp, FilePath, overwrite: true);
            }
            catch (Exception ex) { Log.Write("settings: not saved (" + ex.GetType().Name + ")"); }
        }
    }
}
