using HarmonyLib;
using InscryptionAPI.Ascension;
using System.Linq;

namespace TotemChallenges
{
    [HarmonyPatch(
        typeof(ChallengeManager.FullChallenge),
        "get_SortValue")]
    internal static class TotemChallengeSortValuePatch
    {
        [HarmonyPostfix]
        private static void Postfix(
            ChallengeManager.FullChallenge __instance,
            ref int __result)
        {
            if (__instance?.Challenge == null)
                return;

            if (TotemChallengeRegistry.ChallengesByTribe.Values
                .Contains(__instance.Challenge.challengeType))
            {
                __result = -2;
            }
        }
    }
}