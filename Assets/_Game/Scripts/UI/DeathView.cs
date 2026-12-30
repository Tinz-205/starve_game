using LucDiaMoi.Player;
using UnityEngine;
using UnityEngine.UI;

namespace LucDiaMoi.UI
{
    /// <summary>Màn hình khi chết, có nút để hồi sinh.</summary>
    public sealed class DeathView : MonoBehaviour
    {
        [SerializeField] GameObject screen;
        [SerializeField] Text detail;

        PlayerDeath death;

        void Awake() => screen.SetActive(false);

        void OnEnable()
        {
            death = GamePlayer.Local.Death;
            death.Died += Show;
            death.Respawned += Hide;
        }

        void OnDisable()
        {
            death.Died -= Show;
            death.Respawned -= Hide;
        }

        void Show(string reason, float seconds, int score)
        {
            int total = Mathf.FloorToInt(seconds);
            detail.text = $"Bạn chết vì {reason}.\nSống được {total / 60} phút {total % 60} giây, {score} điểm.\nĐồ của bạn nằm lại chỗ cũ trong 5 phút.";
            screen.SetActive(true);
        }

        void Hide() => screen.SetActive(false);
    }
}
