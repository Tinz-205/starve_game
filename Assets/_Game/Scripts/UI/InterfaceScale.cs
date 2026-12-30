using UnityEngine;
using UnityEngine.UI;

namespace LucDiaMoi.UI
{
    /// <summary>
    /// Chọn cỡ giao diện theo màn hình, chỉ dùng các nấc 0,5 - 1 - 1,5 - 2.
    /// Phóng theo tỉ lệ lẻ như 0,75 thì nét chữ pixel dày mỏng không đều.
    /// </summary>
    [RequireComponent(typeof(CanvasScaler))]
    public sealed class InterfaceScale : MonoBehaviour
    {
        [Tooltip("Bảng túi đồ. Màn hình thấp thì dời lên sát mép trên để không đè lên ô đồ nhanh.")]
        [SerializeField] RectTransform bagPanel;

        CanvasScaler scaler;
        int width, height;

        void Awake()
        {
            scaler = GetComponent<CanvasScaler>();
            Fit();
        }

        void Update()
        {
            if (Screen.width != width || Screen.height != height) Fit();
        }

        void Fit()
        {
            width = Screen.width;
            height = Screen.height;
            float scale = Mathf.Floor(Mathf.Min(width / 1920f, height / 1080f) * 2f + .5f) * .5f;
            scale = Mathf.Max(scale, width >= 1280 && height >= 720 ? 1f : .5f);
            scaler.scaleFactor = scale;
            bagPanel.anchoredPosition = new Vector2(-24, height / scale >= 1060 ? -132 : -24);
        }
    }
}
