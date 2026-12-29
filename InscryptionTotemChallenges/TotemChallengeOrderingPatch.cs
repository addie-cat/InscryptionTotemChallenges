using System.Collections.Generic;
using System.Linq;
using DiskCardGame;
using InscryptionAPI.Ascension;

namespace TotemChallenges
{
    internal static class TotemChallengeOrderingPatch
    {
        private static bool subscribed;

        internal static void Initialize()
        {
            if (subscribed)
            {
                return;
            }

            ChallengeManager.ModifyChallenges += OrderTotemChallenges;

            subscribed = true;
        }

        private static List<ChallengeManager.FullChallenge>
            OrderTotemChallenges(List<ChallengeManager.FullChallenge> challenges)
        {
            if (challenges == null || TotemChallengeRegistry.ChallengesByTribe.Count == 0)
            {
                return challenges;
            }

            var totemIds = new HashSet<AscensionChallenge>(TotemChallengeRegistry.ChallengesByTribe.Values);

            var totems = challenges
                .Where(c =>
                    c?.Challenge != null &&
                    totemIds.Contains(c.Challenge.challengeType))
                .ToList();

            if (totems.Count == 0)
                return challenges;

            var others = challenges
                .Where(c =>
                    c?.Challenge == null ||
                    !totemIds.Contains(c.Challenge.challengeType))
                .ToList();

            challenges.Clear();
            challenges.AddRange(others);
            challenges.AddRange(totems);

            Plugin.Log.LogInfo(
                $"[TotemChallengeOrdering] Grouped " +
                $"{totems.Count} challenges at the end.");

            return challenges;
        }
    }
}