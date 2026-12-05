using System;
using System.Reflection;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using RoR2;
using UnityEngine.Networking;

namespace RitualTrialSpawnFix
{
    [BepInPlugin(Id, "Ritual Trial Spawn Fix", "0.2.0")]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string Id = "local.RitualTrialSpawnFix";
        private Harmony harmony;
        private static ManualLogSource log;

        private void Awake()
        {
            log = Logger;
            try
            {
                harmony = new Harmony(Id);
                var method = AccessTools.Method(typeof(SceneDirector), "GenerateInteractableCardSelection");
                var callback = new HarmonyMethod(typeof(Plugin).GetMethod(nameof(Filter), BindingFlags.NonPublic | BindingFlags.Static))
                { priority = Priority.Last };
                harmony.Patch(method, postfix: callback);
                Logger.LogInfo("Ready: excludes iscMimic and iscMimicEquip in special scenes, final stages, Trials and Simulacrum. Regular stages preserved.");
            }
            catch (Exception error)
            {
                harmony?.UnpatchSelf();
                Logger.LogError("Fix inactive; no hook retained. " + error);
            }
        }

        private static void Filter(WeightedSelection<DirectorCard> __result)
        {
            if (!NetworkServer.active || __result == null || !SceneInfo.instance || !SceneInfo.instance.sceneDef) return;
            var definition = SceneInfo.instance.sceneDef;
            string scene = definition.cachedName;
            bool regularStage = definition.sceneType == SceneType.Stage;
            bool finalStage = definition.isFinalStage;
            // Selection is generated once at scene population, never per frame.
            bool scriptedEncounter = Run.instance is InfiniteTowerRun || ChampRushMissionController.instance;
            if (!scriptedEncounter && regularStage && !finalStage)
                scriptedEncounter = UnityEngine.Object.FindObjectOfType<TrialController>();
            if (!SpawnPolicy.Exclude(scene, regularStage, finalStage, scriptedEncounter, "iscMimic")) return;
            int removed = 0;
            // Filter the final per-scene selection after native/mod event additions.
            // Removing choices avoids the director repeatedly drawing unavailable cards.
            for (int i = __result.Count - 1; i >= 0; i--)
            {
                var card = __result.GetChoice(i).value;
                var spawnCard = card?.spawnCard;
                if (!spawnCard || !SpawnPolicy.Exclude(scene, regularStage, finalStage, scriptedEncounter, spawnCard.name)) continue;
                log.LogInfo("RTF_FILTER excluded=" + spawnCard.name);
                __result.RemoveChoice(i);
                removed++;
            }
            log.LogInfo($"RTF_FILTER scene={scene}; sceneType={definition.sceneType}; finalStage={finalStage}; scripted={scriptedEncounter}; removedChoices={removed}; remainingChoices={__result.Count}. Enemy caps and wave directors unchanged.");
        }

        private void OnDestroy() => harmony?.UnpatchSelf();
    }
}
