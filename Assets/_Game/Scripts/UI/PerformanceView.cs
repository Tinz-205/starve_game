using LucDiaMoi.Player;
using LucDiaMoi.Network;
using UnityEngine;
using UnityEngine.UI;

namespace LucDiaMoi.UI
{
    /// <summary>Bấm F3 để xem máy có chạy kịp không: khung hình mỗi giây, khung chậm nhất, số người và lượng dữ liệu gửi đi.</summary>
    public sealed class PerformanceView : MonoBehaviour
    {
        [SerializeField] Text label;

        MeasuredTransport transport;
        int frames;
        float slowest, since;
        long sentBefore;

        void Start()
        {
            transport = FindAnyObjectByType<MeasuredTransport>();
            label.enabled = false;
        }

        void Update()
        {
            if (GameKeys.Board != null && GameKeys.Board.f3Key.wasPressedThisFrame) label.enabled = !label.enabled;

            frames++;
            slowest = Mathf.Max(slowest, Time.unscaledDeltaTime);
            float elapsed = Time.unscaledTime - since;
            if (elapsed < 1f) return;

            long sent = transport != null ? transport.SentBytes : 0;
            if (label.enabled)
                label.text = $"{frames / elapsed:0} khung hình mỗi giây, khung chậm nhất {slowest * 1000f:0} ms\n" +
                             (Room.Current != null ? $"{Room.Current.PlayerCount} người, " : "") + $"gửi {(sent - sentBefore) / elapsed / 1024f:0} KB mỗi giây";
            frames = 0;
            slowest = 0;
            since = Time.unscaledTime;
            sentBefore = sent;
        }
    }
}
