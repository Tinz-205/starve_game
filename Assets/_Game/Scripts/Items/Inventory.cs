using System;

namespace LucDiaMoi.Items
{
    /// <summary>
    /// Các ô đồ. Túi của người chơi có 8 ô nhanh, 8 ô chứa, 8 ô của balo, rồi tới ô quần áo và ô balo đang đeo. Rương chỉ có ô chứa.
    /// Lớp này chỉ giữ dữ liệu, không biết gì về giao diện.
    /// Giao diện lắng nghe sự kiện <see cref="Changed"/> để tự vẽ lại.
    /// </summary>
    public sealed class Inventory
    {
        public const int QuickSlots = 8;
        public const int StorageSlots = 8;
        /// <summary>Tám ô này chỉ dùng được khi đang đeo balo.</summary>
        public const int PackSlots = 8;
        /// <summary>Ô quần áo và ô balo nằm cuối cùng. Đồ hái được không tự chui vào đây.</summary>
        public const int WornSlot = QuickSlots + StorageSlots + PackSlots;
        public const int BackSlot = WornSlot + 1;

        public struct Slot
        {
            public ItemData Item;
            public int Count;
            public bool IsEmpty => Item == null;
        }

        readonly Slot[] slots;
        readonly bool carried; // túi trên người thì có ô quần áo và ô balo, rương thì không

        public event Action Changed;

        /// <summary>Túi của người chơi.</summary>
        public Inventory() : this(BackSlot + 1, true) { }
        /// <summary>Rương có chừng này ô.</summary>
        public Inventory(int size) : this(size, false) { }

        Inventory(int size, bool onPerson)
        {
            slots = new Slot[size];
            carried = onPerson;
        }

        /// <summary>Số ô thường đang dùng được, tính từ ô đầu tiên.</summary>
        int Room => carried ? QuickSlots + StorageSlots + ExtraSlots : slots.Length;

        /// <summary>Balo đang đeo cho thêm bao nhiêu ô.</summary>
        public int ExtraSlots => carried && !slots[BackSlot].IsEmpty ? slots[BackSlot].Item.extraSlots : 0;

        /// <summary>Balo còn đồ bên trong thì chưa tháo ra được.</summary>
        public bool PackInUse
        {
            get
            {
                for (int i = QuickSlots + StorageSlots; i < Room; i++)
                    if (!slots[i].IsEmpty) return true;
                return false;
            }
        }

        public int Size => slots.Length;
        public Slot this[int index] => slots[index];

        /// <summary>Đặt thẳng nội dung một ô, dùng khi nhận túi đồ từ máy chủ.</summary>
        public void Set(int index, ItemData item, int count)
        {
            slots[index] = item == null ? default : new Slot { Item = item, Count = count };
            Changed?.Invoke();
        }

        /// <summary>Thêm đồ vào túi. Trả về số lượng không còn chỗ chứa.</summary>
        public int Add(ItemData item, int count)
        {
            int left = Put(item, count);
            if (left != count) Changed?.Invoke();
            return left;
        }

        int Put(ItemData item, int count)
        {
            // Dồn vào ô đang có cùng món trước, rồi mới dùng ô trống.
            int room = Room;
            for (int i = 0; i < room && count > 0; i++)
                if (slots[i].Item == item) count -= Fill(i, item, count);
            for (int i = 0; i < room && count > 0; i++)
                if (slots[i].IsEmpty) count -= Fill(i, item, count);
            return count;
        }

        int Fill(int index, ItemData item, int count)
        {
            int moved = Math.Min(count, item.maxStack - slots[index].Count);
            if (moved <= 0) return 0;
            slots[index] = new Slot { Item = item, Count = slots[index].Count + moved };
            return moved;
        }

        /// <summary>Còn chỗ cho ít nhất một món này.</summary>
        public bool HasRoomFor(ItemData item)
        {
            for (int i = 0; i < Room; i++)
                if (slots[i].IsEmpty || (slots[i].Item == item && slots[i].Count < item.maxStack)) return true;
            return false;
        }

        public int CountOf(ItemData item)
        {
            int total = 0, room = Room;
            for (int i = 0; i < room; i++)
                if (slots[i].Item == item) total += slots[i].Count;
            return total;
        }

