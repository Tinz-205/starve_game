using UnityEngine;

namespace LucDiaMoi.Items
{
    public enum ItemKind { Material, Food, Tool, Placeable, Medicine, Wearable }
    public enum ToolType { None, Axe, Pickaxe }

    /// <summary>
    /// Thông tin của một món đồ. Mỗi món là một file trong _Game/Data/Items.
    /// Thêm món mới: chuột phải trong cửa sổ Project > Create > Lục địa mới > Vật phẩm.
    /// </summary>
    [CreateAssetMenu(menuName = "Lục địa mới/Vật phẩm", fileName = "VatPhamMoi")]
    public sealed class ItemData : ScriptableObject
    {
        public string displayName;
        public Sprite icon;
        public ItemKind kind;
        [Tooltip("Số lượng tối đa trong một ô. Công cụ để 1.")]
        [Min(1)] public int maxStack = 99;

        [Header("Khi ăn")]
        public int food;
        public int water;
        [Tooltip("Số âm là mất máu.")]
        public int health;
        [Tooltip("Nướng trên lửa trại thì thành món này. Để trống nếu không nướng được.")]
        public ItemData cooked;
        [Tooltip("Dùng xong thì còn lại món này, ví dụ bình nước vơi đi một nấc. Để trống nếu dùng là hết.")]
        public ItemData leftover;
        [Tooltip("Cầm món này bấm vào nước thì thành món này. Dùng cho bình nước.")]
        public ItemData refilled;

        [Header("Khi băng bó")]
        [Tooltip("Tổng số máu hồi dần, 2 điểm mỗi giây.")]
        public int healOverTime;

        [Header("Khi mặc")]
        [Tooltip("Bớt bao nhiêu phần sát thương. 0,1 là bớt 10%.")]
        [Range(0, 1)] public float armor;
        [Tooltip("Chặn được bao nhiêu phần cái lạnh. 0,8 là chỉ còn lạnh bằng một phần năm.")]
        [Range(0, 1)] public float coldProtection;
        [Tooltip("Chặn được bao nhiêu phần cái nắng ở sa mạc. Mũ rộng vành là 0,867, chỉ còn nóng 0,2 điểm mỗi giây.")]
        [Range(0, 1)] public float sunProtection;
        [Tooltip("Chặn được bao nhiêu phần cái nóng ở mọi nơi, kể cả vùng dung nham.")]
        [Range(0, 1)] public float heatProtection;
        [Tooltip("Balo: đeo vào thì có thêm chừng này ô chứa. Món có số lớn hơn 0 thì đeo ở ô balo, không phải ô quần áo.")]
        [Range(0, 8)] public int extraSlots;
        [Tooltip("Lặn được lâu hơn. 0,5 là hơi thở giảm chậm một nửa.")]
        [Range(0, 1)] public float breathSaving;
        [Tooltip("Hình nhân vật khi mặc món này.")]
        public OutfitData outfit;

        [Header("Khi cầm trên tay")]
        public ToolType tool;
        [Tooltip("Bậc của công cụ: 1 đá, 2 sắt, 3 vàng, 4 băng lam, 5 lam thạch. Bậc cao đào được thứ cứng hơn và nhanh hơn.")]
        [Range(1, 5)] public int toolTier = 1;
        public int damage = 4;
        [Tooltip("Đánh trúng thì mục tiêu đi chậm bằng một nửa trong chừng này giây.")]
        public float slowSeconds;
        [Tooltip("Bán kính soi sáng, tính theo ô. 0 là không phát sáng.")]
        public float lightRadius;
        [Tooltip("Số điểm Nhiệt cộng thêm mỗi giây khi cầm.")]
        public float warmthPerSecond;

        [Header("Khi đặt xuống hoặc đốt")]
        public GameObject placedPrefab;
        [Tooltip("Bật thì công trình chiếm trọn một ô đất và nối liền với ô bên cạnh, ví dụ tường. Tắt thì dùng bán kính bên dưới.")]
        public bool onGrid;
        [Tooltip("Bật thì thả xuống nước thay vì đặt trên đất, ví dụ thuyền.")]
        public bool onWater;
        [Tooltip("Cần khoảng trống bán kính chừng này ô để đặt.")]
        public float placeRadius = .55f;
        [Tooltip("Cho vào lửa trại thì cháy thêm bao nhiêu giây.")]
        public float fuelSeconds;
    }
}
