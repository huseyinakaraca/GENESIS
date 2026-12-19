#if UNITY_EDITOR
using UnityEngine;
namespace Genesis
{
    public sealed partial class GenesisBattle
    {
        [ContextMenu("Validate screen bindings")]
        public void ValidateScreens()
        {
            foreach(var screen in new[]{menuView,battleView,collectionView,evolutionView,settingsView})
            {
                if(!screen || !screen.layout || !screen.background || !screen.background.sprite)
                    throw new System.InvalidOperationException("Missing screen or biome reference");
                foreach(var node in screen.nodes)
                    if(!node)throw new System.InvalidOperationException("Missing UI node in "+screen.name);
            }
            if(battleView.sockets.Length!=Slots.Length)
                throw new System.InvalidOperationException("Socket count mismatch");
        }
    }
}
#endif
