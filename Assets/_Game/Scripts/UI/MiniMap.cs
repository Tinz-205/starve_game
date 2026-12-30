using LucDiaMoi.Player;
using LucDiaMoi.World;
using UnityEngine;
using UnityEngine.UI;

namespace LucDiaMoi.UI
{
    /// <summary>
    /// Bản đồ nhỏ ở góc màn hình: chỉ hiện phần quanh người chơi. Bấm M thì mở to cả bản đồ ra giữa màn hình.
    /// Hình vẽ một lần từ dữ liệu bản đồ, mỗi ô đất là một điểm màu, sau đó chỉ dời hình và các chấm.
    /// </summary>
    public sealed class MiniMap : MonoBehaviour
    {
        [Tooltip("Khung cắt, phần bản đồ nằm ngoài khung thì không thấy.")]
        [SerializeField] RectTransform window;
        [SerializeField] RawImage picture;
        [Tooltip("Chấm chỉ vị trí người chơi.")]
        [SerializeField] RectTransform marker;
        [Tooltip("Chấm của từng đồng đội.")]
        [SerializeField] RectTransform[] mateMarkers;
        [Tooltip("Khung chữ nhật cho biết màn hình đang nhìn tới đâu.")]
        [SerializeField] RectTransform viewFrame;

        [Tooltip("Bản đồ nhỏ hiện bao nhiêu ô đất, mỗi ô là một pixel.")]
        [SerializeField] Vector2 smallSize = new Vector2(190, 256);
        [Tooltip("Độ dày của khung gỗ.")]
        [SerializeField] float frameWidth = 15f;

        [Header("Màu nền: nước sâu, nước nông, cát, cỏ, tuyết, tuyết dày, cồn cát, đất tro, dung nham")]
        [SerializeField] Color32[] groundColors =
        {
            new Color32(47, 127, 146, 255), new Color32(86, 179, 173, 255),
            new Color32(220, 192, 138, 255), new Color32(95, 154, 76, 255),
            new Color32(230, 239, 246, 255), new Color32(204, 212, 236, 255),
            new Color32(238, 190, 112, 255), new Color32(92, 80, 92, 255), new Color32(240, 100, 30, 255)
        };

        [Header("Màu của vật")]
        [SerializeField] Color32 treeColor = new Color32(58, 118, 66, 255);
        [SerializeField] Color32 amberTreeColor = new Color32(200, 146, 62, 255);
        [SerializeField] Color32 rockColor = new Color32(174, 185, 184, 255);
        [SerializeField] Color32 ironColor = new Color32(224, 122, 60, 255);
        [SerializeField] Color32 snowTreeColor = new Color32(84, 128, 128, 255);
        [SerializeField] Color32 goldColor = new Color32(240, 184, 40, 255);
        [SerializeField] Color32 iceColor = new Color32(47, 127, 196, 255);
        [SerializeField] Color32 cactusColor = new Color32(74, 148, 80, 255);
        [SerializeField] Color32 desertRockColor = new Color32(156, 82, 54, 255);
        [SerializeField] Color32 basaltColor = new Color32(48, 40, 52, 255);
        [SerializeField] Color32 azureColor = new Color32(63, 94, 216, 255);
        [SerializeField] Color32 fireStoneColor = new Color32(255, 56, 84, 255);
        [SerializeField] Color32 treasureColor = new Color32(214, 64, 58, 255);

        Camera view;
        Texture2D texture;
        RectTransform frame;
        Vector2 corner;
        int scale = 1;
        bool big;

        void Start()
        {
            var map = ForestBuilder.Current.Map;
            view = Camera.main;

            texture = Draw(map);
            picture.texture = texture;
            frame = (RectTransform)transform;
            corner = frame.anchoredPosition;
            Resize();
        }

        void Update()
        {
            if (GameKeys.Board == null || !GameKeys.Board.mKey.wasPressedThisFrame) return;
            big = !big;
            Resize();
        }

        /// <summary>Thu về góc dưới bên phải, hoặc phóng ra giữa màn hình.</summary>
        void Resize()
        {
            var whole = new Vector2(texture.width, texture.height);
            // Màn hình đủ cao thì mỗi ô đất là 2 pixel, luôn là số nguyên để hình không méo.
            float room = ((RectTransform)frame.parent).rect.height;
            scale = big && whole.y * 2f + frameWidth * 2f <= room ? 2 : 1;
            var size = big ? whole * scale : smallSize;

            picture.rectTransform.sizeDelta = whole * scale;
            window.sizeDelta = size;
            frame.sizeDelta = size + Vector2.one * (frameWidth * 2f);
            frame.anchorMin = frame.anchorMax = frame.pivot = big ? Vector2.one * .5f : Vector2.right;
            frame.anchoredPosition = big ? Vector2.zero : corner;
            if (big) frame.SetAsLastSibling();
        }

