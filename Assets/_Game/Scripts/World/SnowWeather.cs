using LucDiaMoi.Network;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace LucDiaMoi.World
{
    /// <summary>
    /// Bão tuyết. Giờ bão tính từ đồng hồ chung và mã số bản đồ, nên máy nào cũng thấy cùng một cơn bão
    /// mà không cần gửi gì qua mạng.
    /// </summary>
    [NoAutoStaticsCleanup] // lớp này tự dọn biến static khi bị hủy
    public sealed class SnowWeather : MonoBehaviour
    {
        [Tooltip("Cứ chừng này giây thì có một cơn bão, giờ bắt đầu mỗi lần một khác.")]
        [SerializeField] float cycleSeconds = 300f;
        [SerializeField] float stormSeconds = 75f;
        [Tooltip("Gió mạnh dần và yếu dần trong chừng này giây.")]
        [SerializeField] float fadeSeconds = 10f;

        public static SnowWeather Current { get; private set; }

        /// <summary>0 là trời yên, 1 là giữa cơn bão.</summary>
        public float Strength { get; private set; }
        /// <summary>Còn bao nhiêu giây nữa thì bão tới. Đang bão thì là số âm.</summary>
        public float SecondsToStorm { get; private set; } = float.MaxValue;

        void Awake() => Current = this;

        void OnDestroy()
        {
            if (Current == this) Current = null;
        }

        void Update()
        {
            if (Room.Current == null)
            {
                Strength = 0;
                SecondsToStorm = float.MaxValue;
                return;
            }
            double now = Room.Current.Now;
            int cycle = (int)(now / cycleSeconds);
            float start = Mathf.Lerp(60f, cycleSeconds - stormSeconds - 5f, Roll(cycle));
            float second = (float)(now - cycle * (double)cycleSeconds) - start; // tính từ lúc bão bắt đầu
            Strength = Mathf.Clamp01(Mathf.Min(second, stormSeconds - second) / fadeSeconds);
            SecondsToStorm = second < stormSeconds ? -second : float.MaxValue;
        }

        /// <summary>Số từ 0 đến 1, cố định cho mỗi cơn bão của mỗi bản đồ.</summary>
        static float Roll(int cycle)
        {
            unchecked
            {
                uint h = (uint)cycle * 0x9E3779B1u ^ (uint)ForestBuilder.Current.Seed * 0x85EBCA77u;
                h ^= h >> 15; h *= 0x2C1B3C6Du; h ^= h >> 13;
                return (h & 0xffff) / 65535f;
            }
        }
    }
}
