using System.Collections.Generic;
using System.Linq;
using DiskCardGame;
using HarmonyLib;
using InscryptionAPI.Card;
using InscryptionAPI.Helpers;

namespace TotemChallenges
{
    [HarmonyPatch(
        typeof(Part1CardChoiceGenerator),
        "GenerateTribeChoices")]
    internal static class TribeChoiceDiagnosticsPatch
    {
        [HarmonyPostfix]
        private static void Postfix(
            int randomSeed,
            ref List<CardChoice> __result)
        {
            var region = RunState.CurrentMapRegion;

            string dominantTribes = region == null
                ? "<null>"
                : string.Join(", ", region.dominantTribes.Select(t => t.ToString()));

            string originalSelection = __result == null
                ? "<null>"
                : string.Join(", ", __result.Select(c => c.tribe.ToString()));

            // Gather all cards eligible for Kin choices.
            var obtainableCards = CardManager.AllCardsCopy
                .Where(c => c.HasCardMetaCategory((CardMetaCategory)0))
                .ToList();

            // Start with the five vanilla tribes.
            var candidates = new List<Tribe>
            {
                (Tribe)2,
                (Tribe)3,
                (Tribe)4,
                (Tribe)6,
                (Tribe)5
            };

            // Add custom tribes that have opted into tribe choices.
            candidates.AddRange(TribeManager.NewTribes
                    .Where(t => t.tribeChoice)
                    .Select(t => t.tribe));

            // Remove duplicates and tribes without eligible cards.
            candidates = candidates
                .Distinct()
                .Where(t => obtainableCards.Any(c => c.IsOfTribe(t)))
                .ToList();

            // Select up to three tribes uniformly, without replacement.
            var selectedTribes = new List<Tribe>();

            while (selectedTribes.Count < 3 &&
                   candidates.Count > 0)
            {
                int index = SeededRandom.Range(0, candidates.Count, randomSeed++);

                selectedTribes.Add(candidates[index]);
                candidates.RemoveAt(index);
            }

            // Replace the API's generated choices.
            __result = selectedTribes
                .Select(t => new CardChoice { tribe = t })
                .ToList();

            string selected = string.Join(", ", selectedTribes.Select(t => t.ToString()));

            Plugin.Log.LogInfo(
                $"[TribeChoice] Dominant=[{dominantTribes}], " +
                $"Original=[{originalSelection}], " +
                $"Selected=[{selected}]");

            // Retain our custom tribe diagnostics.
            foreach (var tribe in TribeManager.NewTribes)
            {
                int eligibleCards = obtainableCards.Count(card => card.IsOfTribe(tribe.tribe));

                Plugin.Log.LogInfo(
                    $"[TribeChoice] Custom tribe: " +
                    $"{tribe.guid}:{tribe.name}, " +
                    $"ChoiceEnabled={tribe.tribeChoice}, " +
                    $"EligibleCards={eligibleCards}");
            }
        }
    }
}