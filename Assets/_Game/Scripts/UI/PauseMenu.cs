using LucDiaMoi.Network;
using LucDiaMoi.Player;
using UnityEngine;
using UnityEngine.UI;

namespace LucDiaMoi.UI
{
    /// <summary>Bảng mở bằng phím Esc. Game nhiều người nên thế giới vẫn chạy khi bảng đang mở.</summary>
    public sealed class PauseMenu : MonoBehaviour
    {
        [SerializeField] GameSession session;
        [SerializeField] GameObject panel;
        [SerializeField] Text title;
        [SerializeField] Text detail;
        [SerializeField] MenuButton resumeButton;
        [SerializeField] MenuButton leaveTeamButton;
        [SerializeField] MenuButton leaveButton;

        void Awake()
        {
            panel.SetActive(false);
            resumeButton.Clicked += () => panel.SetActive(false);
            leaveTeamButton.Clicked += () => GamePlayer.Local.Team.AskToLeave();
            leaveButton.Clicked += () => session.Leave();
        }

        void Update()
        {
            if (GameKeys.Board != null && GameKeys.Board.escapeKey.wasPressedThisFrame) panel.SetActive(!panel.activeSelf);
            if (!panel.activeSelf || Room.Current == null) return;

            leaveTeamButton.gameObject.SetActive(GamePlayer.Local != null && GamePlayer.Local.Team.Mates.Count > 0);
            title.text = Room.Current.Title;
            bool host = Room.Current.IsServer;
            detail.text = $"{Room.Current.PlayerCount} người đang chơi\n" +
                          (host ? $"Địa chỉ IP: {RoomFinder.LocalAddress()}\nBạn rời đi thì phòng sẽ đóng." : "Bạn đang chơi trong phòng của người khác.");
        }
    }
}
