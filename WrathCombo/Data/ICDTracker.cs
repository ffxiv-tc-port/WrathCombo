using FFXIVClientStructs;
using Lumina.Excel.Sheets;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WrathCombo.Data
{
    internal class ICDTracker
    {
        public uint StatusID;

        public ulong GameObjectId;

        public DateTime ICDClearedTime;

        public int TimesApplied;

        public ICDTracker(uint statusID, ulong gameObjectId, TimeSpan icdDuration)
        {
            StatusID = statusID;
            GameObjectId = gameObjectId;
            ICDClearedTime = DateTime.Now + icdDuration;
            TimesApplied = 1;
        }

        public static List<ICDTracker> Trackers = new();

        public static void ClearExpiredTrackers() => Trackers.RemoveAll(x => x.ICDClearedTime < DateTime.Now);

        /// <summary> 狀態附加到目標時呼叫（框架執行緒）。 </summary>
        /// <remarks>
        ///     先清掉在 <paramref name="now" /> 已過期的項，再對同一（狀態, 目標）累加或新增：
        ///     過期後才再上同一狀態從 1 算起；讀端以外的職業整場不讀也不會只增不減。
        /// </remarks>
        public static void RecordApplied(uint statusId, ulong gameObjectId, DateTime now, TimeSpan icdDuration)
        {
            for (var i = Trackers.Count - 1; i >= 0; i--)
                if (Trackers[i].ICDClearedTime < now)
                    Trackers.RemoveAt(i);

            foreach (var t in Trackers)
                if (t.StatusID == statusId && t.GameObjectId == gameObjectId)
                {
                    t.ICDClearedTime = now + icdDuration;
                    t.TimesApplied += 1;
                    return;
                }

            Trackers.Add(new(statusId, gameObjectId, icdDuration) { ICDClearedTime = now + icdDuration });
        }

        public static bool StatusIsExpired(uint statusId, ulong gameObjectId)
        {
            ClearExpiredTrackers();
            return !Trackers.Any(x => x.GameObjectId == gameObjectId && x.StatusID == statusId);
        }

        public static TimeSpan TimeUntilExpired(uint statusId, ulong gameObjectId)
        {
            ClearExpiredTrackers();
            if (StatusIsExpired(statusId, gameObjectId))
                return TimeSpan.Zero;

            return Trackers.First(x => x.GameObjectId == gameObjectId && x.StatusID == statusId).ICDClearedTime - DateTime.Now;
        }

        public TimeSpan TimeUntilExpired()
        {
            var remaining = ICDClearedTime - DateTime.Now;
            return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
        }
        
        public static int NumberOfTimesApplied(uint statusId, ulong gameObjectId)
        {
            ClearExpiredTrackers();
            return Trackers.FirstOrDefault(x => x.GameObjectId == gameObjectId && x.StatusID == statusId)?.TimesApplied ?? 0;
        }
    }
}
