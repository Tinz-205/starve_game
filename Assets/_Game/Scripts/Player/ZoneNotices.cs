using System.Collections.Generic;
using LucDiaMoi.Audio;
using LucDiaMoi.World;
using Unity.Netcode;
using UnityEngine;

namespace LucDiaMoi.Player
{
    /// <summary>Nhắc người chơi khi bước vào vùng lạ mà thiếu đồ, khi quá nóng, và khi bão tuyết sắp tới. Lần đầu đến một vùng thì được điểm. Chạy ở máy chủ.</summary>
    public sealed class ZoneNotices : NetworkBehaviour
    {
        [SerializeField] PlayerStats stats;
        [SerializeField] PlayerInventory inventory;
        [SerializeField] PlayerBoat boat;
        [Tooltip("Ra vào liên tục ở ranh giới thì chừng này giây mới nhắc lại.")]
        [SerializeField] float pauseSeconds = 45f;
        [SerializeField] int pointsPerZone = 40;

        readonly HashSet<Zone> visited = new HashSet<Zone> { Zone.Forest };

        Zone zone;
        float quietUntil, nextCheck;
        bool warnedOfStorm, warnedOfHeat;

        void Update()
        {
            if (!IsSpawned || !IsServer || Time.time < nextCheck) return;
            if (!stats.Alive) // chơi lại thì khám phá lại từ đầu, giống như điểm
            {
                visited.Clear();
                visited.Add(Zone.Forest);
                return;
            }
            nextCheck = Time.time + .5f;

            var now = ForestBuilder.Current.ZoneAt(transform.position);
            if (now != zone)
            {
                zone = now;
                if (Time.time > quietUntil) Greet();
                if (visited.Add(zone))
                {
                    inventory.AddScore(pointsPerZone);
                    inventory.Say($"Lần đầu đến {ZoneName(zone)}! +{pointsPerZone} điểm", Sfx.Good);
                }
            }
            if (zone == Zone.Snow) WatchStorm();
            else warnedOfStorm = false;
            WatchHeat();
        }

        static string ZoneName(Zone zone) => zone switch
        {
            Zone.Snow => "vùng tuyết", Zone.Sea => "biển", Zone.Desert => "sa mạc", Zone.Lava => "vùng dung nham", _ => "rừng"
        };

        void Greet()
        {
            string text = zone switch
            {
                Zone.Snow when stats.ColdProtection < .5f => "Lạnh thấu xương! Không có áo lông thì chỉ chịu được chừng nửa phút.",
                Zone.Snow => "Vùng tuyết. Áo lông giữ ấm được, nhớ mang đuốc và gỗ nhóm lửa.",
                Zone.Desert when DayNight.Current.IsNight => "Sa mạc về đêm lạnh buốt. Nhóm lửa hoặc mặc đồ ấm vào.",
                Zone.Desert when Mathf.Max(stats.SunProtection, stats.HeatProtection) < .5f => "Nắng như đổ lửa! Nóng quá thì nép vào bóng đá, cây hoặc xuống nước.",
                Zone.Desert => "Sa mạc. Khát nhanh gấp đôi, nhớ mang nước. Coi chừng bọ cạp dưới cát.",
                Zone.Lava when stats.HeatProtection < .5f => "Nóng cháy da! Không có áo chịu nhiệt thì chỉ chịu được chưa tới một phút.",
                Zone.Lava => "Vùng dung nham. Đừng giẫm lên dung nham, và coi chừng kỳ nhông lửa.",
                Zone.Sea when boat.Current == null => "Ra khơi mà không có thuyền thì dễ gặp cá mập.",
                Zone.Sea => "Biển khơi. Tìm đảo có kho báu, và coi chừng cá mập.",
                _ => ""
            };
            if (text.Length == 0) return;
            quietUntil = Time.time + pauseSeconds;
            inventory.Say(text);
        }

        void WatchHeat()
        {
            bool hot = stats.WarmthNow > 80f;
            if (hot && !warnedOfHeat) inventory.Say("Nóng quá rồi! Tìm bóng râm hoặc nước ngay.", Sfx.Danger);
            warnedOfHeat = stats.WarmthNow > (warnedOfHeat ? 60f : 80f);
        }

        void WatchStorm()
        {
            float left = SnowWeather.Current.SecondsToStorm;
            bool near = left < 20f;
            if (near && !warnedOfStorm) inventory.Say(left > 0 ? "Gió đang mạnh lên, bão tuyết sắp tới!" : "Đang có bão tuyết, tìm chỗ nhóm lửa đi!", Sfx.Danger);
            warnedOfStorm = near;
        }
    }
}
