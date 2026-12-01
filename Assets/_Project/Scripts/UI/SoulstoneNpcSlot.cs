using TMPro;
using UnityEngine;

namespace EasternFantasy.UI
{
    public sealed class SoulstoneNpcSlot : MonoBehaviour
    {
        public MapNpcPortraitGraphic portrait;
        public TMP_Text caption;

        public void Bind(SoulstoneCatalog.Npc npc)
        {
            portrait.portrait = npc.portrait;
            // Switching from the shared village atlas to an individual illustration
            // must also refresh the CanvasRenderer texture binding.
            portrait.SetAllDirty();
            caption.text = npc.name;
        }
    }
}
