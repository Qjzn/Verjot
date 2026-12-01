using System.IO;
using DynamicIsland.Services;
using Xunit;

namespace DynamicIsland.Tests;

/// <summary>
/// The clipboard history is written to disk so it is there again after a restart. These tests keep it in a
/// temporary folder — never the user's own history.
/// </summary>
public class ClipboardStoreTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "atoll-clips-" + Guid.NewGuid().ToString("N"));

    public ClipboardStoreTests()
    {
        Directory.CreateDirectory(_dir);
        ClipboardStore.FolderOverride = _dir;
    }

    public void Dispose()
    {
        ClipboardStore.FolderOverride = null;
        try { Directory.Delete(_dir, true); } catch (IOException) { }
    }

    [Fact]
    public void Copies_survive_a_restart()
    {
        var items = new List<ClipEntry>
        {
            new() { Kind = "text", Text = "最新的一条", At = DateTime.Now },
            new() { Kind = "files", Files = [@"C:\a\b.pdf"], At = DateTime.Now.AddMinutes(-5) },
            new() { Kind = "text", Text = "更早的一条", At = DateTime.Now.AddMinutes(-9) },
        };

        ClipboardStore.Save(items);
        var back = ClipboardStore.Load();

        Assert.Equal(3, back.Count);
        Assert.Equal("最新的一条", back[0].Text);      // newest first, as the page shows them
        Assert.Equal(@"C:\a\b.pdf", back[1].Files[0]);
        Assert.Equal("更早的一条", back[2].Text);
    }

    [Fact]
    public void The_file_holds_no_more_than_the_limit()
    {
        var many = Enumerable.Range(0, ClipboardStore.MaxItems + 20)
            .Select(i => new ClipEntry { Text = "条目 " + i, At = DateTime.Now.AddSeconds(-i) })
            .ToList();

        ClipboardStore.Save(many);

        Assert.Equal(ClipboardStore.MaxItems, ClipboardStore.Load().Count);
    }

    [Fact]
    public void An_empty_or_broken_file_is_no_history_rather_than_an_error()
    {
        File.WriteAllText(Path.Combine(_dir, "history.json"), "{ not json");
        Assert.Empty(ClipboardStore.Load());
    }

    [Fact]
    public void Clear_leaves_nothing_behind()
    {
        ClipboardStore.Save([new ClipEntry { Text = "一条", At = DateTime.Now }]);
        Assert.Single(ClipboardStore.Load());

        ClipboardStore.Clear();

        Assert.Empty(ClipboardStore.Load());
        Assert.False(File.Exists(Path.Combine(_dir, "history.json")));
    }
}
