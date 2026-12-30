using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LucDiaMoi.Player
{
    /// <summary>Bàn phím của trò chơi. Đang gõ chữ vào ô nhập thì coi như không có bàn phím, để gõ "e" không mở cửa.</summary>
    public static class GameKeys
    {
        static int typedFrame = -9;

        public static bool Typing
        {
            get
            {
                var chosen = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
                if (chosen != null && chosen.TryGetComponent(out InputField field) && field.isFocused) typedFrame = Time.frameCount;
                // Vừa thôi gõ thì chờ thêm một khung hình, để phím Esc đóng ô chữ không mở luôn bảng khác.
                return Time.frameCount - typedFrame is 0 or 1;
            }
        }

        /// <summary>null nếu máy không có bàn phím hoặc đang gõ chữ.</summary>
        public static Keyboard Board => Typing ? null : Keyboard.current;
    }
}
