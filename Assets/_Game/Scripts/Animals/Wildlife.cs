using System;
using System.Collections.Generic;
using LucDiaMoi.Audio;
using LucDiaMoi.Building;
using LucDiaMoi.Player;
using LucDiaMoi.World;
using Unity.Netcode;
using UnityEngine;
using Random = UnityEngine.Random;

namespace LucDiaMoi.Animals
{
    /// <summary>
    /// Người quản thú: thả thú vào đúng vùng của nó khi mở phòng, bù con mới khi có con bị hạ, và ban đêm lùa sói tới gần người chơi.
    /// Nằm trên Prefab phòng chơi và chỉ chạy trên máy chủ.
    /// </summary>
    public sealed class Wildlife : NetworkBehaviour
    {
        const float UnseenDistance = 26f; // xa hơn chừng này thì không ai thấy con thú hiện ra
        const float CheckSeconds = 3f;

        [SerializeField] Animal[] species;

        [Header("Sói ban đêm")]
        [Tooltip("Mỗi người có bao nhiêu giây yên ổn giữa hai lần bị sói tìm tới.")]
        [SerializeField] float huntPauseSeconds = 75f;
        [Tooltip("Vừa vào phòng hoặc vừa sống lại thì được yên chừng này giây.")]
        [SerializeField] float graceSeconds = 40f;
        [SerializeField] int firstNightPack = 2;
        [SerializeField] int laterPack = 3;

        // Mỗi chỗ trống là một đàn (hoặc một con) cần được bù vào lúc nào đó.
        readonly List<(Animal kind, float at, Vector2? home)> waiting = new List<(Animal, float, Vector2?)>();
        readonly Dictionary<GamePlayer, float> nextHunt = new Dictionary<GamePlayer, float>();
        readonly Collider2D[] touching = new Collider2D[1];
        ForestMap map;
        float nextCheck;

        public override void OnNetworkSpawn()
        {
            if (!IsServer) return;
            map = ForestBuilder.Current.Map;
            foreach (var kind in species) Populate(kind);
        }

        // ------------------------------------------------- lúc mở phòng

        void Populate(Animal kind)
        {
            switch (kind.Data.temperament)
            {
                case Temperament.Territorial when kind.Data.boss:
                    Release(kind, new Vector2(map.Lair.x, map.Lair.y));
                    break;
                case Temperament.Territorial:
                    foreach (var den in FindDens(kind)) Release(kind, den);
                    break;
                case Temperament.Ambusher:
                    foreach (var lake in map.Lakes)
                        for (int i = 0; i < kind.Data.amount; i++) Release(kind, new Vector2(lake.x, lake.y));
                    break;
                default:
                    for (int i = 0; i < kind.Data.amount; i++)
                        if (TryFindHome(kind, 0, out var home)) Release(kind, home);
                    break;
            }
        }

        /// <summary>Gấu ở cạnh những cụm đá lớn trong vùng của nó, cách xa điểm xuất hiện và cách xa nhau.</summary>
        List<Vector2> FindDens(Animal kind)
        {
            int count = kind.Data.amount;
            var rock = kind.Data.zone switch { Zone.Snow => PropKind.SnowRock, Zone.Lava => PropKind.BasaltRock, Zone.Desert => PropKind.DesertRock, _ => PropKind.RockBig };
            var dens = new List<Vector2>();
            for (float apart = 60f; apart > 15f && dens.Count < count; apart -= 10f)
                foreach (var prop in map.Props)
                {
                    if (dens.Count == count) break;
                    if (prop.Kind != rock || FromSpawnPoints(prop.X, prop.Y) < 12f) continue;
                    var spot = new Vector2(prop.X + .5f, prop.Y - 1.5f);
                    if (dens.TrueForAll(den => Vector2.Distance(den, spot) >= apart) && Fits(kind, spot)) dens.Add(spot);
                }
            return dens;
        }

        float FromSpawnPoints(float x, float y)
        {
            float best = float.MaxValue;
            foreach (var s in map.SpawnPoints) best = Mathf.Min(best, Vector2.Distance(new Vector2(s.x, s.y), new Vector2(x, y)));
            return best;
        }

