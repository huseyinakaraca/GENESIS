using UnityEngine;

namespace Genesis
{
    [CreateAssetMenu(menuName = "Genesis/Species")]
    public sealed class GenesisSpecies : ScriptableObject
    {
        public string turkishName, englishName;
        [Min(1)] public int cost = 20;
        [Min(1)] public float damage = 8;
        [Min(.1f)] public float interval = 1;
        [Min(1)] public float range = 3;
        [Range(0, .8f)] public float slow;
        public float splash;
        public int atlasIndex;
        public Color accent = Color.cyan;

        [Header("Extended Species Traits (default 0 preserves legacy species)")]
        public float poisonDps;
        public float poisonDuration;
        public float bonusVsHeavy;   // multiplier when > 0, e.g. 1.45f vs Armored/Heavy/MiniBoss/Boss
        public float bonusVsSwarm;   // multiplier when > 0, e.g. 1.55f vs Swarm
        public int waveShield;       // shields granted per wave (globally capped)
        public float allyDamageAura; // e.g. 0.18f = +18% to nearby allies (non-stacking max)
        public float auraRadius;     // e.g. 3.5f
    }
}
