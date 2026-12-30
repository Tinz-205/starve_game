using System;
using UnityEngine;

namespace LucDiaMoi.Items
{
    /// <summary>
    /// Danh mục mọi món đồ và công thức. Khi gửi qua mạng, mỗi món chỉ là một con số:
    /// vị trí của nó trong danh mục này, vì vậy mọi máy phải có danh mục giống nhau.
    /// </summary>
    [CreateAssetMenu(menuName = "Lục địa mới/Danh mục", fileName = "DanhMuc")]
    public sealed class GameData : ScriptableObject
    {
        public ItemData[] items;
        public RecipeData[] recipes;

        /// <summary>0 nghĩa là không có gì.</summary>
        public int IdOf(ItemData item) => item == null ? 0 : Array.IndexOf(items, item) + 1;
        public ItemData Item(int id) => id > 0 && id <= items.Length ? items[id - 1] : null;
    }
}
