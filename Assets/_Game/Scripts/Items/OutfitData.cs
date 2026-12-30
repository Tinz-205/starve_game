using UnityEngine;

namespace LucDiaMoi.Items
{
    /// <summary>
    /// Trọn bộ hình của nhân vật khi mặc một bộ đồ. Quần áo mới chỉ cần thêm một file loại này trong _Game/Data/Outfits.
    /// </summary>
    [CreateAssetMenu(menuName = "Lục địa mới/Bộ đồ mặc", fileName = "BoDoMoi")]
    public sealed class OutfitData : ScriptableObject
    {
        [Header("Đứng yên: 2 khung, đi: 4 khung")]
        public Sprite[] idleDown;
        public Sprite[] idleUp;
        public Sprite[] idleSide;
        public Sprite[] walkDown;
        public Sprite[] walkUp;
        public Sprite[] walkSide;

        [Header("Khi người chơi đổi dáng vẻ")]
        [Tooltip("Bật nếu bộ này vẫn lộ chiếc áo thường ngày, để đổi màu áo theo ý người chơi.")]
        public bool showsShirt;
        [Tooltip("Bật nếu bộ này che đỉnh đầu, để kiểu tóc không vẽ đè lên mũ.")]
        public bool coversHead;
    }
}
