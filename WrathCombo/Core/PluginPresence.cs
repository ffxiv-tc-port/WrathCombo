#region

using System;
using Dalamud.Plugin;
using ECommons.DalamudServices;

#endregion

namespace WrathCombo.Core;

/// <summary> 別的插件此刻有沒有載入：<c>IsLoaded</c> 即時讀，找是哪一份插件的列舉每 5 秒才重做一次。 </summary>
/// <remarks> 只在框架執行緒用、不加鎖。符合的有好幾份時取已載入的那份；重新安裝後最多晚 5 秒才認得新的那份。 </remarks>
internal sealed class PluginPresence(Func<string, bool> matchesInternalName)
{
    private IExposedPlugin? _plugin;
    private long _lookupAt;

    internal bool Loaded(long now)
    {
        if (now >= _lookupAt)
        {
            _lookupAt = now + 5_000;
            _plugin = null;
            foreach (var p in Svc.PluginInterface.InstalledPlugins)
            {
                if (!matchesInternalName(p.InternalName))
                    continue;
                _plugin = p;
                if (p.IsLoaded)
                    break;
            }
        }
        return _plugin is { IsLoaded: true };
    }
}
