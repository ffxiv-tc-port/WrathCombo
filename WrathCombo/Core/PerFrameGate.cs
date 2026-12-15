#region

using System;
using ECommons.DalamudServices;

#endregion

namespace WrathCombo.Core;

/// <summary> 單幀快取的「這一幀算過沒」：同一個 <c>Framework.LastUpdate</c> 只有第一次問回 true。 </summary>
/// <remarks> 只在框架執行緒用、不加鎖。回 true 時呼叫端重算並寫進自己的快取，回 false 時直接回快取。 </remarks>
internal sealed class PerFrameGate
{
    private DateTime _frame;
    private bool _primed;

    internal bool IsNewFrame()
    {
        var frame = Svc.Framework.LastUpdate;
        if (_primed && frame == _frame)
            return false;

        _primed = true;
        _frame = frame;
        return true;
    }
}
