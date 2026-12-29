using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using InscryptionAPI.Card;
using System;
using System.Linq;

namespace TotemChallenges
{
    [BepInDependency("cyantist.inscryption.api")]
    [BepInPlugin(
        PluginGuid,
        PluginName,
        PluginVersion)]
    public class Plugin : BaseUnityPlugin
    {
        internal static ManualLogSource Log { get; private set; }

        public const string PluginGuid = "addiecat.inscryption.totemchallenges";
        public const string PluginName = "Totem Challenges";
        public const string PluginVersion = "1.0.0";

        internal static Plugin Instance { get; private set; }

        private void Awake()
        {
            Log = Logger;
            Instance = this;

            new Harmony(PluginGuid).PatchAll();

            Log.LogInfo($"{PluginName} loaded!");
        }

        private void Start()
        {
            Log.LogInfo("[TotemChallengeRegistry] Plugin Start reached.");

            var apiAssembly = typeof(TribeManager).Assembly;

            foreach (string resource in apiAssembly.GetManifestResourceNames()
                .Where(r => r.IndexOf(
                    "squirrel",
                    StringComparison.OrdinalIgnoreCase) >= 0))
            {
                Log.LogInfo($"[TotemIcons] API resource: {resource}");
            }

            try
            {
                TotemChallengeRegistry.RegisterChallenges();
            }
            catch (Exception ex)
            {
                Log.LogError(
                    $"[TotemChallengeRegistry] Registration failed: {ex}");
            }
        }
    }
}