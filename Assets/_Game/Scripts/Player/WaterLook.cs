using LucDiaMoi.World;
using UnityEngine;

namespace LucDiaMoi.Player
{
    /// <summary>
    /// Cho người và thú chìm xuống khi vào nước: nước nông ngập bàn chân, nước sâu chỉ còn đầu và vai.
    /// Phần dưới mặt nước được giấu bằng SpriteMask.
    /// </summary>
    public sealed class WaterLook : MonoBehaviour
    {
        const float Pixel = 1f / 16f;

        [Tooltip("Vật chứa thân và món đang cầm, sẽ bị kéo xuống.")]
        [SerializeField] Transform sinking;
        [SerializeField] GameObject shadow;
        [SerializeField] SpriteMask mask;
        [SerializeField] SpriteRenderer ripple;
        [SerializeField] Sprite[] rippleFrames;

        [Header("Độ chìm, tính bằng pixel")]
        [SerializeField] float shallowDepth = 3f;
        [SerializeField] float deepDepth = 7f;
        [SerializeField] float pixelsPerSecond = 40f;

        float depth, lift;
        float seatHeight, seatDepth;
        bool seated;

        /// <summary>Đang lặn thì không vẽ gợn nước quanh người.</summary>
        public bool Submerged { get; set; }

        /// <summary>Ngồi lên thuyền: người cao lên khỏi mặt nước, chân khuất trong lòng thuyền.</summary>
        public void Sit(float height, float hiddenPixels)
        {
            seated = true;
            seatHeight = height;
            seatDepth = hiddenPixels;
        }

        public void StandUp() => seated = false;

        void LateUpdate()
        {
            // Nâng từng phần chứ không nâng cả người: thứ tự vẽ tính theo chân, nâng cả người thì bị vẽ khuất sau thuyền.
            float height = seated ? seatHeight : 0;
            mask.transform.localPosition += Vector3.up * (height - lift);
            lift = height;
            if (seated)
            {
                depth = seatDepth;
                sinking.localPosition = Vector3.up * (seatHeight - seatDepth * Pixel);
                mask.enabled = seatDepth > 0;
                if (shadow != null) shadow.SetActive(false);
                ripple.enabled = false;
                return;
            }

            var ground = ForestBuilder.Current.GroundAt(transform.position);
            float target = ground == Ground.Deep ? deepDepth : ground == Ground.Shallow ? shallowDepth : 0;
            depth = Mathf.MoveTowards(depth, target, pixelsPerSecond * Time.deltaTime);

            // Ở nước sâu thì nhấp nhô nhẹ. Làm tròn theo pixel để hình không bị nhòe.
            float bob = ground == Ground.Deep ? Mathf.Sin(Time.time * 4f) * .9f : 0;
            sinking.localPosition = Vector3.down * (Mathf.Round(depth + bob) * Pixel);

            bool wet = depth > .5f;
            mask.enabled = wet;
            if (shadow != null) shadow.SetActive(!wet);
            ripple.enabled = wet && !Submerged;
            ripple.sprite = rippleFrames[(int)(Time.time * 3f) % rippleFrames.Length];
        }
    }
}
