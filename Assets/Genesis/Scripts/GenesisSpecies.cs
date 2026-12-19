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
    }
}
