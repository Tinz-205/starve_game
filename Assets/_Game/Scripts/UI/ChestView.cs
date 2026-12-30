using LucDiaMoi.Player;
using UnityEngine;

namespace LucDiaMoi.UI
{
    /// <summary>Bảng rương nằm cạnh bảng túi đồ. Mở rương thì mở cả túi, đóng túi thì đóng luôn rương.</summary>
    public sealed class ChestView : MonoBehaviour
    {
        [SerializeField] RectTransform panel;
        [SerializeField] RectTransform bagPanel;

        [Tooltip("Bảng balo nằm sát bên trái túi đồ, nên có balo thì rương phải lùi ra.")]
        [SerializeField] RectTransform packPanel;

        PlayerChest chest;

        void OnEnable()
        {
            chest = GamePlayer.Local.Chest;
            chest.Changed += Refresh;
            Refresh();
        }

        void OnDisable()
        {
            chest.Changed -= Refresh;
            panel.gameObject.SetActive(false);
        }

        void Refresh()
        {
            panel.gameObject.SetActive(false); // tắt rồi bật lại để các ô chuyển sang đọc rương mới
            if (chest.Current == null) return;
            bagPanel.gameObject.SetActive(true);
            panel.gameObject.SetActive(true);
        }

        void LateUpdate()
        {
            if (!panel.gameObject.activeSelf) return;
            float left = bagPanel.anchoredPosition.x - bagPanel.rect.width - 12f;
            if (packPanel.gameObject.activeInHierarchy) left -= packPanel.rect.width + 12f;
            panel.anchoredPosition = new Vector2(left, bagPanel.anchoredPosition.y);
            if (!bagPanel.gameObject.activeSelf) chest.Close();
        }
    }
}
