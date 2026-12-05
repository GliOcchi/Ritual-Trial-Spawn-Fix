using System;

namespace RitualTrialSpawnFix
{
    internal static class SpawnPolicy
    {
        internal static bool Exclude(string scene, bool regularStage, bool finalStage, bool scriptedEncounter, string card)
        {
            if (string.IsNullOrEmpty(scene)) return false;
            bool target = string.Equals(card, "iscMimic", StringComparison.Ordinal) ||
                          string.Equals(card, "iscMimicEquip", StringComparison.Ordinal);
            bool protectedContext = !regularStage || finalStage || scriptedEncounter ||
                                    string.Equals(scene, "champrush", StringComparison.Ordinal);
            return target && protectedContext;
        }
    }
}