        // ------------------------------------------------- tìm chỗ và thả thú

        bool TryFindHome(Animal kind, float fromPlayers, out Vector2 home)
        {
            float fromSpawn = kind.Data.damage > 0 ? 9f : 5f;
            for (int i = 0; i < 400; i++)
            {
                home = new Vector2(Random.Range(6f, map.Width - 6f), Random.Range(6f, map.Height - 6f));
                if (Fits(kind, home) && !Structure.AnyNear(home, 8f) && FromSpawnPoints(home.x, home.y) >= fromSpawn && FarFromPlayers(home, fromPlayers)) return true;
            }
            home = default;
            return false;
        }

        /// <summary>Đúng vùng, đúng loại nền và không vướng cây đá.</summary>
        bool Fits(Animal kind, Vector2 spot)
        {
            int x = Mathf.FloorToInt(spot.x), y = Mathf.FloorToInt(spot.y);
            var ground = map.At(x, y);
            // Thú rừng đi được cả trên cát lẫn nước nông, nhưng chỗ ở thì phải là cỏ.
            var lowest = kind.Data.highestGround == Ground.Grass ? Ground.Grass : kind.Data.lowestGround;
            if (ground < lowest || ground > kind.Data.highestGround) return false;
            // Cá sấu thì hồ nào cũng ở, kể cả hồ giữa sa mạc.
            bool home = kind.Data.temperament == Temperament.Ambusher
                || (kind.Data.zone == Zone.Sea ? map.OffShore(x, y) >= kind.Data.offShore : map.ZoneAt(x, y) == kind.Data.zone);
            if (!home) return false;
            var solid = new ContactFilter2D { useTriggers = false };
            return Physics2D.OverlapCircle(spot, .7f, solid, touching) == 0;
        }

        static bool FarFromPlayers(Vector2 spot, float distance)
        {
            foreach (var player in GamePlayer.All)
                if (Vector2.Distance(player.transform.position, spot) < distance) return false;
            return true;
        }

        /// <summary>Thả một con, hoặc cả đàn nếu loài đó đi theo đàn.</summary>
        Pack Release(Animal kind, Vector2 home, int size = 0)
        {
            var pack = new Pack();
            if (size == 0) size = kind.Data.temperament == Temperament.PackHunter ? PackSize : kind.Data.groupSize;
            for (int i = 0; i < size; i++)
            {
                var spot = home;
                for (int t = 0; t < 30; t++)
                {
                    float radius = kind.Data.temperament == Temperament.Ambusher ? kind.Data.roamRadius : 2f + size * .5f;
                    var candidate = home + Random.insideUnitCircle * radius;
                    if (!Fits(kind, candidate)) continue;
                    spot = candidate;
                    break;
                }
                var animal = Instantiate(kind, spot, Quaternion.identity);
                animal.Brain.Join(pack, home);
                animal.Fell += fallen => OnFell(kind, fallen, pack, home);
                animal.NetworkObject.Spawn();
            }
            return pack;
        }

        int PackSize => DayNight.Current.Day == 1 ? firstNightPack : laterPack;

        void OnFell(Animal kind, Animal fallen, Pack pack, Vector2 home)
        {
            pack.Members.Remove(fallen.Brain);
            if (pack.Members.Count > 0) return; // đàn còn con nào thì chưa bù
            bool fixedHome = kind.Data.temperament == Temperament.Territorial || kind.Data.temperament == Temperament.Ambusher;
            waiting.Add((kind, Time.time + kind.Data.returnSeconds, fixedHome ? home : (Vector2?)null));
        }

        // ------------------------------------------------- trong lúc chơi

        void Update()
        {
            if (!IsSpawned || !IsServer || Time.time < nextCheck) return;
            nextCheck = Time.time + CheckSeconds;
            Refill();
            foreach (var kind in species)
                if (kind.Data.temperament == Temperament.PackHunter)
                {
                    if (DayNight.Current.IsNight) SendHunters(kind);
                    else DismissExtras(kind);
                }
        }

