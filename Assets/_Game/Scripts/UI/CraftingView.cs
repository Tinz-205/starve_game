using System.Collections.Generic;
using System.Linq;
using System.Text;
using LucDiaMoi.Building;
using LucDiaMoi.Items;
using LucDiaMoi.Player;
using LucDiaMoi.World;
using UnityEngine;

namespace LucDiaMoi.UI
{
    /// <summary>Danh sách món chế được, cuộn bằng con lăn chuột. Món làm được ngay tự nhảy lên trên và sáng hơn.</summary>
    public sealed class CraftingView : MonoBehaviour
    {
        [SerializeField] CraftRow rowPrefab;
        [SerializeField] float rowHeight = 74f;

        [Tooltip("Lời nhắc cách dừng, chỉ hiện khi đang chế.")]
        [SerializeField] GameObject stopHint;

        PlayerInventory inventory;
        bool atBench, atFurnace, atFire;
        readonly List<CraftRow> rows = new List<CraftRow>();

        void Awake()
        {
            inventory = GamePlayer.Local.Inventory;
            rowPrefab.gameObject.SetActive(false);
            foreach (var recipe in inventory.Data.recipes)
            {
                var row = Instantiate(rowPrefab, transform);
                row.gameObject.SetActive(true);
                row.Setup(recipe, GamePlayer.Local);
                rows.Add(row);
            }
            ((RectTransform)transform).sizeDelta = new Vector2(0, rowHeight * rows.Count);
        }

        void OnEnable()
        {
            inventory.Bag.Changed += Refresh;
            LookAround();
            Refresh();
        }

        void Update()
        {
            // Bước tới gần hoặc rời bàn chế tạo, lò nung, đống lửa thì danh sách đổi theo.
            if (LookAround()) Refresh();
            if (GamePlayer.Local != null) stopHint.SetActive(GamePlayer.Local.Crafting.IsWorking);
        }

        bool LookAround()
        {
            if (GamePlayer.Local == null) return false;
            Vector2 position = GamePlayer.Local.transform.position;
            bool bench = Workbench.IsNear(position), furnace = Furnace.IsNear(position), fire = Campfire.WarmAt(position);
            bool changed = bench != atBench || furnace != atFurnace || fire != atFire;
            atBench = bench;
            atFurnace = furnace;
            atFire = fire;
            return changed;
        }

        /// <summary>Đang thiếu bàn, thiếu lò hay thiếu lửa. Để trống là đủ.</summary>
        string Missing(RecipeData recipe) =>
            recipe.needsBench && !atBench ? "cần bàn" : recipe.needsFurnace && !atFurnace ? "cần lò" : recipe.needsFire && !atFire ? "cần lửa" : "";

        bool Ready(RecipeData recipe) => inventory.Bag.CanCraft(recipe) && Missing(recipe).Length == 0;

        void OnDisable() => inventory.Bag.Changed -= Refresh;

        void Refresh()
        {
            int place = 0;
            foreach (var row in rows.OrderByDescending(r => Ready(r.Recipe)))
                row.Show(-rowHeight * place++, Ready(row.Recipe), Describe(row.Recipe), Missing(row.Recipe));
        }

        /// <summary>Ví dụ "6 gỗ, 1/4 đá". Đủ rồi hoặc chưa có gì thì chỉ ghi số cần có, cho gọn. Phần còn thiếu có màu đỏ.</summary>
        string Describe(RecipeData recipe)
        {
            var text = new StringBuilder();
            foreach (var need in recipe.ingredients)
            {
                if (text.Length > 0) text.Append(", ");
                int have = Mathf.Min(inventory.Bag.CountOf(need.item), need.count);
                string color = have >= need.count ? "#C9E8A0" : "#FF9A86";
                string amount = need.count == 1 ? "" : have == 0 || have == need.count ? need.count + " " : $"{have}/{need.count} ";
                text.Append($"<color={color}>{amount}{need.item.displayName.ToLower()}</color>");
            }
            return text.ToString();
        }
    }
}
