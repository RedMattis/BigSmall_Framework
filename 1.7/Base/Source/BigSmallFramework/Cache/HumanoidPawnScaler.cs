using HarmonyLib;
using JetBrains.Annotations;
using Prepatcher;
using System;
using System.Linq;
using UnityEngine.Assertions;
using Verse;


namespace BigAndSmall
{
    public class HumanoidPawnScaler// : DictCache<Pawn, BSCache>
    {
        
        public static void ShedueleForceRegenerateSafe(Pawn pawn, int tick)
        {
            var cache = GetCache(pawn, canRegenerate: false);
            ShedueleForceRegenerate(cache, tick);
        }
        //public struct PerThreadMiniCache
        //{
        //    public Pawn pawn;
        //    public BSCache cache;
        //    public bool properCache;
        //}
        //[ThreadStatic]
        //static PerThreadMiniCache _tCache;
        //[ThreadStatic]
        //static Dictionary<int, BSCache> _tDictCache;
        [ThreadStatic]
        static int tick10 = 0;
        [ThreadStatic]
        static int threadGameInt = 0;

        [Obsolete("Use pawn.GetCache instead")]
        public static BSCache GetCacheUltraSpeed(Pawn pawn, bool canRegenerate = false) => pawn.BSPawnCache;

        private static void ClearSessionData()
        {
            threadGameInt = BigAndSmallCache.gameInt;
            GeneCache.ClearCaches();
        }

        /// <summary>
        /// ForceRefresh and get the cache... later, unless paused. If pasued get it now. Mostly to force updates when in character editor, etc.
        /// </summary>
        public static BSCache GetInvalidateLater(Pawn pawn, int scheduleForce = 10)
        {
            if (Find.TickManager?.Paused == true || Find.TickManager?.NotPlaying == true)
            {
                return GetCache(pawn, forceRefresh: true);
            }
            var cache = GetCache(pawn, canRegenerate: false);
            ShedueleForceRegenerate(cache, scheduleForce);
            return cache;
        }

        /// <summary>
        /// Note that if the pawn is "null" then it will use a generic cache with default values. This is mostly to just get rid of the need to
        /// null-check everything that calls this method.
        /// </summary>
        /// <returns></returns>
        public static BSCache GetCache(Pawn pawn, bool forceRefresh = false, bool canRegenerate=true, int scheduleForce=-1, bool reevaluateGraphics=false)
        {
            if (pawn == null)
            {
                return BSCache.defaultCache;
            }
            BSCache cacheNow = pawn.BSPawnCache;
            bool didRefresh = false;
            if (forceRefresh)
            {
                cacheNow = ForcheRefresh(pawn);
            }
            else if (cacheNow == null || cacheNow.isJunkCache)
            {
                if (canRegenerate == true && RunNormalCalculations(pawn))
                {
                    cacheNow = ForcheRefresh(pawn);
                }
                else if (cacheNow == null)
                {
                    pawn.BSPawnCache = new(pawn, isJunkCache: false);
                    ShedueleForceRegenerate(cacheNow, 1);
                }
            }
            if (didRefresh)
            {
                SafeGfxDirty(pawn);
                cacheNow.ReevaluateGraphics();
            }
            else if (reevaluateGraphics)
            {
                cacheNow.ReevaluateGraphics();
            }
            if (scheduleForce > -1)
            {
                ShedueleForceRegenerate(cacheNow, scheduleForce);
            }

            return cacheNow;

            static void SafeGfxDirty(Pawn pawn)
            {
                if (pawn.Spawned) // && UnityData.IsInMainThread)//Thread.CurrentThread == BigSmall.mainThread)
                {
                    pawn.Drawer.renderer.SetAllGraphicsDirty();
                }
                if (pawn.Corpse?.Spawned == true)
                {
                    pawn.Corpse.RotStageChanged();
                }
            }

            BSCache ForcheRefresh(Pawn pawn)
            {
                pawn.BSPawnCache ??= new(pawn, isJunkCache: false);
                pawn.BSPawnCache.RegenerateCache();
                didRefresh = true;
                return pawn.BSPawnCache;
            }
        }
        private static void ShedueleForceRegenerate(BSCache cache, int delay)
        {
            if (BigAndSmallCache.currentlyQueued.Contains(cache))
            {
                return;
            }
            Assert.IsTrue(delay > 0, "Delay must be greater than 0.");
            int targetTick = BS.Tick + delay;
            if (BigAndSmallCache.scheduleFullUpdate.ContainsKey(targetTick) == false)
            {
                BigAndSmallCache.scheduleFullUpdate[targetTick] = [];
            }
            BigAndSmallCache.scheduleFullUpdate[targetTick].Add(cache);
            BigAndSmallCache.currentlyQueued.Add(cache);
        }

        public static bool RunNormalCalculations(Pawn pawn)
        {
            return pawn != null
                && BigSmall.performScaleCalculations
                && (BigSmallMod.settings.scaleAnimals || pawn.RaceProps.Humanlike)
                && (pawn.needs != null || pawn.Dead);
        }
    }
}
