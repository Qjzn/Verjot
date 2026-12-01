using System.Text;
using System.Windows.Input;

namespace DynamicIsland.Services;

/// <summary>
/// One keyboard shortcut, in the form the settings file keeps: "Ctrl+Alt+O". The order is always
/// Ctrl, Alt, Shift, Win, then the key — so the same combination always writes the same text, and two
/// shortcuts can be compared as strings.
/// </summary>
public readonly record struct Hotkey(uint Mods, uint Vk)
{
    public const uint ModAlt = Native.MOD_ALT;        // 0x1
    public const uint ModControl = Native.MOD_CONTROL; // 0x2
    public const uint ModShift = 0x4;
    public const uint ModWin = 0x8;

    /// <summary>No shortcut: the action is switched off.</summary>
    public bool IsEmpty => Vk == 0;

    /// <summary>
    /// A bare key (no Ctrl/Alt/Win) would swallow a key the user needs for typing everywhere. Shift alone
    /// is not enough either — Shift+A is just a capital A. So at least one of Ctrl / Alt / Win is required.
    /// </summary>
    public bool IsUsable => !IsEmpty && (Mods & (ModControl | ModAlt | ModWin)) != 0;

    /// <summary>"Ctrl+Alt+O", or "" when empty.</summary>
    public override string ToString()
    {
        if (IsEmpty) return "";
        var sb = new StringBuilder();
        if ((Mods & ModControl) != 0) sb.Append("Ctrl+");
        if ((Mods & ModAlt) != 0) sb.Append("Alt+");
        if ((Mods & ModShift) != 0) sb.Append("Shift+");
        if ((Mods & ModWin) != 0) sb.Append("Win+");
        sb.Append(KeyName(Vk));
        return sb.ToString();
    }

    /// <summary>Reads "Ctrl+Alt+O" back. Anything unrecognised becomes an empty (off) shortcut.</summary>
    public static Hotkey Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return default;
        uint mods = 0, vk = 0;
        foreach (var raw in text.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            switch (raw.ToLowerInvariant())
            {
                case "ctrl": case "control": mods |= ModControl; continue;
                case "alt": mods |= ModAlt; continue;
                case "shift": mods |= ModShift; continue;
                case "win": case "windows": case "meta": mods |= ModWin; continue;
            }
            vk = KeyVk(raw);
            if (vk == 0) return default;   // an unknown key: better off than half-registered
        }
        return vk == 0 ? default : new Hotkey(mods, vk);
    }

    /// <summary>The combination a real key press makes, or default when only modifiers are held so far.</summary>
    public static Hotkey FromKey(Key key, ModifierKeys mods)
    {
        // WPF reports Alt as SystemKey; the modifiers come from Keyboard.Modifiers, which is already right.
        int vk = KeyInterop.VirtualKeyFromKey(key);
        if (vk == 0 || IsModifierVk((uint)vk)) return default;
        uint m = 0;
        if (mods.HasFlag(ModifierKeys.Control)) m |= ModControl;
        if (mods.HasFlag(ModifierKeys.Alt)) m |= ModAlt;
        if (mods.HasFlag(ModifierKeys.Shift)) m |= ModShift;
        if (mods.HasFlag(ModifierKeys.Windows)) m |= ModWin;
        return new Hotkey(m, (uint)vk);
    }

    /// <summary>Ctrl / Alt / Shift / Win themselves: pressing one is not a shortcut yet.</summary>
    public static bool IsModifierVk(uint vk) => vk is
        0x10 or 0x11 or 0x12 or 0xA0 or 0xA1 or 0xA2 or 0xA3 or 0xA4 or 0xA5 or 0x5B or 0x5C;

    /// <summary>Letters, digits, F-keys and the named keys, as a virtual key code.</summary>
    private static uint KeyVk(string name)
    {
        if (name.Length == 1)
        {
            char c = char.ToUpperInvariant(name[0]);
            if (c is >= 'A' and <= 'Z' or >= '0' and <= '9') return c;
            return c switch
            {
                '-' => 0xBD, '=' => 0xBB, ',' => 0xBC, '.' => 0xBE, '/' => 0xBF,
                ';' => 0xBA, '\'' => 0xDE, '[' => 0xDB, ']' => 0xDD, '\\' => 0xDC, '`' => 0xC0,
                _ => 0,
            };
        }
        if (name.Length is 2 or 3 && (name[0] is 'f' or 'F') && uint.TryParse(name[1..], out uint f) && f is >= 1 and <= 24)
            return 0x6F + f;   // VK_F1 = 0x70
        string n = name.ToLowerInvariant();
        if (n.Length == 7 && n.StartsWith("numpad", StringComparison.Ordinal) && n[6] is >= '0' and <= '9')
            return 0x60 + (uint)(n[6] - '0');
        return n switch
        {
            "space" => 0x20, "enter" or "return" => 0x0D, "tab" => 0x09, "esc" or "escape" => 0x1B,
            "back" or "backspace" => 0x08, "delete" or "del" => 0x2E, "insert" or "ins" => 0x2D,
            "home" => 0x24, "end" => 0x23, "pageup" or "pgup" => 0x21, "pagedown" or "pgdn" => 0x22,
            "up" => 0x26, "down" => 0x28, "left" => 0x25, "right" => 0x27,
            "printscreen" or "prtsc" => 0x2C, "pause" => 0x13, "capslock" => 0x14,
            "numlock" => 0x90, "scrolllock" => 0x91, "apps" or "menu" => 0x5D,
            "multiply" => 0x6A, "add" => 0x6B, "subtract" => 0x6D, "decimal" => 0x6E, "divide" => 0x6F,
            _ => 0,
        };
    }

    /// <summary>The key's own name, the way it is written on the keyboard.</summary>
    public static string KeyName(uint vk)
    {
        if (vk is >= 0x41 and <= 0x5A or >= 0x30 and <= 0x39) return ((char)vk).ToString();
        if (vk is >= 0x70 and <= 0x87) return "F" + (vk - 0x6F);
        if (vk is >= 0x60 and <= 0x69) return "NumPad" + (vk - 0x60);
        return vk switch
        {
            0x20 => "Space", 0x0D => "Enter", 0x09 => "Tab", 0x1B => "Esc", 0x08 => "Backspace",
            0x2E => "Delete", 0x2D => "Insert", 0x24 => "Home", 0x23 => "End",
            0x21 => "PageUp", 0x22 => "PageDown",
            0x26 => "Up", 0x28 => "Down", 0x25 => "Left", 0x27 => "Right",
            0x2C => "PrintScreen", 0x13 => "Pause", 0x14 => "CapsLock",
            0x90 => "NumLock", 0x91 => "ScrollLock", 0x5D => "Apps",
            0xBD => "-", 0xBB => "=", 0xBC => ",", 0xBE => ".", 0xBF => "/",
            0xBA => ";", 0xDE => "'", 0xDB => "[", 0xDD => "]", 0xDC => "\\", 0xC0 => "`",
            0x6A => "Multiply", 0x6B => "Add", 0x6D => "Subtract", 0x6E => "Decimal", 0x6F => "Divide",
            _ => "Key" + vk,
        };
    }
}

