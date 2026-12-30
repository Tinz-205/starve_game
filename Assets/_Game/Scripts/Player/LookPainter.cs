using System.Collections.Generic;
using LucDiaMoi.Items;
using UnityEngine;

namespace LucDiaMoi.Player
{
    /// <summary>
    /// Vẽ lại hình nhân vật theo dáng vẻ đã chọn: đổi màu từng pixel da, tóc, áo và chép thêm kiểu tóc lên đầu.
    /// Mỗi hình chỉ vẽ một lần rồi nhớ lại, nên không tốn sức máy khi đang chơi.
    /// </summary>
    [CreateAssetMenu(menuName = "Lục địa mới/Kiểu tóc", fileName = "KieuToc")]
    public sealed class LookPainter : ScriptableObject
    {
        [Header("Hình tóc, bỏ qua kiểu đầu tiên vì đã có sẵn trong hình gốc")]
        [SerializeField] Texture2D[] hairDown;
        [SerializeField] Texture2D[] hairUp;
        [SerializeField] Texture2D[] hairSide;
        [Tooltip("Đội mũ thì chỉ vẽ tóc từ hàng pixel này trở xuống, đếm từ trên.")]
        [SerializeField] int belowHat = 10;

        readonly Dictionary<(Sprite, int), Sprite> painted = new Dictionary<(Sprite, int), Sprite>();

        /// <summary>Hình tóc màu này nghĩa là xóa pixel ở đó, cho kiểu tóc nhỏ hơn hình gốc.</summary>
        static readonly Color32 Eraser = new Color32(255, 0, 255, 255);

        void OnDisable() => painted.Clear();

        /// <param name="still">Khung đứng yên đầu tiên cùng hướng, để biết ở khung này cái đầu nhấp nhô bao nhiêu.</param>
        public Sprite Paint(Sprite frame, Sprite still, Facing facing, OutfitData outfit, CharacterLook look)
        {
            int packed = look.Pack();
            if (packed == 0) return frame;
            if (painted.TryGetValue((frame, packed), out var ready) && ready != null) return ready;

            int width = frame.texture.width, height = frame.texture.height;
            var pixels = frame.texture.GetPixels32();
            if (look.Hair > 0 && !(outfit.coversHead && look.Hair == CharacterLook.ShortHair))
            {
                var hair = (facing switch { Facing.Down => hairDown, Facing.Up => hairUp, _ => hairSide })[look.Hair - 1].GetPixels32();
                int bob = Top(pixels, width, height) - Top(still.texture.GetPixels32(), width, height);
                AddHair(pixels, hair, width, height, bob, outfit.coversHead);
            }
            Recolor(pixels, CharacterLook.HairColors, look.HairColor);
            Recolor(pixels, CharacterLook.Skins, look.Skin);
            if (outfit.showsShirt) Recolor(pixels, CharacterLook.Shirts, look.Shirt);

            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = frame.name };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var pivot = new Vector2(frame.pivot.x / frame.rect.width, frame.pivot.y / frame.rect.height);
            ready = Sprite.Create(texture, new Rect(0, 0, width, height), pivot, frame.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            painted[(frame, packed)] = ready;
            return ready;
        }

        void AddHair(Color32[] pixels, Color32[] hair, int width, int height, int bob, bool hat)
        {
            for (int row = 0; row < height; row++)
            {
                int target = row + bob; // đếm từ trên xuống, còn trong mảng thì hàng 0 là hàng dưới cùng
                if (target < 0 || target >= height || (hat && row < belowHat)) continue;
                for (int x = 0; x < width; x++)
                {
                    var color = hair[(height - 1 - row) * width + x];
                    if (color.a == 0) continue;
                    bool erase = Same(color, Eraser);
                    if (hat && erase) continue;
                    pixels[(height - 1 - target) * width + x] = erase ? default : color;
                }
            }
        }

        /// <summary>Hàng trên cùng có hình, đếm từ trên.</summary>
        static int Top(Color32[] pixels, int width, int height)
        {
            for (int i = pixels.Length - 1; i >= 0; i--)
                if (pixels[i].a > 0) return height - 1 - i / width;
            return 0;
        }

        static void Recolor(Color32[] pixels, Color32[][] palette, int choice)
        {
            if (choice == 0) return;
            for (int i = 0; i < pixels.Length; i++)
                for (int shade = 0; shade < 2; shade++)
                    if (Same(pixels[i], palette[0][shade]))
                    {
                        pixels[i] = palette[choice][shade];
                        break;
                    }
        }

        static bool Same(Color32 a, Color32 b) => a.r == b.r && a.g == b.g && a.b == b.b && a.a == b.a;
    }
}
