#if DEBUG
using System.IO;
using System.Windows;
using DynamicIsland.Services;

namespace DynamicIsland;

/// <summary>
/// <c>--run countcheck &lt;dir&gt;</c>：验证通知页的计数行会**实时**跟着变化——
/// 点掉一条（标记已读）与移除一条后，数字必须立刻变，而不是等切换页签。
/// </summary>
public partial class MainWindow
{
    private async Task CountCheckAsync(string dir)
    {
        Directory.CreateDirectory(dir);
        var log = new List<string>();
        if (_hidden) ShowIsland();
        SetMode(Mode.Expanded);
        TabNotify.IsChecked = true;
        await Task.Delay(700);

        for (int i = 0; i < 3; i++)
            _alerts.Add(new Notice
            {
                Id = Interlocked.Increment(ref _alertIds),
                Sender = new Sender { Name = "测试" + i, Source = NoticeSource.Other },
                Title = "标题" + i, Body = "正文" + i, HasBody = true, At = DateTime.Now,
            });
        await Task.Delay(500);
        log.Add($"seeded 3      -> '{NotifyCount.Text}'");

        var first = _alerts.Items[0];
        _alerts.MarkRead(first);                 // what a click does first
        await Task.Delay(400);
        log.Add($"marked read   -> '{NotifyCount.Text}'  | {(NotifyCount.Text.Contains("未读 2") ? "PASS" : "FAIL")}");

        _alerts.Remove(first);                   // the card leaves the list
        await Task.Delay(400);
        log.Add($"removed       -> '{NotifyCount.Text}'  | {(NotifyCount.Text.Contains("共 2 条") ? "PASS" : "FAIL")}");

        File.WriteAllLines(Path.Combine(dir, "count.txt"), log);
        await Task.Delay(100);
    }
}
#endif
