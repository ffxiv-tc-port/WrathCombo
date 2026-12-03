#region

using System;
using ECommons.GameHelpers;
using WrathCombo.CustomComboNS.Functions;

#endregion

namespace WrathCombo.AutoRotation;

public class AutoRotationConfigIPCWrapper(AutoRotationConfig? config)
{
    public bool Enabled =>
        P?.UIHelper?.AutoRotationStateControlled()?.state ??
        config?.Enabled ??
        false;

    public bool InCombatOnly
    {
        get
        {
            var checkControlled =
                P.UIHelper.AutoRotationConfigControlled("InCombatOnly");
            return checkControlled is not null
                ? checkControlled.Value.state == 1
                : config.InCombatOnly;
        }
    }

    public DPSRotationMode DPSRotationMode
    {
        get
        {
            var checkControlled =
                P.UIHelper.AutoRotationConfigControlled("DPSRotationMode");
            return checkControlled is not null
                ? Enum.Parse<DPSRotationMode>(checkControlled.Value.state.ToString())
                : config.DPSRotationMode;
        }
    }

    public HealerRotationMode HealerRotationMode
    {
        get
        {
            var checkControlled =
                P.UIHelper.AutoRotationConfigControlled("HealerRotationMode");
            return checkControlled is not null
                ? Enum.Parse<HealerRotationMode>(
                    checkControlled.Value.state.ToString())
                : config.HealerRotationMode;
        }
    }

    public DPSSettingsIPCWrapper DPSSettings => new(config.DPSSettings);

    public HealerSettingsIPCWrapper HealerSettings => new(config.HealerSettings);

    public bool OrbwalkerIntegration
    {
        get
        {
            var checkControlled =
                P.UIHelper.AutoRotationConfigControlled("OrbwalkerIntegration");
            return checkControlled is not null
                ? checkControlled.Value.state == 1
                : config.OrbwalkerIntegration;
        }
    }

    public bool BypassQuest
    {
        get
        {
            var checkControlled =
                P.UIHelper.AutoRotationConfigControlled("BypassQuest");
            return checkControlled is not null
                ? checkControlled.Value.state == 1
                : config.BypassQuest;
        }
    }

    public bool BypassFATE
    {
        get
        {
            var checkControlled =
                P.UIHelper.AutoRotationConfigControlled("BypassFATE");
            return checkControlled is not null
                ? checkControlled.Value.state == 1
                : config.BypassFATE;
        }
    }

    #region Direct Pass-Throughs (no IPC check)

    public bool BypassBuffs => config.BypassBuffs;

    public int CombatDelay => config.CombatDelay;

    public int Throttler => config.Throttler;

    public float QueueWindow => QueueTiming.Sanitize(config.QueueWindow);

    public bool DeepDungeonPullSafety => config.DeepDungeonPullSafety;

    public bool DeepDungeonAoeSpareUnengaged => config.DeepDungeonAoeSpareUnengaged;

    public bool BossModAoeAvoid => config.BossModAoeAvoid;

    public bool BossModHoldPause => config.BossModHoldPause;

    public bool BypassDailyDutyHunt => config.BypassDailyDutyHunt;

    #endregion
}

public class DPSSettingsIPCWrapper(DPSSettings settings)
{
    public bool FATEPriority
    {
        get
        {
            var checkControlled =
                P.UIHelper.AutoRotationConfigControlled("FATEPriority");
            return checkControlled is not null
                ? checkControlled.Value.state == 1
                : settings.FATEPriority;
        }
    }

    public bool QuestPriority
    {
        get
        {
            var checkControlled =
                P.UIHelper.AutoRotationConfigControlled("QuestPriority");
            return checkControlled is not null
                ? checkControlled.Value.state == 1
                : settings.QuestPriority;
        }
    }

    public bool OnlyAttackInCombat
    {
        get
        {
            var checkControlled =
                P.UIHelper.AutoRotationConfigControlled("OnlyAttackInCombat");
            return checkControlled is not null
                ? checkControlled.Value.state == 1
                : settings.OnlyAttackInCombat;
        }
    }

    /// <summary>
    ///     生效的「AoE 傷害功能所需目標數」。
    ///     優先權：IPC 租約 &gt; 目前職業的覆寫 &gt; 全域值。
    /// </summary>
    public int? DPSAoETargets => ResolveAoETargets(settings).Value;

