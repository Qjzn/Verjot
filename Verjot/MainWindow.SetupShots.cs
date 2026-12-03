#if DEBUG
using System.IO;
using System.Windows;
using System.Windows.Media;
using DynamicIsland.Services;

namespace DynamicIsland;

/// <summary>
/// <c>--run setup &lt;dir&gt;</c>：把首次运行的两张提示卡拍下来，确认文字不挤、不截断。
/// </summary>
public partial class MainWindow
{
    private async Task SetupShotsAsync(string dir)
    {
        Directory.CreateDirectory(dir);
        _setupDir = dir;
        if (_hidden) ShowIsland();
        SetMode(Mode.Compact);
        await Task.Delay(600);

        ShowToast("\uE720", "岛记已就绪", "Ctrl+Alt+J 速记 · Ctrl+Alt+L 会议录音（设置里可改）",
            ms: 14000, keep: true, force: true);
        await Task.Delay(1200);
        await Shot("setup-1-hotkeys");

        await Task.Delay(1400);
        ShowToast("\uE7BA", "还差三处设置",
            "① 通知权限 ② 微信消息详情 ③ 麦克风 · 点这里开通知",
            onClick: () => { }, ms: 22000, keep: true, force: true);
        await Task.Delay(1200);
        await Shot("setup-2-permissions");
    }

    private async Task Shot(string name)
    {
        var shot = GrabAt(2.0);
        if (shot == null) return;
        ScreenGrab.SavePng(shot, Path.Combine(_setupDir, name + ".png"));
        await Task.Delay(50);
    }

    private string _setupDir = "";
}
#endif