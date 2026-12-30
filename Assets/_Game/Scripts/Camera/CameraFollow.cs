using LucDiaMoi.Player;
using LucDiaMoi.World;
using UnityEngine;

namespace LucDiaMoi.CameraRig
{
    /// <summary>
    /// Camera đi theo người chơi và không bao giờ nhìn ra ngoài bản đồ.
    /// Hình được vẽ thẳng ở độ phân giải của màn hình. Mỗi pixel trong hình gốc luôn phóng to đúng một số nguyên lần,
    /// nên các pixel vuông đều nhau, còn camera thì trượt theo từng pixel màn hình nên nhìn mượt.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    [DefaultExecutionOrder(-50)] // dời camera xong thì giao diện mới tính chỗ đặt tên người chơi
    public sealed class CameraFollow : MonoBehaviour
    {
        const int PixelsPerTile = 16;

        [Tooltip("Vùng nhìn mong muốn, tính bằng pixel của hình gốc. Số nhỏ hơn thì nhìn gần hơn. Vùng thật xê dịch một chút để độ phóng là số nguyên.")]
        [SerializeField] Vector2 wantedView = new Vector2(480, 270);

        Camera view;

        void Awake() => view = GetComponent<Camera>();

        // LateUpdate chạy sau khi nhân vật đã di chuyển xong, nên camera không bị giật.
        void LateUpdate()
        {
            int width = view.pixelWidth, height = view.pixelHeight;
            int zoom = Mathf.Max(1, Mathf.RoundToInt(Mathf.Min(width / wantedView.x, height / wantedView.y)));
            float unit = 1f / (PixelsPerTile * zoom); // một pixel màn hình rộng bao nhiêu ô
            var half = new Vector2(width, height) * (unit * .5f);
            view.orthographicSize = half.y;

            var forest = ForestBuilder.Current;
            var player = GamePlayer.Local;
            if (player == null && forest == null) return;
            var position = player != null ? player.transform.position + Vector3.up * .625f : MenuView(forest);

            if (forest != null)
            {
                var bounds = forest.Bounds;
                position.x = Clamp(position.x, bounds.xMin + half.x, bounds.xMax - half.x);
                position.y = Clamp(position.y, bounds.yMin + half.y, bounds.yMax - half.y);
            }

            transform.position = new Vector3(Snap(position.x, width, unit), Snap(position.y, height, unit), transform.position.z);
        }

        /// <summary>Chưa vào phòng thì nhìn vào một khoảng rừng, làm nền cho màn hình bắt đầu.</summary>
        static Vector3 MenuView(ForestBuilder forest)
        {
            var spots = forest.Map.SpawnPoints;
            var (x, y) = spots[spots.Count / 2];
            return new Vector3(x, y);
        }

        /// <summary>Màn hình rộng hơn cả bản đồ thì đứng ở giữa.</summary>
        static float Clamp(float value, float min, float max) => min > max ? (min + max) * .5f : Mathf.Clamp(value, min, max);

        /// <summary>Đặt camera khớp lưới pixel màn hình. Cạnh màn hình lẻ pixel thì tâm nằm giữa một pixel.</summary>
        static float Snap(float value, int pixels, float unit)
        {
            float offset = pixels % 2 * .5f;
            return (Mathf.Round(value / unit - offset) + offset) * unit;
        }
    }
}
