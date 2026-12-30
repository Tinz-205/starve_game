using System.Collections.Generic;
using LucDiaMoi.Items;
using LucDiaMoi.Network;
using LucDiaMoi.Player;
using LucDiaMoi.World;
using Unity.Netcode;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace LucDiaMoi.Building
{
    /// <summary>
    /// Rương 24 ô. Chủ nhà và đồng đội mở bằng E. Người lạ phải phá, lúc đó đồ bên trong rơi ra thành một chiếc túi.
    /// Bản thật của đồ trong rương nằm ở máy chủ, các máy ở gần nhận bản sao để vẽ.
    /// </summary>
    [NoAutoStaticsCleanup] // lớp này tự dọn biến static khi bị tắt hoặc bị hủy
    public sealed class Chest : NetworkBehaviour
    {
        public const int Slots = 24;
        /// <summary>Đứng xa hơn chừng này ô thì rương tự đóng.</summary>
        public const float Reach = 2.6f;

        static readonly List<Chest> all = new List<Chest>();

        [SerializeField] Structure structure;
        [SerializeField] GameData data;
        [SerializeField] LootBag bagPrefab;

        NetworkList<ItemStack> slots;

        public static IReadOnlyList<Chest> All => all;
        public Structure Structure => structure;
        public Inventory Content { get; } = new Inventory(Slots);

        void Awake() => slots = new NetworkList<ItemStack>();
        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                for (int i = 0; i < Slots; i++) slots.Add(default);
                Content.Changed += Publish;
                structure.Collapsing += Spill;
            }
            else
            {
                for (int i = 0; i < slots.Count; i++) CopySlot(i);
                slots.OnListChanged += OnSlotChanged;
            }
        }

        public override void OnNetworkDespawn()
        {
            Content.Changed -= Publish;
            structure.Collapsing -= Spill;
            slots.OnListChanged -= OnSlotChanged;
        }

        void Publish()
        {
            for (int i = 0; i < Slots; i++)
            {
                var stack = new ItemStack { Item = (byte)data.IdOf(Content[i].Item), Count = (ushort)Content[i].Count };
                if (!slots[i].Equals(stack)) slots[i] = stack;
            }
        }

        void OnSlotChanged(NetworkListEvent<ItemStack> change) => CopySlot(change.Index);
        void CopySlot(int index) => Content.Set(index, data.Item(slots[index].Item), slots[index].Count);

        /// <summary>Máy chủ thấy người khác trễ một nhịp, nên cho đứng xa hơn nửa ô.</summary>
        public bool InReachOf(GamePlayer player) =>
            Vector2.Distance((Vector2)player.transform.position + Vector2.up * .4f, structure.Center) <= (player.IsOwner ? Reach : Reach + .5f);

        void Spill()
        {
            if (Content.IsEmpty) return;
            var bag = Instantiate(bagPrefab, transform.position, Quaternion.identity);
            bag.NetworkObject.Spawn();
            bag.Fill(Content);
        }
    }
}
