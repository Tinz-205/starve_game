using System;
using LucDiaMoi.Audio;
using LucDiaMoi.Items;
using LucDiaMoi.Network;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace LucDiaMoi.Player
{
    /// <summary>
    /// Túi đồ của người chơi, ô đang chọn và điểm.
    /// Bản thật nằm ở máy chủ. Máy của người chơi nhận một bản sao, muốn đổi gì thì gửi yêu cầu lên.
    /// </summary>
    public sealed class PlayerInventory : NetworkBehaviour
    {
        [SerializeField] GameData data;
        [SerializeField] PlayerStats stats;

        // Ô đang chọn do chính người chơi quyết định, nên cho họ quyền ghi để đổi đồ không bị trễ.
        readonly NetworkVariable<byte> selected = new NetworkVariable<byte>(0, writePerm: NetworkVariableWritePermission.Owner);
        readonly NetworkVariable<byte> heldId = new NetworkVariable<byte>();
        readonly NetworkVariable<byte> wornId = new NetworkVariable<byte>();
        readonly NetworkVariable<int> score = new NetworkVariable<int>();
        NetworkList<ItemStack> slots;

        public Inventory Bag { get; } = new Inventory();
        public GameData Data => data;
        public int Selected => selected.Value;
        public int Score => score.Value;
        /// <summary>Món đang cầm. Với nhân vật của người khác thì chỉ biết món này, không biết túi họ có gì.</summary>
        public ItemData Held => IsOwner || IsServer ? Bag[Selected].Item : data.Item(heldId.Value);

        /// <summary>Món đang mặc trên người. Ai cũng nhìn thấy.</summary>
        public ItemData Worn => IsOwner || IsServer ? Bag[Inventory.WornSlot].Item : data.Item(wornId.Value);

        public event Action SelectionChanged;
        /// <summary>Có thông báo ngắn cho người chơi.</summary>
        public event Action<string> Message;

        void Awake() => slots = new NetworkList<ItemStack>(null, NetworkVariableReadPermission.Owner);

        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                for (int i = 0; i < Bag.Size; i++) slots.Add(default);
                Bag.Changed += Publish;
            }
            else if (IsOwner)
            {
                for (int i = 0; i < slots.Count; i++) CopySlot(i);
                slots.OnListChanged += OnSlotChanged;
            }
        }

        public override void OnNetworkDespawn()
        {
            Bag.Changed -= Publish;
            slots.OnListChanged -= OnSlotChanged;
        }

        void Publish()
        {
            for (int i = 0; i < Bag.Size; i++)
                slots[i] = new ItemStack { Item = (byte)data.IdOf(Bag[i].Item), Count = (ushort)Bag[i].Count };
        }

        void OnSlotChanged(NetworkListEvent<ItemStack> change) => CopySlot(change.Index);
        void CopySlot(int index) => Bag.Set(index, data.Item(slots[index].Item), slots[index].Count);

        void Update()
        {
            if (!IsSpawned) return;
            if (IsServer)
            {
                stats.HeldWarmth = Held != null ? Held.warmthPerSecond : 0;
                heldId.Value = (byte)data.IdOf(Held);
                stats.ColdProtection = Worn != null ? Worn.coldProtection : 0;
                stats.BreathSaving = Worn != null ? Worn.breathSaving : 0;
                stats.SunProtection = Worn != null ? Worn.sunProtection : 0;
                stats.HeatProtection = Worn != null ? Worn.heatProtection : 0;
                wornId.Value = (byte)data.IdOf(Worn);
            }
            if (IsOwner && stats.Alive) ReadKeys();
        }

        void ReadKeys()
        {
            var keyboard = GameKeys.Board;
            if (keyboard != null)
                for (int i = 0; i < Inventory.QuickSlots; i++)
                    if (keyboard[Key.Digit1 + i].wasPressedThisFrame)
                    {
                        // Bấm lại đúng ô đang cầm thì dùng luôn: ăn, băng bó hoặc mặc.
                        if (i == Selected) UseHeldRpc();
                        else Select(i);
                    }

            float wheel = Mouse.current != null ? Mouse.current.scroll.ReadValue().y : 0;
            bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(); // đang cuộn danh sách chế đồ
            if (wheel != 0 && !overUI) Select((Selected + (wheel < 0 ? 1 : Inventory.QuickSlots - 1)) % Inventory.QuickSlots);
        }

        // ------------------------------------------------- người chơi gọi trên máy mình

        public void Select(int index)
        {
            selected.Value = (byte)index;
            SelectionChanged?.Invoke();
        }

        public void Move(int from, int to) => MoveRpc((byte)from, (byte)to);

        // ------------------------------------------------- yêu cầu gửi lên máy chủ

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void UseHeldRpc() => UseHeld();

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void MoveRpc(byte from, byte to)
        {
            if (!stats.Alive || from >= Bag.Size || to >= Bag.Size) return;
            if (from == Inventory.BackSlot && Bag.PackInUse) Say("Lấy hết đồ trong balo ra đã", Sfx.Fail);
            else Bag.Move(from, to);
        }

        // ------------------------------------------------- chỉ máy chủ gọi

        /// <summary>Dùng món đang cầm lên chính mình: ăn, băng bó, hoặc mặc vào.</summary>
        public void UseHeld()
        {
            var item = Held;
            if (!stats.Alive || item == null) return;
            switch (item.kind)
            {
                case ItemKind.Food:
                    if (item.leftover != null) Bag.Set(Selected, item.leftover, 1);
                    else Bag.RemoveAt(Selected, 1);
                    if (item.food > 0) Say($"Đã ăn {item.displayName.ToLower()}", Sfx.Eat);
                    else Say($"+{item.water} Nước", Sfx.Drink);
                    stats.Consume(item.food, item.water, item.health);
                    break;
                case ItemKind.Medicine:
                    if (stats.Health >= PlayerStats.Max && stats.Ailment != Ailment.Poisoned)
                    {
                        Say("Bạn đang khỏe, chưa cần băng", Sfx.Fail);
                        break;
                    }
                    Bag.RemoveAt(Selected, 1);
                    Say("Đã băng vết thương, máu sẽ hồi dần", Sfx.Equip);
                    stats.Bandage(item.healOverTime);
                    break;
                case ItemKind.Wearable:
                    if (item.extraSlots > 0 && Bag.PackInUse) Say("Bạn đang đeo balo rồi", Sfx.Fail);
                    else if (item.extraSlots > 0)
                    {
                        Bag.Move(Selected, Inventory.BackSlot);
                        Say($"Đã đeo {item.displayName.ToLower()}, có thêm {item.extraSlots} ô chứa", Sfx.Equip);
                    }
                    else
                    {
                        Bag.Move(Selected, Inventory.WornSlot);
                        Say($"Đã mặc {item.displayName.ToLower()}", Sfx.Equip);
                    }
                    break;
            }
        }

        /// <summary>Nhận đồ hái được. Túi đầy thì báo cho người chơi biết.</summary>
        public void Receive(ItemData item, int count, Sfx sound = Sfx.None)
        {
            int left = Bag.Add(item, count);
            if (left < count) Say($"+{count - left} {item.displayName}", sound);
            if (left > 0) Say("Túi đầy rồi", Sfx.Fail);
        }

        public void AddScore(int points) => score.Value += points;

        /// <summary>Hiện một dòng thông báo trên màn hình của đúng người chơi này, kèm một tiếng động nếu cần.</summary>
        public void Say(string text, Sfx sound = Sfx.None) => SayRpc(text, sound);

        [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
        void SayRpc(string text, Sfx sound)
        {
            Message?.Invoke(text);
            GameAudio.Play(sound);
        }

        /// <summary>Chết là chơi lại như người mới: mất đồ, mất điểm.</summary>
        public void ResetAll()
        {
            Bag.Clear();
            score.Value = 0;
        }
    }
}
