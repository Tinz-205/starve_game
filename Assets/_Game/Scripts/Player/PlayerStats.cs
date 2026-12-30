using System;
using LucDiaMoi.Network;
using LucDiaMoi.World;
using Unity.Netcode;
using UnityEngine;

namespace LucDiaMoi.Player
{
    /// <summary>Đang bị gì, để mọi máy cùng thấy nhân vật đổi màu.</summary>
    public enum Ailment : byte { None, Poisoned, Burning }

    /// <summary>
    /// Các thanh sinh tồn: Máu, No, Nước, Nhiệt, và Hơi thở khi lặn. Thanh nào cũng chạy từ 0 đến 100.
    /// Máy chủ tính, rồi gửi con số cho chính người chơi đó.
    /// </summary>
    public sealed class PlayerStats : NetworkBehaviour
    {
        public const float Max = 100f;

        [Header("Tốc độ giảm, điểm mỗi giây")]
        [SerializeField] float hungerPerSecond = 1f / 4f;
        [SerializeField] float thirstPerSecond = 1f / 3f;

        [Header("Nhiệt, điểm mỗi giây")]
        [SerializeField] float nightChill = .5f;
        [SerializeField] float dayRecovery = 1f;
        [SerializeField] float fireWarmth = 2f;
        [SerializeField] float fireWarmthLimit = 60f;
        [Tooltip("Cái lạnh ở vùng tuyết, ban ngày và ban đêm.")]
        [SerializeField] float snowDayChill = 1.625f;
        [SerializeField] float snowNightChill = 2f;
        [Tooltip("Ban ngày ở vùng tuyết, nắng sưởi thêm chừng này. Không mặc gì thì còn lạnh 1,5, mặc áo lông thì còn 0,2.")]
        [SerializeField] float snowSun = .125f;
        [Tooltip("Giữa cơn bão tuyết thì lạnh gấp mấy lần.")]
        [SerializeField] float blizzardFactor = 1.5f;

        [Header("Vùng nóng, điểm mỗi giây")]
        [SerializeField] float desertDayHeat = 1.5f;
        [SerializeField] float desertNightChill = 1.25f;
        [SerializeField] float lavaHeat = 1f;
        [Tooltip("Đứng trong bóng râm hoặc trong nước thì bớt nóng chừng này, dừng ở 50.")]
        [SerializeField] float shadeCooling = 2f;
        [Tooltip("Ban ngày ở sa mạc thì khát nhanh gấp mấy lần.")]
        [SerializeField] float desertThirst = 2f;

        [Header("Độc và bỏng, máu mất mỗi giây")]
        [SerializeField] float poisonDamage = 1.5f;
        [SerializeField] float burnDamage = 3f;
        [Tooltip("Đứng ngay trên dung nham.")]
        [SerializeField] float lavaDamage = 12f;

        [Header("Hơi thở, điểm mỗi giây")]
        [SerializeField] float divingBreath = 5f;
        [SerializeField] float breathRecovery = 25f;
        [SerializeField] float drowningDamage = 5f;
        [SerializeField] PlayerDiving diving;

        [Header("Máu, điểm mỗi giây")]
        [SerializeField] float regeneration = .5f;
        [SerializeField] float starvingDamage = 1f;
        [SerializeField] float temperatureDamage = 2f;
        [Tooltip("Băng gạc hồi máu nhanh chừng này.")]
        [SerializeField] float bandageHealing = 2f;

        readonly NetworkVariable<Vitals> shown = new NetworkVariable<Vitals>(default, NetworkVariableReadPermission.Owner);
        readonly NetworkVariable<bool> alive = new NetworkVariable<bool>(true);
        readonly NetworkVariable<Ailment> ailment = new NetworkVariable<Ailment>();

        // Số chính xác, chỉ máy chủ dùng.
        float health = Max, food = Max, water = Max, warmth = 50f, breath = Max;
        float bandageLeft, aliveSince;
        float poisonLeft, burnLeft, nextLook;
        bool shaded;
        Zone zone;
        Ground ground;

        public float Health => shown.Value.Health;
        public float Food => shown.Value.Food;
        public float Water => shown.Value.Water;
        public float Warmth => shown.Value.Warmth;
        public float Breath => shown.Value.Breath;
        public bool Alive => alive.Value;
        public Ailment Ailment => ailment.Value;

