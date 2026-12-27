using IronReliquary.Core;
using UnityEngine;

namespace IronReliquary.Gameplay
{
    /// <summary>
    /// Inspector-tunable ScriptableObject config for 7v7 Iron Skirmish matches.
    /// Keeps static configuration cleanly separated from mutable runtime state (Unity 6 Domain Reload safe).
    /// </summary>
    [CreateAssetMenu(fileName = "IronSkirmish7v7Config", menuName = "Iron Reliquary/Match 7v7 Config")]
    public sealed class IronReliquaryConfigAsset : ScriptableObject
    {
        [Header("7v7 Match Rules")]
        [Min(60f)] public float MatchDurationSeconds = 360f;
        [Min(50f)] public float ScoreToWin = 450f;
        [Min(5)] public int KillsToWin = 35;
        [Range(2f, 15f)] public float RespawnDelaySeconds = 5f;

        [Header("Default Player Colosso")]
        public MechArchetypeId DefaultPlayerChassis = MechArchetypeId.Paladin;
    }
}
