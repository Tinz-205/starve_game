using LucDiaMoi.Audio;
using UnityEngine;

namespace LucDiaMoi.Animals
{
    /// <summary>
    /// Vòng đỏ trên mặt đất báo chỗ sắp trúng đòn. Phần đỏ đậm lan từ giữa ra, chạm tới viền là lúc đòn giáng xuống.
    /// Chỉ là hình ảnh trên từng máy, xong việc thì tự biến mất.
    /// </summary>
    public sealed class DangerZone : MonoBehaviour
    {
        const float FallSeconds = .55f;
        const float FallHeight = 11f;

        [SerializeField] SpriteRenderer rim;
        [SerializeField] SpriteRenderer fill;
        [Tooltip("Hòn đá rơi xuống, chỉ dùng cho chiêu ném đá.")]
        [SerializeField] SpriteRenderer boulder;
        [SerializeField] ParticleSystem sparks;
        [Tooltip("Hình viền cho từng cỡ vòng. Chọn hình có cỡ gần nhất để pixel không bị phóng méo.")]
        [SerializeField] Sprite[] rims;

        float started, length, size;
        bool rock, landed;

        public void Show(float radius, float delay, bool withRock)
        {
            started = Time.time;
            length = delay;
            size = radius;
            rock = withRock;
            var best = rims[0];
            foreach (var sprite in rims)
                if (Mathf.Abs(sprite.bounds.extents.x - radius) < Mathf.Abs(best.bounds.extents.x - radius)) best = sprite;
            rim.sprite = fill.sprite = best;
            Update();
        }

        void Update()
        {
            float left = started + length - Time.time;
            float done = Mathf.Clamp01(1f - left / length);
            fill.transform.localScale = Vector3.one * done;
            rim.color = new Color(1f, .3f, .16f, Mathf.Lerp(.55f, 1f, done));

            boulder.enabled = rock && !landed && left < FallSeconds;
            if (boulder.enabled) boulder.transform.localPosition = new Vector3(0, Mathf.Max(0, left / FallSeconds) * FallHeight);
            if (left > 0 || landed) return;

            landed = true;
            rim.enabled = fill.enabled = boulder.enabled = false;
            GameAudio.Play(rock ? Sfx.RockLand : size > 2f ? Sfx.Slam : Sfx.Flame, transform.position);
            sparks.Emit(rock ? 22 : 16);
            Destroy(gameObject, 1.2f);
        }
    }
}