        /// <summary>Hơi ấm từ món đang cầm, ví dụ đuốc.</summary>
        public float HeldWarmth { get; set; }
        /// <summary>Quần áo chặn được bao nhiêu phần cái lạnh, từ 0 đến 1.</summary>
        public float ColdProtection { get; set; }
        /// <summary>Chặn được bao nhiêu phần cái nắng sa mạc, và cái nóng nói chung, từ 0 đến 1.</summary>
        public float SunProtection { get; set; }
        public float HeatProtection { get; set; }
        /// <summary>Đồ lặn làm hơi thở giảm chậm bao nhiêu phần, từ 0 đến 1.</summary>
        public float BreathSaving { get; set; }
        /// <summary>Số Nhiệt chính xác. Chỉ máy chủ biết.</summary>
        public float WarmthNow => warmth;
        /// <summary>Đã sống được bao lâu kể từ lần hồi sinh gần nhất. Chỉ máy chủ biết.</summary>
        public float SecondsAlive => Time.time - aliveSince;
        /// <summary>Lý do mất máu gần nhất, để báo khi chết.</summary>
        public string LastHarm { get; private set; } = "";

        /// <summary>Chỉ phát ra ở máy chủ.</summary>
        public event Action Died;
        /// <summary>Phát ra ở mọi máy khi nhân vật chết hoặc sống lại.</summary>
        public event Action<bool> AliveChanged;

        public override void OnNetworkSpawn()
        {
            alive.OnValueChanged += OnAliveChanged;
            aliveSince = Time.time;
            if (IsServer) Publish();
        }

        public override void OnNetworkDespawn() => alive.OnValueChanged -= OnAliveChanged;

        void OnAliveChanged(bool before, bool now) => AliveChanged?.Invoke(now);

        void Update()
        {
            if (!IsSpawned || !IsServer) return;
            if (Alive) Live(Time.deltaTime);
            Publish();
        }

        void Live(float dt)
        {
            LookAround();
            food = Mathf.Max(0, food - hungerPerSecond * dt);
            water = Mathf.Max(0, water - thirstPerSecond * (zone == Zone.Desert && !IsNight ? desertThirst : 1f) * dt);
            UpdateWarmth(dt);
            if (diving.IsUnder) breath = Mathf.Max(0, breath - divingBreath * (1f - BreathSaving) * dt);
            else breath = Mathf.Min(Max, breath + breathRecovery * dt);

            if (breath <= 0) Hurt(drowningDamage * dt, "hết hơi dưới nước");
            if (food <= 0) Hurt(starvingDamage * dt, "đói");
            if (water <= 0) Hurt(starvingDamage * dt, "khát");
            if (warmth <= 0) Hurt(temperatureDamage * dt, "lạnh");
            if (warmth >= Max) Hurt(temperatureDamage * dt, "nóng");
            UpdateAilments(dt);

            if (Alive && food > 50 && water > 50 && warmth >= 20 && warmth <= 80)
                health = Mathf.Min(Max, health + regeneration * dt);

            if (!Alive || bandageLeft <= 0) return;
            float healed = Mathf.Min(bandageLeft, bandageHealing * dt);
            bandageLeft -= healed;
            health = Mathf.Min(Max, health + healed);
        }

        static bool IsNight => DayNight.Current != null && DayNight.Current.IsNight;

        /// <summary>Xem mình đang đứng ở đâu. Tìm bóng râm hơi tốn nên mỗi phần ba giây mới làm một lần.</summary>
        void LookAround()
        {
            var forest = ForestBuilder.Current;
            zone = forest.ZoneAt(transform.position);
            ground = forest.GroundAt(transform.position);
            if (Time.time < nextLook) return;
            nextLook = Time.time + .33f;
            shaded = (zone == Zone.Desert || zone == Zone.Lava) && Shade.At(transform.position);
        }

        void UpdateAilments(float dt)
        {
            if (ground == Ground.Lava)
            {
                Hurt(lavaDamage * dt, "rơi vào dung nham");
                Burn(2f);
            }
            else if (ground <= Ground.Shallow) burnLeft = 0; // xuống nước là tắt lửa
            if (burnLeft > 0) Hurt(burnDamage * dt, "bị bỏng");
            if (poisonLeft > 0) Hurt(poisonDamage * dt, "trúng độc");
            burnLeft = Mathf.Max(0, burnLeft - dt);
            poisonLeft = Mathf.Max(0, poisonLeft - dt);
            ailment.Value = burnLeft > 0 ? Ailment.Burning : poisonLeft > 0 ? Ailment.Poisoned : Ailment.None;
        }

