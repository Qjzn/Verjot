namespace DynamicIsland.Services;

/// <summary>Something that came in: a system toast with its text, or a messenger that blinked in the taskbar.</summary>
public sealed class Notice
{
    public long Id;
    public Sender Sender = new();
    public string Title = "";
    public string Body = "";
    public DateTime At;
    /// <summary>False for a taskbar blink: "new messages", without the text (WeChat and WeCom send no system toasts).</summary>
    public bool HasBody = true;
    /// <summary>A taskbar blink: the window to bring up.</summary>
    public IntPtr Window;
    public bool Read;
    /// <summary>The same message came again within a moment.</summary>
    public int Repeat;
}

/// <summary>Everything that came in, newest first, and what has not been looked at yet.</summary>
public sealed class NotificationHub
{
    public const int MaxItems = 200;

    private readonly List<Notice> _items = [];   // newest first
    public event Action<Notice>? Added;
    public event Action? Changed;

    /// <summary>A snapshot: the UI can enumerate while a background thread adds to the live list.</summary>
    public IReadOnlyList<Notice> Items { get { lock (_items) { return _items.ToList(); } } }
    public int Unread => _items.Count(n => !n.Read);
    public int UnreadOf(NoticeSource source) => _items.Count(n => !n.Read && n.Sender.Source == source);

    /// <summary>
    /// A new notice on top. The same message again within 20 seconds only counts on the one before it (a
    /// messenger repeating its toast), so a busy chat does not flood the list.
    /// </summary>
    public bool Add(Notice notice)
    {
        lock (_items)
        {
            if (_items.FirstOrDefault() is { } top && !top.Read && Same(top, notice) && DateTime.Now - top.At < TimeSpan.FromSeconds(20))
            {
                top.Repeat++;
                top.At = notice.At;
                Changed?.Invoke();
                return false;
            }
            _items.Insert(0, notice);
            if (_items.Count > MaxItems) _items.RemoveRange(MaxItems, _items.Count - MaxItems);
        }
        Added?.Invoke(notice);
        Changed?.Invoke();
        return true;
    }

    private static bool Same(Notice a, Notice b) =>
        a.Sender.Name == b.Sender.Name && a.Title == b.Title && a.Body == b.Body && a.HasBody == b.HasBody;

    /// <summary>
    /// A program was opened by hand (the user read the message in the app itself): its unread notices are
    /// done — they leave the list, and the unread count drops, exactly as if each had been clicked. Read
    /// cards stay: they are history, not news. Matching is by executable path, or by process name.
    /// </summary>
    public List<Notice> RemoveFromProgram(string? process, string? exe)
    {
        List<Notice> removed;
        lock (_items)
        {
            removed = _items.Where(n => !n.Read && FromProgram(n.Sender, process, exe)).ToList();
            foreach (var n in removed) _items.Remove(n);
        }
        if (removed.Count > 0) Changed?.Invoke();
        return removed;
    }

    /// <summary>Does this notice come from that program? Same executable, or the same process name.</summary>
    public static bool FromProgram(Sender sender, string? process, string? exe)
    {
        if (!string.IsNullOrEmpty(exe) && sender.ExePath is { Length: > 0 } path
            && path.Equals(exe, StringComparison.OrdinalIgnoreCase)) return true;
        return !string.IsNullOrEmpty(process) && sender.Process is { Length: > 0 } name
            && name.Equals(process, StringComparison.OrdinalIgnoreCase);
    }

    public void MarkRead(Notice notice)
    {
        if (notice.Read) return;
        notice.Read = true;
        Changed?.Invoke();
    }

    /// <summary>
    /// A program was opened through one of its notices: its whole pile counts as read (like on the phone, where
    /// tapping the badge clears it). "Same sender" = same kind (微信 / 企业微信 / …) and the same name.
    /// </summary>
    public void MarkSenderRead(Sender sender)
    {
        bool any = false;
        lock (_items)
            foreach (var n in _items)
                if (!n.Read && n.Sender.Source == sender.Source && n.Sender.Name == sender.Name) { n.Read = true; any = true; }
        if (any) Changed?.Invoke();
    }

    public void MarkAllRead()
    {
        bool any = false;
        lock (_items) foreach (var n in _items) { if (!n.Read) { n.Read = true; any = true; } }
        if (any) Changed?.Invoke();
    }

    public void Remove(Notice notice)
    {
        lock (_items) if (!_items.Remove(notice)) return;
        Changed?.Invoke();
    }

    /// <summary>"Clear": of one source, or everything. Returns what was taken out, so an undo can put it back.</summary>
    public List<Notice> Clear(NoticeSource? of)
    {
        List<Notice> removed;
        lock (_items)
        {
            removed = _items.Where(n => of == null || n.Sender.Source == of).ToList();
            _items.RemoveAll(n => of == null || n.Sender.Source == of);
        }
        if (removed.Count > 0) Changed?.Invoke();
        return removed;
    }

    /// <summary>
    /// Undo of a "Clear": the notices go back where they were by time. No <see cref="Added"/> — they are not
    /// news again, so no toast pops for them; the list and the unread count are simply as before.
    /// </summary>
    public void Restore(IEnumerable<Notice> notices)
    {
        bool any = false;
        lock (_items)
        {
            foreach (var n in notices)
            {
                if (_items.Contains(n)) continue;
                int at = _items.FindIndex(x => x.At < n.At);   // newest first
                _items.Insert(at < 0 ? _items.Count : at, n);
                any = true;
            }
            if (_items.Count > MaxItems) _items.RemoveRange(MaxItems, _items.Count - MaxItems);
        }
        if (any) Changed?.Invoke();
    }
}
