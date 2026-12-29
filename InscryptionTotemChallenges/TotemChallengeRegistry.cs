using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using DiskCardGame;
using InscryptionAPI.Ascension;
using InscryptionAPI.Card;
using InscryptionAPI.Guid;
using UnityEngine;
using BepInEx.Bootstrap;

namespace TotemChallenges
{
    internal static class TotemChallengeRegistry
    {
        private static bool registered;

        internal static readonly Dictionary<Tribe, AscensionChallenge> ChallengesByTribe = new Dictionary<Tribe, AscensionChallenge>();


        internal static void RegisterChallenges()
        {
            if (registered)
            {
                return;
            }

            Texture2D icon = Resources.Load<Texture2D>("art/ui/ascension/ascensionicon_totems");

            Texture2D activatedIcon = ChallengeManager.HAPPY_ACTIVATED_SPRITE;

            // Register vanilla tribal totems.
            var vanillaTribes = GuidManager.GetValues<Tribe>()
                .Where(t => t != Tribe.None && t < Tribe.NUM_TRIBES)
                .Distinct()
                .OrderBy(t => (int)t);

            foreach (Tribe tribe in vanillaTribes)
            {
                RegisterChallenge(tribe, tribe.ToString());
            }

            bool crossCompatPresent = Chainloader.PluginInfos.ContainsKey("addiecat.inscryption.crosscompat");
            bool hasCanonicalBotRodent = TribeManager.NewTribes.Any(info => 
                info.guid == "Lily.BOT" && string.Equals(info.name, "rodent", StringComparison.OrdinalIgnoreCase));

            // Register all eligible custom tribes.
            foreach (var tribeInfo in TribeManager.NewTribes)
            {
                if (tribeInfo == null || 
                    !tribeInfo.tribeChoice || 
                    tribeInfo.tribe == Tribe.None ||
                    ChallengesByTribe.ContainsKey(tribeInfo.tribe))
                {
                    continue;
                }



                // This is gross and I do not like it.
                // Would prefer to handle duplicate tribes more gracefully.
                // If BOT Rodent and Sigilarium rodent both exist and Cross-Compat is installed, dont register a challenge 
                // for the duplicate rodent tribe.
                // We have to do this because we can't guarantee that the tribe migration / tribeChoice
                // disable has happened in cross-compat before we get here.
                if (crossCompatPresent && hasCanonicalBotRodent && tribeInfo.guid == "nevernamed.inscryption.sigils" &&
                    string.Equals(tribeInfo.name, "Rodent", StringComparison.OrdinalIgnoreCase))
                {
                    Plugin.Log.LogInfo("Skipping legacy Sigilarium Rodent: Cross-Compat and Bundle of Totems Rodent are present.");
                    continue;
                }

                // Mirrors InscryptionAPI's totem eligibility check.
                bool hasCards = CardManager.AllCardsCopy.Any(card => card != null && card.IsOfTribe(tribeInfo.tribe));

                if (!hasCards)
                {
                    continue;
                }

                string name = tribeInfo.name ?? tribeInfo.tribe.ToString();

                name = CultureInfo.InvariantCulture.TextInfo.ToTitleCase(name.Replace('_', ' ').Replace('-', ' '));

                RegisterChallenge(tribeInfo.tribe, name);
            }

            Plugin.Log.LogInfo($"Registered {ChallengesByTribe.Count} totem challenges.");

            registered = true;
        }

        private static void RegisterChallenge(Tribe tribe, string name)
        {
            string title = $"{name} Totem";

            Sprite sourceSprite = GetSourceTribeSprite(tribe);

            if (sourceSprite != null)
            {
                Plugin.Log.LogInfo(
                    $"[TotemIcons] {tribe}: " +
                    $"Readable={sourceSprite.texture.isReadable}, " +
                    $"Texture={sourceSprite.texture.width}x" +
                    $"{sourceSprite.texture.height}");
            }
            else
            {
                Plugin.Log.LogWarning($"[TotemIcons] No source sprite found for {tribe}");
            }

            Texture2D icon = TribeIconHelper.CreateIcon(tribe);
            Texture2D activatedIcon = TribeIconHelper.CreateActivatedIcon(tribe);

            int pointValue = tribe == Tribe.Squirrel ? -10 : -5;

            var challenge = ChallengeManager.Add(
                Plugin.PluginGuid,
                title,
                $"You start with the {name} totem head.",
                pointValue,
                icon,
                activatedIcon);

            ChallengesByTribe.Add(
                tribe,
                challenge.Challenge.challengeType);

            TotemChallengeOrderingPatch.Initialize();
            ChallengeManager.SyncChallengeList();

            Plugin.Log.LogInfo($"Registered challenge '{title}' for tribe {tribe}.");
        }

        private static Sprite GetSourceTribeSprite(Tribe tribe)
        {
            if (TribeManager.IsCustomTribe(tribe))
            {
                return TribeManager.GetCustomTribeInfo(tribe)?.icon;
            }

            return ResourceBank.Get<Sprite>("Art/Cards/TribeIcons/tribeicon_" + tribe.ToString().ToLowerInvariant());
        }
    }
}