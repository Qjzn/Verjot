using DynamicIsland.Services;
using Xunit;

namespace DynamicIsland.Tests;

/// <summary>
/// "I opened the program myself, so its notice is done": a notice leaves the list when the program it
/// came from comes to the front, and nothing else does.
/// </summary>
public class NotificationHubTests
{
    private static Notice Note(string process, string? exe = null, bool read = false, string title = "t") => new()
    {
        Sender = new Sender { Name = process, Process = process, ExePath = exe },
        Title = title, Body = "b", At = DateTime.Now, Read = read,
    };

    [Fact]
    public void The_program_in_front_takes_its_own_notices_with_it()
    {
        var hub = new NotificationHub();
        hub.Add(Note("Weixin", title: "one"));
        hub.Add(Note("Weixin", title: "two"));
        hub.Add(Note("explorer", title: "three"));

        var removed = hub.RemoveFromProgram("Weixin", null);

        Assert.Equal(2, removed.Count);
        Assert.Equal(1, hub.Unread);
        Assert.Single(hub.Items);
        Assert.Equal("explorer", hub.Items[0].Sender.Process);
    }

    [Fact]
    public void The_exe_path_is_enough_when_the_process_name_differs()
    {
        var hub = new NotificationHub();
        hub.Add(Note("WeChatAppEx", @"D:\Weixin\Weixin.exe"));

        var removed = hub.RemoveFromProgram(null, @"d:\weixin\weixin.exe");   // same file, another spelling

        Assert.Single(removed);
        Assert.Empty(hub.Items);
    }

    [Fact]
    public void Read_cards_stay_as_history()
    {
        var hub = new NotificationHub();
        hub.Add(Note("Weixin", read: true));

        Assert.Empty(hub.RemoveFromProgram("Weixin", null));
        Assert.Single(hub.Items);
    }

    [Fact]
    public void Another_program_changes_nothing()
    {
        var hub = new NotificationHub();
        hub.Add(Note("Weixin", title: "one"));
        hub.Add(Note("WXWork", title: "two"));

        Assert.Empty(hub.RemoveFromProgram("explorer", @"C:\Windows\explorer.exe"));
        Assert.Equal(2, hub.Unread);
    }

    [Fact]
    public void Nothing_to_match_never_throws()
    {
        var hub = new NotificationHub();
        hub.Add(Note("Weixin"));

        Assert.Empty(hub.RemoveFromProgram(null, null));
        Assert.Empty(hub.RemoveFromProgram("", ""));
        Assert.Equal(1, hub.Unread);
    }
}