/// <summary>The actions a global shortcut can trigger. The ids are the ones Windows reports back.</summary>
public enum HotkeyAction
{
    Open = 7,        // open / fold the island
    Hide = 1,        // show / hide it altogether
    Theme = 2,       // dark ↔ light
    Meeting = 20,    // start / end the meeting recording
    Bookmark = 21,   // mark a moment in the recording
    Note = 22,       // the quick note
}

/// <summary>
/// Every global shortcut in one place: what it does, its id, its default, and where the user's choice is kept.
/// Registration, conflict checks and the menu hints all read this table, so a shortcut can never be registered
/// in one place and described in another.
/// </summary>
public static class Hotkeys
{
    /// <summary>One row: the action, its Windows id, the shipped default, and how to read/write the choice.</summary>
    public sealed record Entry(HotkeyAction Action, int Id, string Default, Func<Settings, string> Get, Action<Settings, string> Set);

    public static readonly Entry[] All =
    [
        new(HotkeyAction.Open,     7, "Ctrl+Alt+O", s => s.OpenHotkey,     (s, v) => s.OpenHotkey = v),
        new(HotkeyAction.Hide,     1, "Ctrl+Alt+I", s => s.HideHotkey,     (s, v) => s.HideHotkey = v),
        new(HotkeyAction.Theme,    2, "Ctrl+Alt+T", s => s.ThemeHotkey,    (s, v) => s.ThemeHotkey = v),
        new(HotkeyAction.Meeting, 20, "Ctrl+Alt+L", s => s.MeetingHotkey,  (s, v) => s.MeetingHotkey = v),
        new(HotkeyAction.Bookmark,21, "Ctrl+Alt+K", s => s.BookmarkHotkey, (s, v) => s.BookmarkHotkey = v),
        new(HotkeyAction.Note,    22, "Ctrl+Alt+J", s => s.NoteHotkey,     (s, v) => s.NoteHotkey = v),
    ];

