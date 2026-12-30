using System;
using LucDiaMoi.Audio;
using LucDiaMoi.Building;
using LucDiaMoi.Items;
using Unity.Netcode;
using UnityEngine;

namespace LucDiaMoi.Player
{
    /// <summary>
    /// Chiếc rương mà người chơi đang mở, và việc chuyển đồ giữa rương với túi.
    /// Mở hay đóng chỉ là chuyện của máy mình. Chuyển đồ thì máy chủ làm, sau khi xét người này có được đụng vào rương không.
    /// </summary>
    public sealed class PlayerChest : NetworkBehaviour
    {
        [SerializeField] GamePlayer player;

        /// <summary>Rương đang mở trên máy này, không mở gì thì là null.</summary>
        public Chest Current { get; private set; }
        public event Action Changed;

        public void Open(Chest chest)
        {
            if (Current == chest) return;
            Current = chest;
            GameAudio.Play(chest != null ? Sfx.ChestOpen : Sfx.ChestClose);
            Changed?.Invoke();
        }

        public void Close() => Open(null);

        void Update()
        {
            // So với null thật: rương vừa bị phá thì Unity coi là null, nhưng giao diện vẫn cần biết để đóng lại.
            if (!IsOwner || Current is null) return;
            if (Current == null || !Current.IsSpawned || !player.Stats.Alive || !Current.InReachOf(player)) Close();
        }

        public void Move(bool fromChest, int from, bool toChest, int to)
        {
            if (Current != null) MoveRpc(Current, fromChest, (byte)from, toChest, (byte)to);
        }

        /// <summary>Chuyển nhanh cả ô sang bên kia.</summary>
        public void Send(bool fromChest, int from)
        {
            if (Current != null) SendRpc(Current, fromChest, (byte)from);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void MoveRpc(NetworkBehaviourReference target, bool fromChest, byte from, bool toChest, byte to)
        {
            if (!MayUse(target, out var chest)) return;
            var source = fromChest ? chest.Content : player.Inventory.Bag;
            var goal = toChest ? chest.Content : player.Inventory.Bag;
            if (from < source.Size && to < goal.Size) Inventory.Move(source, from, goal, to);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void SendRpc(NetworkBehaviourReference target, bool fromChest, byte from)
        {
            if (!MayUse(target, out var chest)) return;
            var source = fromChest ? chest.Content : player.Inventory.Bag;
            if (from < source.Size) Inventory.Send(source, from, fromChest ? player.Inventory.Bag : chest.Content);
        }

        bool MayUse(NetworkBehaviourReference target, out Chest chest) =>
            target.TryGet(out chest, NetworkManager) && player.Stats.Alive && chest.Structure.UsableBy(player) && chest.InReachOf(player);
    }
}
