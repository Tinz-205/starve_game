using System;
using LucDiaMoi.Audio;
using LucDiaMoi.World;
using Unity.Netcode;
using UnityEngine;

namespace LucDiaMoi.Player
{
    /// <summary>Khi chết: đồ rơi thành một chiếc túi, điểm về 0, rồi hồi sinh ở túi ngủ của mình, chưa có thì ở một chỗ khác trong rừng.</summary>
    public sealed class PlayerDeath : NetworkBehaviour
    {
        [SerializeField] PlayerStats stats;
        [SerializeField] PlayerInventory inventory;
        [SerializeField] PlayerMovement movement;
        [SerializeField] Collider2D feet;
        [SerializeField] GameObject visual;
        [SerializeField] LootBag bagPrefab;

        float bornAt;

        /// <summary>Báo cho giao diện của người vừa chết: lý do, số giây đã sống, số điểm.</summary>
        public event Action<string, float, int> Died;
        public event Action Respawned;

        public override void OnNetworkSpawn()
        {
            bornAt = Time.time;
            stats.AliveChanged += OnAliveChanged;
            if (IsServer) stats.Died += OnDied;
            if (!stats.Alive) Show(false); // người vào sau có thể gặp ai đó đang chết
        }

        public override void OnNetworkDespawn()
        {
            stats.AliveChanged -= OnAliveChanged;
            stats.Died -= OnDied;
        }

        void OnAliveChanged(bool alive)
        {
            Show(alive);
            if (!alive) GameAudio.Play(Sfx.Die, transform.position);
        }

        void Show(bool alive)
        {
            visual.SetActive(alive);
            feet.enabled = alive;
            movement.Frozen = !alive;
        }

        // Chạy ở máy chủ.
        void OnDied()
        {
            int score = inventory.Score;
            if (!inventory.Bag.IsEmpty)
            {
                var bag = Instantiate(bagPrefab, transform.position, Quaternion.identity);
                bag.NetworkObject.Spawn();
                bag.Fill(inventory.Bag);
            }
            inventory.ResetAll();
            DiedRpc(stats.LastHarm, Time.time - bornAt, score);
        }

        [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
        void DiedRpc(string reason, float seconds, int score) => Died?.Invoke(reason, seconds, score);

        /// <summary>Người chơi bấm "Chơi lại".</summary>
        public void Respawn() => RespawnRpc();

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void RespawnRpc()
        {
            if (stats.Alive) return;
            stats.ResetAll();
            bornAt = Time.time;
            var bed = SleepingBag.Of(OwnerClientId);
            RespawnedRpc(bed != null ? bed.WakeUpPoint : ForestBuilder.Current.RandomSpawnPoint());
        }

        [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
        void RespawnedRpc(Vector2 position)
        {
            movement.TeleportTo(position);
            Respawned?.Invoke();
        }
    }
}