        void OnDestroy() => Destroy(texture);

        // Chạy sau khi nhân vật đã di chuyển, giống camera.
        void LateUpdate()
        {
            if (GamePlayer.Local == null) return; // vừa rời phòng
            marker.anchoredPosition = ToMap(GamePlayer.Local.transform.position);
            Scroll();

            var mates = GamePlayer.Local.Team.Mates;
            for (int i = 0; i < mateMarkers.Length; i++)
            {
                bool shown = i < mates.Count && mates[i].Health > 0;
                mateMarkers[i].gameObject.SetActive(shown);
                if (shown) mateMarkers[i].anchoredPosition = ToMap(new Vector2(mates[i].X, mates[i].Y));
            }

            float height = view.orthographicSize * 2f;
            viewFrame.anchoredPosition = ToMap(view.transform.position);
            viewFrame.sizeDelta = new Vector2(Mathf.Round(height * view.aspect), Mathf.Round(height)) * scale;
        }

        /// <summary>Trượt hình để người chơi nằm giữa khung, nhưng không trượt quá mép bản đồ.</summary>
        void Scroll()
        {
            var limit = window.sizeDelta - picture.rectTransform.sizeDelta;
            var wanted = window.sizeDelta * .5f - marker.anchoredPosition;
            picture.rectTransform.anchoredPosition = new Vector2(
                Mathf.Round(Mathf.Clamp(wanted.x, limit.x, 0)), Mathf.Round(Mathf.Clamp(wanted.y, limit.y, 0)));
        }

        /// <summary>Đổi vị trí trong thế giới sang vị trí trên bản đồ nhỏ, tính từ góc dưới bên trái.</summary>
        Vector2 ToMap(Vector2 world) => new Vector2(Mathf.Round(world.x), Mathf.Round(world.y)) * scale;

        Texture2D Draw(ForestMap map)
        {
            var pixels = new Color32[map.Width * map.Height];
            for (int y = 0, i = 0; y < map.Height; y++)
            for (int x = 0; x < map.Width; x++, i++)
                pixels[i] = groundColors[(int)map.At(x, y)];

            foreach (var prop in map.Props)
            {
                int i = prop.Y * map.Width + prop.X;
                switch (prop.Kind)
                {
                    case PropKind.TreeRound:
                    case PropKind.TreeTall: pixels[i] = treeColor; break;
                    case PropKind.TreeAmber: pixels[i] = amberTreeColor; break;
                    case PropKind.RockBig: pixels[i] = pixels[i + 1] = rockColor; break;
                    case PropKind.RockSmall: pixels[i] = rockColor; break;
                    case PropKind.IronRock: pixels[i] = pixels[i + 1] = ironColor; break;
                    case PropKind.SnowPine: pixels[i] = snowTreeColor; break;
                    case PropKind.SnowRock: pixels[i] = pixels[i + 1] = rockColor; break;
                    case PropKind.GoldRock: pixels[i] = pixels[i + 1] = goldColor; break;
                    case PropKind.IceRock: pixels[i] = pixels[i + 1] = iceColor; break;
                    case PropKind.Palm: pixels[i] = treeColor; break;
                    case PropKind.Cactus: pixels[i] = cactusColor; break;
                    case PropKind.DesertRock: pixels[i] = pixels[i + 1] = desertRockColor; break;
                    case PropKind.BasaltRock: pixels[i] = pixels[i + 1] = basaltColor; break;
                    case PropKind.AzureRock: pixels[i] = pixels[i + 1] = azureColor; break;
                    case PropKind.FireRock: pixels[i] = pixels[i + 1] = fireStoneColor; break;
                    case PropKind.Treasure: pixels[i] = pixels[i + 1] = treasureColor; break;
                }
            }

            var result = new Texture2D(map.Width, map.Height, TextureFormat.RGBA32, false)
            {
                name = "Bản đồ nhỏ", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
            };
            result.SetPixels32(pixels);
            result.Apply(false, true);
            return result;
        }
    }
}
