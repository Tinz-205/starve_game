using LucDiaMoi.Network;
using LucDiaMoi.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LucDiaMoi.UI
{
    /// <summary>
    /// Khung trò chuyện ở góc dưới bên trái. Enter để gõ, Enter lần nữa để gửi, Esc để thôi.
    /// Không gõ thì chỉ hiện các dòng mới trong chốc lát rồi mờ đi.
    /// </summary>
    public sealed class ChatView : MonoBehaviour
    {
        [Tooltip("Dòng đầu tiên nằm dưới cùng, là dòng mới nhất.")]
        [SerializeField] Text[] lines;
        [SerializeField] InputField field;
        [SerializeField] GameObject fieldBox;
        [Tooltip("Nền tối, chỉ hiện khi đang gõ.")]
        [SerializeField] GameObject backdrop;
        [SerializeField] float seconds = 9f;

        const string NameColor = "#F2C879", NoticeColor = "#B9C7B0";

        bool open;
        int shownCount = -1;
        Room shownRoom;

        void Awake() => field.characterLimit = PlayerChat.MaxLength;

        void OnEnable() => Open(false);

        void Open(bool value)
        {
            open = value;
            fieldBox.SetActive(value);
            backdrop.SetActive(value);
            field.text = "";
            if (value) field.ActivateInputField();
        }

        void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || Room.Current == null || GamePlayer.Local == null) return;
            bool enter = keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame;
            if (!open && enter && !GameKeys.Typing) Open(true);
            else if (open && enter)
            {
                GamePlayer.Local.Chat.Send(field.text);
                Open(false);
            }
            else if (open && (keyboard.escapeKey.wasPressedThisFrame || !field.isFocused && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)) Open(false);
            Show();
        }

        void Show()
        {
            var room = Room.Current;
            var chat = room.Chat;
            if (shownCount != room.ChatCount || shownRoom != room) // chỉ viết lại chữ khi có dòng mới
            {
                shownCount = room.ChatCount;
                shownRoom = room;
                for (int i = 0; i < lines.Length && i < chat.Count; i++) lines[i].text = Format(chat[chat.Count - 1 - i]);
            }
            for (int i = 0; i < lines.Length; i++)
            {
                int index = chat.Count - 1 - i;
                float left = index < 0 ? 0 : open ? 1f : chat[index].At + seconds - Time.time;
                lines[i].enabled = left > 0;
                if (left > 0) lines[i].canvasRenderer.SetAlpha(Mathf.Clamp01(left));
            }
        }

        static string Format(Room.ChatLine line) => line.Name.Length == 0
            ? $"<color={NoticeColor}>{Plain(line.Text)}</color>"
            : $"<color={NameColor}>{Plain(line.Name)}:</color> {Plain(line.Text)}";

        /// <summary>Chữ người chơi gõ không được chứa thẻ đổi màu, nếu không ai cũng giả được thông báo của phòng.</summary>
        static string Plain(string text) => text.Replace('<', '(').Replace('>', ')');
    }
}