        /// <summary>Sa mạc ban ngày và vùng dung nham: chỉ có nóng thêm, trừ khi vào bóng râm hoặc xuống nước.</summary>
        void HeatUp(float dt)
        {
            if (shaded || ground <= Ground.Shallow)
            {
                warmth = Mathf.MoveTowards(warmth, 50f, shadeCooling * dt);
                return;
            }
            float heat = zone == Zone.Lava ? lavaHeat * (1f - HeatProtection) : desertDayHeat * (1f - Mathf.Max(SunProtection, HeatProtection));
            warmth = Mathf.Min(Max, warmth + heat * dt);
        }

        void UpdateWarmth(float dt)
        {
            if (zone == Zone.Lava || (zone == Zone.Desert && !IsNight))
            {
                HeatUp(dt);
                return;
            }
            if (Campfire.WarmAt(transform.position))
            {
                if (warmth < fireWarmthLimit) warmth = Mathf.Min(fireWarmthLimit, warmth + fireWarmth * dt);
                return;
            }

            bool night = IsNight;
            if (zone == Zone.Snow)
            {
                float storm = Mathf.Lerp(1f, blizzardFactor, SnowWeather.Current != null ? SnowWeather.Current.Strength : 0);
                float chill = (night ? snowNightChill : snowDayChill) * storm * (1f - ColdProtection) - (night ? 0 : snowSun);
                float change = HeldWarmth - chill;
                // Đuốc và nắng chỉ giữ ấm, không làm nóng hơn mức bình thường.
                warmth = change > 0 ? Mathf.Max(warmth, Mathf.Min(50f, warmth + change * dt)) : Mathf.Max(0, warmth + change * dt);
            }
            else if (night) warmth = Mathf.Clamp(warmth + (HeldWarmth - (zone == Zone.Desert ? desertNightChill : nightChill) * (1f - ColdProtection)) * dt, 0, Max);
            else warmth = Mathf.MoveTowards(warmth, 50f, dayRecovery * dt);
        }

        /// <summary>NetworkVariable chỉ gửi đi khi con số làm tròn thật sự đổi.</summary>
        void Publish() => shown.Value = new Vitals
        {
            Health = (byte)Mathf.CeilToInt(health), Food = (byte)Mathf.CeilToInt(food),
            Water = (byte)Mathf.CeilToInt(water), Warmth = (byte)Mathf.CeilToInt(warmth), Breath = (byte)Mathf.CeilToInt(breath)
        };

        // ------------------------------------------------- chỉ máy chủ gọi

        public void Consume(int addFood, int addWater, int addHealth)
        {
            if (!Alive) return;
            food = Mathf.Clamp(food + addFood, 0, Max);
            water = Mathf.Clamp(water + addWater, 0, Max);
            if (addHealth < 0) Hurt(-addHealth, "đồ ăn sống");
            else health = Mathf.Min(Max, health + addHealth);
        }

        /// <summary>Băng bó: máu hồi dần chứ không đầy ngay.</summary>
        public void Bandage(int amount)
        {
            bandageLeft = Mathf.Max(bandageLeft, amount);
            poisonLeft = 0; // băng gạc rút luôn nọc độc
        }

        public void Poison(float seconds) => poisonLeft = Alive ? Mathf.Max(poisonLeft, seconds) : 0;
        public void Burn(float seconds) => burnLeft = Alive ? Mathf.Max(burnLeft, seconds) : 0;

        public void Hurt(float amount, string reason)
        {
            if (!Alive) return;
            LastHarm = reason;
            health = Mathf.Max(0, health - amount);
            if (health > 0) return;
            alive.Value = false;
            Died?.Invoke();
        }

        public void ResetAll()
        {
            health = food = water = breath = Max;
            warmth = 50f;
            bandageLeft = poisonLeft = burnLeft = 0;
            ailment.Value = Ailment.None;
            aliveSince = Time.time;
            alive.Value = true;
        }
    }
}
