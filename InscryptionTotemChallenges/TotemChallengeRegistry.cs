using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using DiskCardGame;
using HarmonyLib;
using InscryptionAPI.Ascension;
using InscryptionAPI.Card;
using InscryptionAPI.Guid;
using InscryptionAPI.Totems;
using UnityEngine;

namespace TotemChallenges
{
    internal static class TotemChallengeRegistry
    {
        private static bool registered;

        internal static readonly Dictionary<Tribe, AscensionChallenge>
            ChallengesByTribe = new Dictionary<Tribe, AscensionChallenge>();


        internal static void RegisterChallenges()
        {
            if (registered)
                return;

            Texture2D icon = Resources.Load<Texture2D>("art/ui/ascension/ascensionicon_totems");

            Texture2D activatedIcon =
                ChallengeManager.HAPPY_ACTIVATED_SPRITE;

            // Register vanilla tribal totems.
            var vanillaTribes = GuidManager.GetValues<Tribe>()
                .Where(t => t != Tribe.None && t < Tribe.NUM_TRIBES)
                .Distinct()
                .OrderBy(t => (int)t);

            foreach (Tribe tribe in vanillaTribes)
            {
                RegisterChallenge(tribe, tribe.ToString());
            }

            // Register all discovered custom tribal totems.
            foreach (var totem in TotemManager.NewTotemTops)
            {
                if (totem == null ||
                    totem.Tribe == Tribe.None ||
                    ChallengesByTribe.ContainsKey(totem.Tribe))
                {
                    continue;
                }

                var tribeInfo = TribeManager.GetCustomTribeInfo(totem.Tribe);

                string name = tribeInfo?.name ?? totem.Name;

                name = CultureInfo.InvariantCulture.TextInfo
                    .ToTitleCase(name.Replace('_', ' ').Replace('-', ' '));

                RegisterChallenge(totem.Tribe, name);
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