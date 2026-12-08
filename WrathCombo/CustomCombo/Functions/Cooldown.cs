using Dalamud.Game.ClientState.Objects.Types;
using FFXIVClientStructs.FFXIV.Client.Game;
using System;
using WrathCombo.Data;
using WrathCombo.Services;
using static WrathCombo.Data.ActionWatching;

namespace WrathCombo.CustomComboNS.Functions
{
    internal abstract partial class CustomComboFunctions
    {
        /// <summary> Gets the cooldown data for an action. </summary>
        /// <param name="actionID"> Action ID to check. </param>
        /// <returns> Cooldown data. </returns>
        public static CooldownData GetCooldown(uint actionID) => Service.ComboCache.GetCooldown(actionID);

        /// <summary> Gets the cooldown total remaining time. </summary>
        /// <param name="actionID"> Action ID to check. </param>
        /// <returns> Total remaining time of the cooldown. </returns>
        public static float GetCooldownRemainingTime(uint actionID) => Service.ComboCache.GetCooldown(actionID).CooldownRemaining;

        /// <summary> Gets the cooldown remaining time for the next charge. </summary>
        /// <param name="actionID"> Action ID to check. </param>
        /// <returns> Remaining time for the next charge of the cooldown. </returns>
        public static float GetCooldownChargeRemainingTime(uint actionID) => Service.ComboCache.GetCooldown(actionID).ChargeCooldownRemaining;

        /// <summary> Gets the elapsed cooldown time.</summary>
        /// <param name="actionID">Action ID to check</param>
        /// <returns> Time passed since action went on cooldown.</returns>
        public static float GetCooldownElapsed(uint actionID) => Service.ComboCache.GetCooldown(actionID).CooldownElapsed;

        /// <summary> Gets a value indicating whether an action is on cooldown. </summary>
        /// <param name="actionID"> Action ID to check. </param>
        /// <returns> True or false. </returns>
        public static bool IsOnCooldown(uint actionID) => GetCooldown(actionID).IsCooldown;

        /// <summary> Gets a value indicating whether an action is off cooldown. </summary>
        /// <param name="actionID"> Action ID to check. </param>
        /// <returns> True or false. </returns>
        public static bool IsOffCooldown(uint actionID) => !GetCooldown(actionID).IsCooldown;

        /// <summary> Check if an action was just used. </summary>
        /// <param name="actionID"> Action ID to check. </param>
        /// <param name="variance"> How far back to check for. </param>
        /// <returns> True or false. </returns>
        public static bool JustUsed(uint actionID, float variance = 3f)
        {
            return ActionTimestamps.TryGetValue(actionID, out long timestamp) && (Environment.TickCount64 - timestamp) <= (long)(variance * 1000f);
        }

        /// <summary> Checks if an action has just been used on a given target. </summary>
        /// <param name="actionID"></param>
        /// <param name="target"></param>
        /// <param name="variance"></param>
        /// <returns></returns>
        public static bool JustUsedOn(uint actionID, IGameObject? target, float variance = 3f) => target is not null && JustUsedOn(actionID, target.GameObjectId, variance);

        /// <summary>
        /// See <see cref="JustUsedOn(uint, IGameObject?, float)"/>
        /// </summary>
        /// <param name="actionID"></param>
        /// <param name="targetGameobjectId"></param>
        /// <param name="variance"></param>
        /// <returns></returns>
        public static bool JustUsedOn(uint actionID, ulong targetGameobjectId, float variance = 3f)
        {
            return UsedOnDict.TryGetValue((actionID, targetGameobjectId), out long timestamp) && (Environment.TickCount64 - timestamp) <= (long)(variance * 1000f);
        }

        /// <summary> Gets a value indicating whether an action has any available charges. </summary>
        /// <param name="actionID"> Action ID to check. </param>
        /// <returns> True or false. </returns>
        public static bool HasCharges(uint actionID) => GetCooldown(actionID).RemainingCharges > 0;

        /// <summary> Get the current number of charges remaining for an action. </summary>
        /// <param name="actionID"> Action ID to check. </param>
        /// <returns> Number of charges. </returns>
        public static uint GetRemainingCharges(uint actionID) => GetCooldown(actionID).RemainingCharges;

        /// <summary> Get the maximum number of charges for an action. </summary>
        /// <param name="actionID"> Action ID to check. </param>
        /// <returns> Number of charges. </returns>
        public static ushort GetMaxCharges(uint actionID) => GetCooldown(actionID).MaxCharges;

        /// <summary>
        ///     「留 <paramref name="pool" /> 層給手動」時這一層能不能用：層數多於保留數，或已達目前等級的最大層數。
        ///     取代 <c>GetRemainingCharges(X) &gt; pool</c>：低等級層數上限較少時，照字面比會永遠不放。
        /// </summary>
        /// <remarks> 最大層數取 <c>ActionManager.GetMaxCharges(id, 0)</c>，等級同步時是同步後的上限。 </remarks>
        public static bool PoolAllows(uint actionID, int pool)
        {
            var cd = GetCooldown(actionID);
            int max = cd.MaxCharges;
            if (ChargePoolPolicy.Clamped(pool, max))
                NoteChargePoolClamp(actionID, pool, max);
            return ChargePoolPolicy.Allows(cd.RemainingCharges, pool, max);
        }

        /// <summary> 給「層數 ≤ 保留數就不等」這類比較式用的生效保留數；見 <see cref="PoolAllows" />。 </summary>
        public static int EffectivePool(uint actionID, int pool)
        {
            int max = GetCooldown(actionID).MaxCharges;
            if (ChargePoolPolicy.Clamped(pool, max))
                NoteChargePoolClamp(actionID, pool, max);
            return ChargePoolPolicy.Effective(pool, max);
        }

        private static readonly System.Collections.Generic.HashSet<(uint Action, int Level, int Pool)> ChargePoolNoted = [];

        // 每個「技能＋等級＋設定值」只記一次，之後只剩一次雜湊查詢。
        private static void NoteChargePoolClamp(uint actionID, int pool, int max)
        {
            int level = LocalPlayer?.Level ?? 0;
            lock (ChargePoolNoted)
            {
                if (!ChargePoolNoted.Add((actionID, level, pool)))
                    return;
            }

            ECommons.DalamudServices.Svc.Log.Information(
                $"[保留層數] {GetActionName(actionID)}：設定留 {pool} ≥ {level} 級最多 {max} 層 ⇒ 改成滿層才放");
        }

        public static uint Action1 => DutyActionManager.GetDutyActionId(0);
        public static uint Action2 => DutyActionManager.GetDutyActionId(1);
        public static uint Action3 => DutyActionManager.GetDutyActionId(2);
        public static uint Action4 => DutyActionManager.GetDutyActionId(3);
        public static uint Action5 => DutyActionManager.GetDutyActionId(4);

        public static bool HasActionEquipped(uint actionId) =>
            (Action1 == actionId && HasCharges(actionId)) ||
            (Action2 == actionId && HasCharges(actionId)) ||
            (Action3 == actionId && HasCharges(actionId)) ||
            (Action4 == actionId && HasCharges(actionId)) ||
            (Action5 == actionId && HasCharges(actionId));

        private static unsafe RecastDetail* GCD => ActionManager.Instance()->GetRecastGroupDetail(57);

        public static unsafe float GCDTotal => GCD->Total;

        public static unsafe float ElapsedGCD => GCD->Elapsed;

        public static unsafe float RemainingGCD
        {
            get
            {
                var recastGCD = GCD;
                return recastGCD->Total - recastGCD->Elapsed;
            }
        }
    }
}