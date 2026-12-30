using UnityEngine;

namespace LucDiaMoi.World
{
    /// <summary>
    /// Làm mờ cây khi người chơi đứng phía sau tán lá.
    /// Đặt trên vật con có Collider2D bật Is Trigger, phủ vùng tán lá.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class CanopyFade : MonoBehaviour
    {
        [SerializeField] SpriteRenderer tree;
        [SerializeField, Range(0, 1)] float hiddenAlpha = .45f;
        [SerializeField] float fadeSpeed = 5f;

        float target = 1f;

        void Awake() => enabled = false; // chỉ chạy Update khi đang đổi độ mờ

        void OnTriggerEnter2D(Collider2D other) => SetTarget(other, hiddenAlpha);
        void OnTriggerExit2D(Collider2D other) => SetTarget(other, 1f);

        void SetTarget(Collider2D other, float alpha)
        {
            if (!other.CompareTag("Player")) return;
            target = alpha;
            enabled = true;
        }

        void Update()
        {
            var color = tree.color;
            color.a = Mathf.MoveTowards(color.a, target, fadeSpeed * Time.deltaTime);
            tree.color = color;
            if (Mathf.Approximately(color.a, target)) enabled = false;
        }
    }
}
