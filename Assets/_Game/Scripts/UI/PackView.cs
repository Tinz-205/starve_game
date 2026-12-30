using LucDiaMoi.Items;
using LucDiaMoi.Player;
using UnityEngine;

namespace LucDiaMoi.UI
{
    /// <summary>Tám ô của balo, nằm cạnh túi đồ. Chỉ hiện khi đang đeo balo.</summary>
    public sealed class PackView : MonoBehaviour
    {
        [SerializeField] GameObject panel;

        Inventory bag;

        void OnEnable()
        {
            bag = GamePlayer.Local.Inventory.Bag;
            bag.Changed += Refresh;
            Refresh();
        }

        void OnDisable() => bag.Changed -= Refresh;

        void Refresh() => panel.SetActive(bag.ExtraSlots > 0);
    }
}
