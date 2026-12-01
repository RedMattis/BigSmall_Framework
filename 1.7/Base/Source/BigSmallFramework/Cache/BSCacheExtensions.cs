using HarmonyLib;
using JetBrains.Annotations;
using Prepatcher;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

using Verse;
using Waylith.Injection;
using static BigAndSmall.HumanoidPawnScaler;

namespace BigAndSmall
{
    public static class BSCacheExtensions
    {
        private static BSCache GetDefaultCache() => BSCache.GetDefaultCache();

        [ThreadStatic]
        private static BSCache _placeholderCache;
        [ThreadStatic]
        private static BSCache _placeholderCacheThreaded;

        [Obsolete($"Use GetCache instead")]
        /// <summary>
        /// Gets the cache in the fastest way possible. Can generate a new cache if needed on creation but never refreshes it.
        /// </summary>
        [PrepatcherField]
        [ValueInitializer(nameof(GetDefaultCache))]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static ref BSCache GetCachePrepatched(this Pawn pawn)
        {
            _placeholderCache = pawn.BSPawnCache;
            return ref _placeholderCache;
        }

        [Obsolete($"Use GetCache instead")]
		/// <summary>
		/// The threaded version of GetCache is for use on rendering threads where we DON'T want to regenerate the cache.
		/// </summary>
		[PrepatcherField]
        [ValueInitializer(nameof(GetDefaultCache))]
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static ref BSCache GetCachePrepatchedThreaded(this Pawn pawn)
        {
            _placeholderCacheThreaded = pawn.BSPawnCache;
            return ref _placeholderCacheThreaded;
        }

        [Obsolete("Use pawn.BSPawnCache instead")]
        public static BSCache GetCache(Pawn p) => p.BSPawnCache;
    }


    [HarmonyPatch]
    public static class BSCacheScribe
    {
        [HarmonyPrefix]
        [HarmonyPatch(typeof(Pawn), nameof(Pawn.ExposeData))]
        [HarmonyPriority(10000)]
        public static void PawnExposeData_BSScribePatch(Pawn __instance)
        {
            Scribe_Deep.Look(ref __instance.BSPawnCache, "BS_PawnCache");
            Scribe_Values.Look(ref __instance.BS_Backup_HealthScale, "BS_BackupHealthScale");
            if (__instance.BS_Backup_HealthScale <= 0.0001)
            {
                __instance.BS_Backup_HealthScale = 1;
            }
            __instance.BSPawnCache?.pawn = __instance;

        }
    }

    public static class BSCacheInjected
    {
        extension (Pawn p)
        {
            [InjectedField]
            public extern ref BSCache BSPawnCache { get; }
            [InjectedField(Default = 1)]
            public extern ref float BS_Backup_HealthScale { get; }

            [Obsolete($"Use pawn.BSPawnCache instead")]
            public BSCache GetCache() => p.BSPawnCache;
        }
    }
}