        void Refill()
        {
            for (int i = waiting.Count - 1; i >= 0; i--)
            {
                var (kind, at, home) = waiting[i];
                if (Time.time < at) continue;
                if (home.HasValue ? !FarFromPlayers(home.Value, UnseenDistance) : !TryFindHome(kind, UnseenDistance, out _)) continue;
                var spot = home ?? default;
                if (!home.HasValue && !TryFindHome(kind, UnseenDistance, out spot)) continue;
                waiting.RemoveAt(i);
                Release(kind, spot);
            }
        }

        /// <summary>Ban đêm, ai chưa có sói ở gần thì một đàn sẽ tìm tới.</summary>
        void SendHunters(Animal kind)
        {
            foreach (var player in GamePlayer.All)
            {
                if (!player.Stats.Alive || player.Stats.SecondsAlive < graceSeconds) continue;
                if (nextHunt.TryGetValue(player, out float at) && Time.time < at) continue;
                Vector2 center = player.transform.position;

                int friends = 0, wolves = 0;
                foreach (var other in GamePlayer.All)
                    if (other.Stats.Alive && Vector2.Distance(other.transform.position, center) < 14f) friends++;
                foreach (var animal in Animal.All)
                    if (animal.Data == kind.Data && !animal.Dead && Vector2.Distance(animal.transform.position, center) < UnseenDistance) wolves++;
                if (wolves >= PackSize * (1 + friends / 5)) continue; // đông người thì thêm đàn, nhưng không vây kín

                if (!TryFindAmbush(kind, center, out var from)) continue;
                var pack = IdlePack(kind) ?? Release(kind, from);
                foreach (var wolf in pack.Members)
                {
                    wolf.GetComponent<AnimalMotor>().TeleportTo(from + Random.insideUnitCircle * 1.5f);
                    wolf.HuntDown(player, from);
                }
                Howl(center);
            }
        }

        /// <summary>Một chỗ ngay ngoài tầm nhìn của người đó, và cũng không ai khác nhìn thấy.</summary>
        bool TryFindAmbush(Animal kind, Vector2 center, out Vector2 spot)
        {
            for (int i = 0; i < 40; i++)
            {
                float angle = Random.value * Mathf.PI * 2f;
                spot = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(19f, 23f);
                if (ForestBuilder.Current.Bounds.Contains(spot) && Fits(kind, spot) && !Structure.AnyNear(spot, 4f) && FarFromPlayers(spot, 18f)) return true;
            }
            spot = default;
            return false;
        }

        /// <summary>Đàn sói nào đang rảnh và không ai nhìn thấy thì dùng lại, đỡ phải thả thêm.</summary>
        static Pack IdlePack(Animal kind)
        {
            foreach (var animal in Animal.All)
            {
                if (animal.Data != kind.Data || animal.Dead || animal.Brain.IsHunting) continue;
                var pack = animal.Brain.Pack;
                if (pack.Members.TrueForAll(member => !member.IsHunting && FarFromPlayers(member.transform.position, UnseenDistance + 3f))) return pack;
            }
            return null;
        }

        void Howl(Vector2 center)
        {
            foreach (var player in GamePlayer.All)
            {
                if (Vector2.Distance(player.transform.position, center) > 30f) continue;
                nextHunt[player] = Time.time + huntPauseSeconds;
                player.Inventory.Say("Có tiếng sói tru gần đây! Tìm chỗ có lửa.", Sfx.Howl);
            }
        }

        /// <summary>Trời sáng thì những đàn thả thêm trong đêm lặng lẽ rút đi khi không ai nhìn thấy.</summary>
        void DismissExtras(Animal kind)
        {
            var packs = new HashSet<Pack>();
            foreach (var animal in Animal.All)
                if (animal.Data == kind.Data && !animal.Dead) packs.Add(animal.Brain.Pack);
            foreach (var entry in waiting)
                if (entry.kind == kind) packs.Add(new Pack());

            int extra = packs.Count - kind.Data.amount;
            foreach (var pack in packs)
            {
                if (extra <= 0) return;
                if (pack.Members.Count == 0 || !pack.Members.TrueForAll(m => FarFromPlayers(m.transform.position, UnseenDistance + 3f))) continue;
                foreach (var member in pack.Members.ToArray()) member.GetComponent<Animal>().Vanish();
                extra--;
            }
        }
    }
}
