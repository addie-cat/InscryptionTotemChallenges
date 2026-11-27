using System.Linq;
using DiskCardGame;
using HarmonyLib;

namespace TotemChallenges
{
    [HarmonyPatch(typeof(AscensionSaveData), "NewRun")]
    [HarmonyAfter("zorro.inscryption.infiniscryption.curses")]
    internal static class StartingTotemPatch
    {
        [HarmonyPostfix]
        private static void Postfix(AscensionSaveData __instance)
        {
            if (__instance.currentRun?.totemTops == null)
                return;

            foreach (var entry in
                TotemChallengeRegistry.ChallengesByTribe)
            {
                Tribe tribe = entry.Key;
                AscensionChallenge challenge = entry.Value;

                if (!AscensionSaveData.Data.ChallengeIsActive(challenge))
                    continue;

                if (!__instance.currentRun.totemTops.Contains(tribe))
                {
                    __instance.currentRun.totemTops.Add(tribe);

                    Plugin.Log.LogInfo(
                        $"[StartingTotems] Granted {tribe} totem.");
                }
            }
        }
    }
}