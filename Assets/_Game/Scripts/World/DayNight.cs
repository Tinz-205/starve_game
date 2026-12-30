using System;
using LucDiaMoi.Network;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace LucDiaMoi.World
{
    public enum DayPhase { Day, Dusk, Night }

    /// <summary>Đồng hồ của thế giới và ánh sáng mặt trời.</summary>
    [NoAutoStaticsCleanup] // lớp này tự dọn biến static khi bị tắt hoặc bị hủy
    public sealed class DayNight : MonoBehaviour
    {
        [Header("Độ dài từng buổi, tính bằng phút")]
        [SerializeField] float dayMinutes = 11f;
        [SerializeField] float duskMinutes = 3f;
        [SerializeField] float nightMinutes = 6f;
        [Tooltip("Bắt đầu ở phút thứ mấy. Đặt 13 để thử nhanh lúc trời tối.")]
        [SerializeField] float startMinute;

        [Header("Ánh sáng")]
        [SerializeField] Light2D sun;
        [SerializeField] Color morning = new Color(1f, .93f, .78f);
        [SerializeField] Color noon = new Color(1f, .98f, .93f);
        [SerializeField] Color sunset = new Color(1f, .62f, .38f);
        [SerializeField] Color midnight = new Color(.35f, .45f, .95f);
        [SerializeField, Range(0, 1)] float nightBrightness = .035f;

        float seconds;

        public static DayNight Current { get; private set; }

        /// <summary>Phát ra mỗi khi chuyển buổi.</summary>
        public event Action<DayPhase> PhaseChanged;

        public int Day { get; private set; } = 1;
        public DayPhase Phase { get; private set; }
        public bool IsNight => Phase == DayPhase.Night;
        /// <summary>0 là sáng hẳn, 1 là tối hẳn.</summary>
        public float Darkness { get; private set; }
        /// <summary>Số giây còn lại của buổi hiện tại.</summary>
        public float SecondsLeft => Phase switch
        {
            DayPhase.Day => DayEnd - seconds,
            DayPhase.Dusk => DuskEnd - seconds,
            _ => NightEnd - seconds
        };

        float DayEnd => dayMinutes * 60f;
        float DuskEnd => DayEnd + duskMinutes * 60f;
        float NightEnd => DuskEnd + nightMinutes * 60f;

        /// <summary>Giây trong ngày lúc phòng vừa mở.</summary>
        public float StartSecond => startMinute * 60f;

        void Awake()
        {
            Current = this;
            Apply();
        }

        void OnDestroy()
        {
            if (Current == this) Current = null;
        }

        void Update() => Apply();

        /// <summary>Tua tới một phút trong ngày. Chỉ máy chủ gọi được.</summary>
        public void SkipTo(float minute) => Room.Current.Advance(Mathf.Repeat(minute * 60f - seconds, NightEnd));

        void Apply()
        {
            // Chưa vào phòng thì đứng yên ở giờ bắt đầu, vào phòng rồi thì theo đồng hồ chung.
            double now = Room.Current != null ? Room.Current.Now : StartSecond;
            Day = (int)(now / NightEnd) + 1;
            seconds = (float)(now % NightEnd);

            var phase = seconds < DayEnd ? DayPhase.Day : seconds < DuskEnd ? DayPhase.Dusk : DayPhase.Night;
            Light();
            if (phase == Phase) return;
            Phase = phase;
            PhaseChanged?.Invoke(phase);
        }

        void Light()
        {
            // Trời tối dần trong 60 giây cuối hoàng hôn và sáng dần trong 30 giây cuối đêm.
            float falling = Mathf.InverseLerp(DuskEnd - 60f, DuskEnd, seconds);
            float rising = Mathf.InverseLerp(NightEnd - 30f, NightEnd, seconds);
            Darkness = Mathf.SmoothStep(0, 1, falling) * (1f - Mathf.SmoothStep(0, 1, rising));

            var daylight = seconds < DuskEnd
                ? Color.Lerp(Color.Lerp(morning, noon, seconds / 90f), sunset, Mathf.InverseLerp(DayEnd - 30f, DuskEnd - 60f, seconds))
                : morning;
            sun.color = Color.Lerp(daylight, midnight, Darkness);
            sun.intensity = Mathf.Lerp(1f, nightBrightness, Darkness);
        }
    }
}