    public static Entry? Of(HotkeyAction action) => All.FirstOrDefault(e => e.Action == action);

    /// <summary>The user's combination for an action (empty = off).</summary>
    public static Hotkey Current(Settings s, HotkeyAction action) =>
        Of(action) is { } e ? Hotkey.Parse(e.Get(s)) : default;

    /// <summary>The text shown in the menus and hints: the real choice, or "off".</summary>
    public static string Text(Settings s, HotkeyAction action) => Current(s, action).ToString();

    /// <summary>
    /// Another action already using this combination? Two actions on one shortcut would fire together,
    /// so the recorder refuses it and says which one has it.
    /// </summary>
    public static HotkeyAction? OwnerOf(Settings s, Hotkey key, HotkeyAction except)
    {
        if (key.IsEmpty) return null;
        foreach (var e in All)
        {
            if (e.Action == except) continue;
            if (Hotkey.Parse(e.Get(s)) == key) return e.Action;
        }
        return null;
    }

    /// <summary>
    /// The ids this process really holds. A second registration of a combination our own window already
    /// owns fails too, so "can I register this?" cannot tell our own keys from another program's — this
    /// set is the truth, and only a configured key missing from it is someone else's.
    /// </summary>
    private static readonly HashSet<int> Held = [];

    /// <summary>This window really has the key: it works, and no other program owns it.</summary>
    public static bool IsHeld(HotkeyAction action) => Of(action) is { } e && Held.Contains(e.Id);

    /// <summary>
    /// Registers every configured shortcut. Returns the ones another program already owns (they stay off
    /// for this run; the settings keep the user's choice so it works again once that program is gone).
    /// </summary>
    public static List<(HotkeyAction Action, string Text)> RegisterAll(IntPtr hwnd, Settings s)
    {
        var taken = new List<(HotkeyAction, string)>();
        Held.Clear();
        if (hwnd == IntPtr.Zero) return taken;
        foreach (var e in All)
        {
            Native.UnregisterHotKey(hwnd, e.Id);
            var key = Hotkey.Parse(e.Get(s));
            if (key.IsEmpty) continue;   // switched off
            if (!Native.RegisterHotKey(hwnd, e.Id, key.Mods | Native.MOD_NOREPEAT, key.Vk))
            {
                Log.Write($"{key} ({e.Action}) is taken by another program");
                taken.Add((e.Action, key.ToString()));
            }
            else Held.Add(e.Id);
        }
        // one line with the whole picture: "is J taken?" is answerable from the log alone
        Log.Write("shortcuts: " + string.Join(" ", All.Select(e =>
            Hotkey.Parse(e.Get(s)).IsEmpty ? e.Action + ":off" : e.Action + ":" + (Held.Contains(e.Id) ? "ok" : "taken"))));
        return taken;
    }

    /// <summary>Re-registers one action after the user changed it. False when another program owns it.</summary>
    public static bool Register(IntPtr hwnd, Settings s, HotkeyAction action)
    {
        if (Of(action) is not { } e) return true;
        Held.Remove(e.Id);
        if (hwnd == IntPtr.Zero) return true;
        Native.UnregisterHotKey(hwnd, e.Id);
        var key = Hotkey.Parse(e.Get(s));
        if (key.IsEmpty) return true;
        bool ok = Native.RegisterHotKey(hwnd, e.Id, key.Mods | Native.MOD_NOREPEAT, key.Vk);
        if (ok) Held.Add(e.Id);
        else Log.Write($"{key} ({action}) is taken by another program");
        return ok;
    }

    public static void UnregisterAll(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero) return;
        foreach (var e in All) Native.UnregisterHotKey(hwnd, e.Id);
        Held.Clear();
    }

    /// <summary>
    /// The configured keys this run could not get: another program owns them. Keys switched off, and the
    /// ones we hold ourselves, are never in here — that is what makes the settings badge truthful.
    /// </summary>
    public static HashSet<HotkeyAction> TakenNow(Settings s)
    {
        var taken = new HashSet<HotkeyAction>();
        foreach (var e in All)
        {
            if (Hotkey.Parse(e.Get(s)).IsEmpty || Held.Contains(e.Id)) continue;
            taken.Add(e.Action);
        }
        return taken;
    }

    /// <summary>The action an id from WM_HOTKEY belongs to.</summary>
    public static HotkeyAction? ActionOfId(int id) => All.FirstOrDefault(e => e.Id == id)?.Action;
}