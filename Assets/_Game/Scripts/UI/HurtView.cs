using LucDiaMoi.Player;
using UnityEngine;
using UnityEngine.UI;

namespace LucDiaMoi.UI
{
    /// <summary>Viền màn hình đỏ lên khi chính mình trúng đòn, càng đau càng đỏ.</summary>
    public sealed class HurtView : MonoBehaviour
    {
        [SerializeField] Image overlay;
        [SerializeField] float fadePerSecond = 1.4f;

        PlayerCombat combat;
        float strength;

        void OnEnable()
        {
            combat = GamePlayer.Local.Combat;
            combat.WasHit += OnHit;
            strength = 0;
            Apply();
        }

        void OnDisable() => combat.WasHit -= OnHit;

        void OnHit(int damage) => strength = Mathf.Clamp(strength + damage / 25f, .35f, 1f);

        void Update()
        {
            if (strength <= 0) return;
            strength = Mathf.Max(0, strength - fadePerSecond * Time.deltaTime);
            Apply();
        }

        void Apply()
        {
            overlay.enabled = strength > 0;
            overlay.canvasRenderer.SetAlpha(strength);
        }
    }
}
