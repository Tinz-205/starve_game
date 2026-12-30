using System.Collections.Generic;
using LucDiaMoi.Items;
using LucDiaMoi.Network;
using Unity.Netcode;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace LucDiaMoi.World
{
    /// <summary>
    /// Đồ nằm trên đất, một lúc sau thì biến mất. Có hai loại:
    /// chiếc túi rơi ra khi người chơi chết hoặc rương bị phá, đồ bên trong chỉ máy chủ biết;
    /// và đống đồ do người chơi bỏ xuống, chỉ có một món nên ai cũng thấy đúng hình món đó.
    /// </summary>
    [NoAutoStaticsCleanup] // lớp này tự dọn biến static khi bị tắt hoặc bị hủy
    public sealed class LootBag : NetworkBehaviour
    {
        static readonly List<LootBag> all = new List<LootBag>();

        [SerializeField] GameData data;
        [SerializeField] SpriteRenderer picture;
        [SerializeField] float lifeSeconds = 300f;

        readonly List<Inventory.Slot> content = new List<Inventory.Slot>();

        /// <summary>Món trong đống đồ bỏ xuống. Chiếc túi thì để trống.</summary>
        readonly NetworkVariable<ItemStack> pile = new NetworkVariable<ItemStack>();

        /// <summary>null nếu đây là chiếc túi.</summary>
        public ItemData PileItem => data.Item(pile.Value.Item);
        public int PileCount => pile.Value.Count;

        public override void OnNetworkSpawn()
        {
            pile.OnValueChanged += OnPileChanged;
            ShowPicture();
        }

        public override void OnNetworkDespawn() => pile.OnValueChanged -= OnPileChanged;

        void OnPileChanged(ItemStack before, ItemStack now) => ShowPicture();

        void ShowPicture()
        {
            if (PileItem != null) picture.sprite = PileItem.icon;
        }

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        /// <summary>Chỉ máy chủ gọi, sau khi túi đã lên mạng.</summary>
        public void Fill(Inventory from)
        {
            for (int i = 0; i < from.Size; i++)
                if (!from[i].IsEmpty) content.Add(from[i]);
            Invoke(nameof(Vanish), lifeSeconds);
        }

        /// <summary>Chỉ máy chủ gọi. Bỏ thêm đồ vào đống, và tính lại giờ biến mất.</summary>
        public void AddToPile(ItemData item, int count)
        {
            int total = PileCount + count;
            content.Clear();
            content.Add(new Inventory.Slot { Item = item, Count = total });
            pile.Value = new ItemStack { Item = (byte)data.IdOf(item), Count = (ushort)total };
            CancelInvoke(nameof(Vanish));
            Invoke(nameof(Vanish), lifeSeconds);
        }

        /// <summary>Chỉ máy chủ gọi. Chuyển đồ vào túi người nhặt, còn dư thì nằm lại. Trả về số món đã lấy được.</summary>
        public int TakeAll(Inventory to)
        {
            int taken = 0;
            for (int i = 0; i < content.Count; i++)
            {
                var slot = content[i];
                int left = to.Add(slot.Item, slot.Count);
                taken += slot.Count - left;
                slot.Count = left;
                content[i] = slot;
            }
            content.RemoveAll(slot => slot.Count == 0);
            if (content.Count == 0) Vanish();
            else if (PileItem != null) pile.Value = new ItemStack { Item = pile.Value.Item, Count = (ushort)content[0].Count };
            return taken;
        }

        void Vanish() => NetworkObject.Despawn();

        /// <summary>
        /// Thứ gần nhất trong tầm với. Đống đồ mà túi người nhặt không còn chỗ chứa thì xếp sau cùng,
        /// để nó không che mất thứ khác nhặt được.
        /// </summary>
        public static LootBag Near(Vector2 position, float radius, Inventory taker)
        {
            LootBag best = null;
            float bestDistance = float.MaxValue;
            foreach (var bag in all)
            {
                float distance = Vector2.Distance(position, bag.transform.position);
                if (!bag.IsSpawned || distance > radius) continue;
                if (!bag.FitsIn(taker)) distance += 100f;
                if (distance >= bestDistance) continue;
                bestDistance = distance;
                best = bag;
            }
            return best;
        }

        /// <summary>Túi của người này còn chỗ cho ít nhất một món. Chiếc túi thì chưa mở ra nên chưa biết, coi như còn.</summary>
        public bool FitsIn(Inventory taker) => PileItem == null || taker.HasRoomFor(PileItem);

        /// <summary>Đống đồ cùng loại nằm gần một điểm.</summary>
        public static LootBag PileOf(ItemData item, Vector2 position, float radius)
        {
            foreach (var bag in all)
                if (bag.IsSpawned && bag.PileItem == item && bag.PileCount < 9999 && Vector2.Distance(position, bag.transform.position) <= radius) return bag;
            return null;
        }
    }
}
