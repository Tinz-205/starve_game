using System;
using UnityEngine;

namespace LucDiaMoi.Items
{
    /// <summary>Dáng tay của nhân vật khi chế món này.</summary>
    public enum CraftStyle { Hammer, Sew, Cook }

    /// <summary>Công thức chế đồ. Mỗi công thức là một file trong _Game/Data/Recipes.</summary>
    [CreateAssetMenu(menuName = "Lục địa mới/Công thức", fileName = "CongThucMoi")]
    public sealed class RecipeData : ScriptableObject
    {
        [Serializable]
        public struct Ingredient
        {
            public ItemData item;
            [Min(1)] public int count;
        }

        public ItemData result;
        [Min(1)] public int resultCount = 1;
        public Ingredient[] ingredients;
        [Tooltip("Làm một lần tốn bao nhiêu giây. Để 0 thì lần dựng cảnh sau sẽ điền lại số mặc định.")]
        [Min(0)] public float craftSeconds;
        [Tooltip("Gõ búa, khâu, hay khuấy nồi.")]
        public CraftStyle style;
        [Tooltip("Bật thì phải đứng gần bàn chế tạo mới làm được.")]
        public bool needsBench;
        [Tooltip("Bật thì phải đứng gần lò nung mới làm được.")]
        public bool needsFurnace;
        [Tooltip("Bật thì phải đứng cạnh lửa trại đang cháy.")]
        public bool needsFire;
    }
}
