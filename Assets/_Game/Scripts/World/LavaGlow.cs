using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace LucDiaMoi.World
{
    /// <summary>Ánh đỏ hắt lên từ vũng dung nham, sáng tối chậm như đang thở. Ban ngày chỉ hơi thấy.</summary>
    public sealed class LavaGlow : MonoBehaviour
    {
        [SerializeField] Light2D glow;
        [SerializeField] float dayStrength = .12f;
        [SerializeField] float nightStrength = .85f;

        void Update()
        {
            float breath = .85f + .15f * Mathf.Sin(Time.time * 1.6f + transform.position.x * .7f);
            glow.intensity = Mathf.Lerp(dayStrength, nightStrength, DayNight.Current.Darkness) * breath;
        }
    }
}
