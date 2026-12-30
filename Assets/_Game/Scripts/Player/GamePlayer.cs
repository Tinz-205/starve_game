using System.Collections.Generic;
using LucDiaMoi.Network;
using Unity.Collections;
using Unity.Netcode;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace LucDiaMoi.Player
{
    /// <summary>
    /// Một người chơi trong phòng, gom các phần của nhân vật lại một chỗ.
    /// Giao diện và camera dùng <see cref="Local"/>, tức nhân vật của người ngồi trước máy này.
    /// </summary>
    [NoAutoStaticsCleanup] // lớp này tự dọn biến static khi bị hủy
    public sealed class GamePlayer : NetworkBehaviour
    {
        static readonly List<GamePlayer> all = new List<GamePlayer>();

        [SerializeField] PlayerStats stats;
        [SerializeField] PlayerInventory inventory;
        [SerializeField] PlayerDeath death;
        [SerializeField] PlayerCombat combat;
        [SerializeField] PlayerActions actions;
        [SerializeField] PlayerTeam team;
        [SerializeField] PlayerChest chest;
        [SerializeField] PlayerDiving diving;
        [SerializeField] PlayerBoat boat;
        [SerializeField] PlayerChat chat;
        [SerializeField] PlayerDrop drop;
        [SerializeField] PlayerCrafting crafting;

        readonly NetworkVariable<FixedString64Bytes> displayName = new NetworkVariable<FixedString64Bytes>();
        readonly NetworkVariable<int> look = new NetworkVariable<int>();

        public static GamePlayer Local { get; private set; }
        public static IReadOnlyList<GamePlayer> All => all;

        public PlayerStats Stats => stats;
        public PlayerInventory Inventory => inventory;
        public PlayerDeath Death => death;
        public PlayerCombat Combat => combat;
        public PlayerActions Actions => actions;
        public PlayerTeam Team => team;
        public PlayerChest Chest => chest;
        public PlayerDiving Diving => diving;
        public PlayerBoat Boat => boat;
        public PlayerChat Chat => chat;
        public PlayerDrop Drop => drop;
        public PlayerCrafting Crafting => crafting;
        public string DisplayName => displayName.Value.ToString();
        public CharacterLook Look => CharacterLook.Unpack(look.Value);

        public override void OnNetworkSpawn()
        {
            all.Add(this);
            if (IsOwner) Local = this;
            if (!IsServer) return;
            var session = FindAnyObjectByType<GameSession>();
            displayName.Value = session.NameOf(OwnerClientId);
            look.Value = session.LookOf(OwnerClientId);
            Room.Announce($"{DisplayName} vào phòng");
        }

        public override void OnNetworkDespawn()
        {
            all.Remove(this);
            if (IsServer && !IsOwner) Room.Announce($"{DisplayName} đã rời phòng");
            if (Local == this) Local = null;
        }
    }
}
