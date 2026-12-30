using LucDiaMoi.Audio;
using LucDiaMoi.Items;
using LucDiaMoi.Player;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LucDiaMoi.UI
{
    /// <summary>Một ô đồ trên màn hình, của túi hoặc của rương. Bấm để chọn, kéo thả để đổi chỗ, kéo từ túi ra ngoài bảng để bỏ xuống đất.</summary>
    [NoAutoStaticsCleanup] // lớp này tự dọn biến static khi bị tắt hoặc bị hủy
    public sealed class SlotView : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler
    {
        [SerializeField] int index;
        [Tooltip("Bật thì đây là ô trong rương đang mở, tắt thì là ô trong túi của mình.")]
        [SerializeField] bool inChest;
        [SerializeField] Image icon;
        [Tooltip("Cho hình nổi lên trên các ô khác khi đang kéo.")]
        [SerializeField] Canvas iconLayer;
        [SerializeField] Text count;
        [SerializeField] GameObject highlight;
        [Tooltip("Hình mờ gợi ý món nên bỏ vào ô này. Chỉ ô đồ đang mặc mới có.")]
        [SerializeField] GameObject placeholder;

        static SlotView dragged;

        PlayerInventory inventory;
        PlayerChest chest;
        Inventory shown;

        void OnEnable()
        {
            inventory = GamePlayer.Local.Inventory;
            chest = GamePlayer.Local.Chest;
            shown = inChest ? chest.Current.Content : inventory.Bag;
            shown.Changed += Refresh;
            inventory.SelectionChanged += Refresh;
            Refresh();
        }

        void OnDisable()
        {
            shown.Changed -= Refresh;
            inventory.SelectionChanged -= Refresh;
            if (dragged == this) OnEndDrag(null);
        }

        void Refresh()
        {
            var slot = shown[index];
            icon.enabled = !slot.IsEmpty;
            if (!slot.IsEmpty) icon.sprite = slot.Item.icon;
            if (placeholder != null) placeholder.SetActive(slot.IsEmpty);
            count.text = slot.Count > 1 ? slot.Count.ToString() : "";
            highlight.SetActive(!inChest && index == inventory.Selected);
        }

        public void OnPointerClick(PointerEventData e)
        {
            GameAudio.Play(Sfx.Click);
            // Đang mở rương: bấm vào đồ trong rương để lấy, bấm chuột phải vào đồ trong túi để cất.
            if (inChest || (e.button == PointerEventData.InputButton.Right && chest.Current != null)) chest.Send(inChest, index);
            else if (index < Inventory.QuickSlots) inventory.Select(index);
        }

        public void OnBeginDrag(PointerEventData e)
        {
            if (shown[index].IsEmpty) return;
            dragged = this;
            iconLayer.overrideSorting = true;
            iconLayer.sortingOrder = 10;
        }

        public void OnDrag(PointerEventData e)
        {
            if (dragged == this) icon.transform.position = e.position;
        }

        public void OnEndDrag(PointerEventData e)
        {
            // Thả ở chỗ không có bảng nào thì bỏ xuống đất. e là null khi bảng bị đóng giữa chừng, lúc đó đồ nằm yên.
            bool outside = e != null && e.pointerCurrentRaycast.gameObject == null;
            if (outside && dragged == this && !inChest) GamePlayer.Local.Drop.Drop(index, true, e.position);
            iconLayer.overrideSorting = false;
            icon.rectTransform.anchoredPosition = Vector2.zero;
            if (dragged == this) dragged = null;
        }

        public void OnDrop(PointerEventData e)
        {
            if (dragged == null || dragged == this) return;
            if (inChest || dragged.inChest) chest.Move(dragged.inChest, dragged.index, inChest, index);
            else inventory.Move(dragged.index, index);
        }
    }
}
