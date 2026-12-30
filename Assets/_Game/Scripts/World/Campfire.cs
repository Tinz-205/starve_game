using System.Collections.Generic;
using LucDiaMoi.Network;
using Unity.Netcode;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace LucDiaMoi.World
{
    /// <summary>Lửa trại: sưởi ấm, soi sáng, nướng đồ. Hết củi thì tắt, thêm gỗ thì cháy tiếp.</summary>
    [NoAutoStaticsCleanup] // lớp này tự dọn biến static khi bị tắt hoặc bị hủy
    public sealed class Campfire : NetworkBehaviour
    {
        static readonly List<Campfire> all = new List<Campfire>();

        [SerializeField] SpriteRenderer body;
        [SerializeField] Light2D glow;
        [SerializeField] Sprite[] flames;
        [SerializeField] Sprite burntOut;

        [Tooltip("Cháy được bao lâu khi vừa đặt, tính bằng giây.")]
        [SerializeField] float startFuel = 180f;
        [SerializeField] float maxFuel = 360f;
        [Tooltip("Đứng trong bán kính này thì được sưởi ấm.")]
        [SerializeField] float warmRadius = 3.5f;
        [SerializeField] float lightRadius = 7.5f;

        /// <summary>Lửa tắt vào giờ nào, theo đồng hồ của phòng. Chỉ cần gửi khi có người thêm củi.</summary>
        readonly NetworkVariable<double> burnsUntil = new NetworkVariable<double>();

        public float Fuel => Room.Current == null ? 0 : Mathf.Max(0, (float)(burnsUntil.Value - Room.Current.Now));
        public bool Burning => Fuel > 0;
        public bool IsFull => Fuel >= maxFuel - 1f;

        public override void OnNetworkSpawn()
        {
            if (IsServer) burnsUntil.Value = Room.Current.Now + startFuel;
        }

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        void Update()
        {
            glow.enabled = Burning;
            if (!Burning)
            {
                body.sprite = burntOut;
                return;
            }

            body.sprite = flames[(int)(Time.time * 8f) % flames.Length];
            // 20 giây cuối lửa nhỏ dần để người chơi kịp nhận ra.
            float strength = Mathf.Lerp(.45f, 1f, Fuel / 20f);
            float flicker = .94f + .06f * Mathf.PerlinNoise(Time.time * 5f, transform.position.x);
            glow.pointLightOuterRadius = lightRadius * strength * flicker;
            // Ban ngày ánh lửa chỉ hơi thấy, càng tối càng rõ.
            float darkness = DayNight.Current != null ? DayNight.Current.Darkness : 0;
            glow.intensity = Mathf.Lerp(.15f, 1.1f, darkness) * flicker;
        }

        /// <summary>Chỉ máy chủ gọi.</summary>
        public void AddFuel(float seconds) =>
            burnsUntil.Value = Room.Current.Now + Mathf.Min(Mathf.Max(maxFuel, seconds), Fuel + seconds); // than bền cháy lâu hơn mức của gỗ

        /// <summary>Có đống lửa nào đang cháy đủ gần để sưởi không?</summary>
        public static bool WarmAt(Vector2 position)
        {
            foreach (var fire in all)
                if (fire.Burning && Vector2.Distance(position, fire.transform.position) <= fire.warmRadius) return true;
            return false;
        }

        /// <summary>Đống lửa đang cháy trong bán kính này. Không có thì trả về null.</summary>
        public static Campfire BurningNear(Vector2 position, float radius)
        {
            foreach (var fire in all)
                if (fire.Burning && Vector2.Distance(position, fire.transform.position) <= radius) return fire;
            return null;
        }

        public static Campfire Near(Vector2 position, float radius)
        {
            foreach (var fire in all)
                if (Vector2.Distance(position, (Vector2)fire.transform.position + Vector2.up * .4f) <= radius) return fire;
            return null;
        }
    }
}