        /// <summary>Lấy đồ ra khỏi túi. Không đủ thì không lấy gì và trả về false.</summary>
        public bool Remove(ItemData item, int count)
        {
            if (CountOf(item) < count) return false;
            Pull(item, count);
            Changed?.Invoke();
            return true;
        }

        void Pull(ItemData item, int count)
        {
            for (int i = Room - 1; i >= 0 && count > 0; i--)
            {
                if (slots[i].Item != item) continue;
                int taken = Math.Min(count, slots[i].Count);
                count -= taken;
                Take(i, taken);
            }
        }

        /// <summary>Lấy đồ từ đúng một ô, dùng khi ăn hoặc đặt món đang cầm.</summary>
        public void RemoveAt(int index, int count)
        {
            Take(index, count);
            Changed?.Invoke();
        }

        void Take(int index, int count)
        {
            slots[index].Count -= count;
            if (slots[index].Count <= 0) slots[index] = default;
        }

        /// <summary>Kéo ô này thả sang ô kia trong cùng một túi.</summary>
        public void Move(int from, int to) => Move(this, from, this, to);

        /// <summary>Kéo từ túi này sang rương kia hoặc ngược lại: cùng món thì dồn lại, khác món thì đổi chỗ.</summary>
        public static void Move(Inventory source, int from, Inventory target, int to)
        {
            if (source == target && from == to) return;
            var moving = source.slots[from];
            var other = target.slots[to];
            if (moving.IsEmpty || !target.Accepts(to, moving.Item) || (!other.IsEmpty && !source.Accepts(from, other.Item))) return;
            if (source.IsLocked(from) || target.IsLocked(to)) return;

            if (moving.Item == other.Item) source.Take(from, target.Fill(to, moving.Item, moving.Count));
            else
            {
                source.slots[from] = other;
                target.slots[to] = moving;
            }
            source.Changed?.Invoke();
            if (target != source) target.Changed?.Invoke();
        }

        /// <summary>Dồn cả ô này vào chỗ trống bất kỳ của bên kia. Hết chỗ thì phần dư nằm lại.</summary>
        public static void Send(Inventory source, int from, Inventory target)
        {
            var moving = source.slots[from];
            if (moving.IsEmpty || source.IsLocked(from)) return;
            int left = target.Add(moving.Item, moving.Count);
            if (left < moving.Count) source.RemoveAt(from, moving.Count - left);
        }

        /// <summary>Ô quần áo chỉ nhận quần áo, ô balo chỉ nhận balo.</summary>
        bool Accepts(int index, ItemData item)
        {
            if (index < Room) return true;
            if (!carried || item.kind != ItemKind.Wearable) return false;
            return index == (item.extraSlots > 0 ? BackSlot : WornSlot);
        }

        bool IsLocked(int index) => carried && index == BackSlot && PackInUse;

        public bool IsEmpty
        {
            get
            {
                foreach (var slot in slots)
                    if (!slot.IsEmpty) return false;
                return true;
            }
        }

        public void Clear()
        {
            Array.Clear(slots, 0, slots.Length);
            Changed?.Invoke();
        }

        /// <summary>Đủ nguyên liệu để làm chừng này lần.</summary>
        public bool CanCraft(RecipeData recipe, int times = 1)
        {
            foreach (var need in recipe.ingredients)
                if (CountOf(need.item) < need.count * times) return false;
            return true;
        }

        /// <summary>Lấy nguyên liệu ra rồi thì có chỗ cho món làm được không. Chỉ thử, túi không đổi.</summary>
        public bool HasRoomAfter(RecipeData recipe)
        {
            var backup = (Slot[])slots.Clone();
            bool fits = Swap(recipe);
            backup.CopyTo(slots, 0);
            return fits;
        }

        /// <summary>Chế một món. Túi đầy thì giữ nguyên nguyên liệu và trả về false.</summary>
        public bool Craft(RecipeData recipe)
        {
            if (!CanCraft(recipe) || !HasRoomAfter(recipe)) return false;
            Swap(recipe);
            Changed?.Invoke();
            return true;
        }

        /// <summary>Đổi nguyên liệu lấy món làm được. Trả về false nếu không đủ chỗ.</summary>
        bool Swap(RecipeData recipe)
        {
            foreach (var need in recipe.ingredients) Pull(need.item, need.count);
            return Put(recipe.result, recipe.resultCount) == 0;
        }
    }
}
