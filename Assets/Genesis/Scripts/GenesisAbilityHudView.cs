using UnityEngine;
using UnityEngine.UI;

namespace Genesis
{
    public sealed class GenesisAbilityHudView : MonoBehaviour
    {
        [System.Serializable]
        public struct Slot
        {
            public Button button;
            public Image surface, icon, readyGlow, cooldown;
            public Text cost, seconds;
        }

        public Text coreValue;
        public GameObject abilityBar, targetHint;
        public RectTransform energyFill;
        public Text energyValue, energyCaption, targetText;
        public Slot[] slots;
    }
}
