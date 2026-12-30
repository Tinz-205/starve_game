using System.Collections.Generic;
using Unity.Netcode;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace LucDiaMoi.World
{
    /// <summary>Túi ngủ: chết thì tỉnh dậy ở đây. Mỗi người chỉ có một cái, đặt cái mới thì cái cũ biến mất.</summary>
    [NoAutoStaticsCleanup] // lớp này tự dọn biến static khi bị tắt hoặc bị hủy
    public sealed class SleepingBag : NetworkBehaviour
    {
        static readonly List<SleepingBag> all = new List<SleepingBag>();

        // Chỉ máy chủ cần biết túi này của ai.
        ulong ownerId;
        bool claimed;

        public Vector2 WakeUpPoint => (Vector2)transform.position + Vector2.down * .6f;

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        public override void OnNetworkSpawn()
        {
            if (IsServer) NetworkManager.OnClientDisconnectCallback += OnPlayerLeft;
        }

        public override void OnNetworkDespawn() => NetworkManager.OnClientDisconnectCallback -= OnPlayerLeft;

        /// <summary>Chỉ máy chủ gọi, ngay sau khi đặt.</summary>
        public void Claim(ulong clientId)
        {
            var old = Of(clientId);
            ownerId = clientId;
            claimed = true;
            if (old != null) old.NetworkObject.Despawn();
        }

        void OnPlayerLeft(ulong clientId)
        {
            if (claimed && clientId == ownerId) NetworkObject.Despawn();
        }

        public static SleepingBag Of(ulong clientId)
        {
            foreach (var bag in all)
                if (bag.claimed && bag.ownerId == clientId) return bag;
            return null;
        }
    }
}
