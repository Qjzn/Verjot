using System.Reflection;

namespace DynamicIsland.Services;

/// <summary>
/// The version the user sees. It must be the one the release is cut from: <c>&lt;Version&gt;</c> in the project
/// file, which lands in the assembly's informational version. (The assembly version is left at its default
/// 1.0.0.0 on purpose — reading that is what made the settings page say v1.0.0 for a 2.x release.)
/// </summary>
public static class AppInfo
{
    public static string Version
    {
        get
        {
            try
            {
                var asm = Assembly.GetExecutingAssembly();
                string? info = asm.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
                if (!string.IsNullOrWhiteSpace(info))
                {
                    int plus = info.IndexOf('+');          // "2.0.3+abc1234" → "2.0.3"
                    return plus > 0 ? info[..plus] : info;
                }
                return asm.GetName().Version?.ToString(3) ?? "0.0.0";
            }
            catch { return "0.0.0"; }
        }
    }

    /// <summary>"岛记 v2.0.3"</summary>
    public static string Label => "岛记 v" + Version;
}