    /// <summary>
    ///     把 ClassJob RowId 正規化成「職業」id —— 沒轉職石時 <c>Player.JobId</c> 回的是
    ///     職業階級 id(例如 劍術士 1 而不是 騎士 19)，兩者共用同一組功能設定，
    ///     所以逐職業覆寫的 key 也必須共用，否則裝上轉職石的瞬間設定會靜默消失。
    ///     這裡沿用 WrathCombo 本來就在用的那份對照(ActionReplacer 同一支)。
    /// </summary>
    internal static uint NormalizeJobId(uint jobId) =>
        CustomComboFunctions.JobIDs.ClassToJob(jobId);

    /// <summary>
    ///     解析「AoE 傷害功能所需目標數」的生效值與來源。
    ///     🔴 逐職業覆寫刻意只在這裡解析，判定處與 UI 都走這支 —— 若在判定處直接讀
    ///     <see cref="DPSSettings.DPSAoETargetsPerJob" />，IPC 租約的接管就會被職業覆寫
    ///     繞過去，而且完全沒有徵兆。
    /// </summary>
    internal static (int? Value, AoETargetsSource Source) ResolveAoETargets(
        DPSSettings settings)
    {
        var checkControlled =
            P.UIHelper.AutoRotationConfigControlled("DPSAoETargets");
        if (checkControlled is not null)
            return (checkControlled.Value.state, AoETargetsSource.Lease);

        if (settings.TryGetJobOverride(NormalizeJobId(Player.JobId), out var jobValue))
            return (jobValue, AoETargetsSource.Job);

        return (settings.DPSAoETargets, AoETargetsSource.Global);
    }

    #region Direct Pass-Throughs (no IPC check)

    public bool PreferNonCombat => settings.PreferNonCombat;

    public float MaxDistance => settings.MaxDistance;

    public bool AlwaysSelectTarget => settings.AlwaysSelectTarget;

    public bool AoEIgnoreManual => settings.AoEIgnoreManual;

    #endregion
}

public class HealerSettingsIPCWrapper(HealerSettings settings)
{
    public int SingleTargetHPP =>
        P.UIHelper.AutoRotationConfigControlled("SingleTargetHPP")?.state
        ?? settings.SingleTargetHPP;

    public int AoETargetHPP =>
        P.UIHelper.AutoRotationConfigControlled("AoETargetHPP")?.state
        ?? settings.AoETargetHPP;

    public int SingleTargetRegenHPP =>
        P.UIHelper.AutoRotationConfigControlled("SingleTargetRegenHPP")?.state
        ?? settings.SingleTargetRegenHPP;

    public bool ManageKardia
    {
        get
        {
            var checkControlled =
                P.UIHelper.AutoRotationConfigControlled("ManageKardia");
            return checkControlled is not null
                ? checkControlled.Value.state == 1
                : settings.ManageKardia;
        }
    }

    public bool AutoRez
    {
        get
        {
            var checkControlled =
                P.UIHelper.AutoRotationConfigControlled("AutoRez");
            return checkControlled is not null
                ? checkControlled.Value.state == 1
                : settings.AutoRez;
        }
    }

    public bool AutoRezDPSJobs
    {
        get
        {
            var checkControlled =
                P.UIHelper.AutoRotationConfigControlled("AutoRezDPSJobs");
            return checkControlled is not null
                ? checkControlled.Value.state == 1
                : settings.AutoRezDPSJobs;
        }
    }

    public bool AutoRezOutOfParty
    {
        get
        {
            var checkControlled =
                P.UIHelper.AutoRotationConfigControlled("AutoRezOutOfParty");
            return checkControlled is not null
                ? checkControlled.Value.state == 1
                : settings.AutoRezOutOfParty;
        }
    }

    public bool AutoCleanse
    {
        get
        {
            var checkControlled =
                P.UIHelper.AutoRotationConfigControlled("AutoCleanse");
            return checkControlled is not null
                ? checkControlled.Value.state == 1
                : settings.AutoCleanse;
        }
    }

    public bool IncludeNPCs
    {
        get
        {
            var checkControlled =
                P.UIHelper.AutoRotationConfigControlled("IncludeNPCs");
            return checkControlled is not null
                ? checkControlled.Value.state == 1
                : settings.IncludeNPCs;
        }
    }

    #region Direct Pass-Throughs (no IPC check)

    public bool AutoRezRequireSwift => settings.AutoRezRequireSwift;

    public int? AoEHealTargetCount => settings.AoEHealTargetCount;

    public int HealDelay => settings.HealDelay;

    public bool KardiaTanksOnly => settings.KardiaTanksOnly;

    public bool PreEmptiveHoT => settings.PreEmptiveHoT;

    #endregion
}
