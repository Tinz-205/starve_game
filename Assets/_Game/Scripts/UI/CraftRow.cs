using System.Globalization;
using LucDiaMoi.Audio;
using LucDiaMoi.Items;
using LucDiaMoi.Player;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LucDiaMoi.UI
{
    /// <summary>Một dòng trong bảng chế đồ. Bấm vào là bắt đầu chế, bấm nữa thì làm thêm một cái, chuột phải để dừng.</summary>
    public sealed class CraftRow : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] Image icon;
        [SerializeField] Text title;
        [SerializeField] Text ingredients;
        [SerializeField] CanvasGroup group;
        [Tooltip("Góc phải: tốn bao lâu. Đang chế thì đếm ngược.")]
        [SerializeField] Text time;
        [Tooltip("Lớp màu dâng từ trái sang phải khi đang chế món này.")]
        [SerializeField] RectTransform fill;

        PlayerInventory inventory;
        PlayerCrafting crafting;
        bool working;

        public RecipeData Recipe { get; private set; }

        public void Setup(RecipeData recipe, GamePlayer owner)
        {
            Recipe = recipe;
            inventory = owner.Inventory;
            crafting = owner.Crafting;
            ShowIdle();
            icon.sprite = recipe.result.icon;
        }

        public void Show(float y, bool ready, string needs, string missing)
        {
            ((RectTransform)transform).anchoredPosition = new Vector2(0, y);
            group.alpha = ready ? 1f : .6f;
            ingredients.text = needs;
            title.text = Recipe.result.displayName + (missing.Length > 0 ? $" <color=#FF9A86>· {missing}</color>" : "");
        }

        void ShowIdle()
        {
            working = false;
            fill.gameObject.SetActive(false);
            time.text = Number(Recipe.craftSeconds, "0.#") + " giây";
        }

        /// <summary>Luôn viết dấu phẩy, vì dấu chấm của phông chữ pixel quá mờ.</summary>
        static string Number(float value, string format) => value.ToString(format, CultureInfo.InvariantCulture).Replace('.', ',');

        void Update()
        {
            if (crafting == null) return; // vừa rời phòng
            if (crafting.Current == Recipe)
            {
                working = true;
                fill.gameObject.SetActive(true);
                fill.anchorMax = new Vector2(crafting.Progress, 1);
                string many = crafting.Count > 1 ? $"x{crafting.Count} · " : "";
                time.text = many + "còn " + Number(Mathf.Max(0, Recipe.craftSeconds - crafting.Elapsed), "0.0");
            }
            else if (working) ShowIdle();
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Right)
            {
                if (crafting.Current == Recipe) crafting.Cancel();
                return;
            }
            GameAudio.Play(Sfx.Click);
            if (inventory.Bag.CanCraft(Recipe)) crafting.Craft(Recipe);
            else GameAudio.Play(Sfx.Fail);
        }
    }
}
