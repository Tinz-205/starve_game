using LucDiaMoi.Animals;
using LucDiaMoi.Player;
using UnityEngine;
using UnityEngine.UI;

namespace LucDiaMoi.UI
{
    /// <summary>Thanh máu lớn ở giữa cạnh trên màn hình, hiện khi đứng gần trùm.</summary>
    public sealed class BossView : MonoBehaviour
    {
        [SerializeField] GameObject panel;
        [SerializeField] Text title;
        [SerializeField] Image fill;
        [SerializeField] float fullWidth = 570f;
        [Tooltip("Lại gần chừng này ô thì thanh máu hiện ra.")]
        [SerializeField] float showDistance = 18f;

        void OnDisable() => panel.SetActive(false);

        void Update()
        {
            var boss = Nearest();
            if (panel.activeSelf != (boss != null)) panel.SetActive(boss != null);
            if (boss == null) return;
            title.text = boss.Data.displayName;
            // Bề rộng nhảy theo bậc 3 đơn vị như các thanh chỉ số khác.
            fill.rectTransform.sizeDelta = new Vector2(Mathf.Ceil(fullWidth * boss.HealthShare / 3f) * 3f, fill.rectTransform.sizeDelta.y);
        }

        Animal Nearest()
        {
            if (GamePlayer.Local == null) return null;
            Vector2 here = GamePlayer.Local.transform.position;
            foreach (var animal in Animal.All)
                if (animal.Data.boss && animal.IsSpawned && !animal.Dead && Vector2.Distance(animal.transform.position, here) < showDistance) return animal;
            return null;
        }
    }
}
