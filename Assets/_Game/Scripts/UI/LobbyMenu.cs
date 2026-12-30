using System.Collections.Generic;
using LucDiaMoi.Network;
using LucDiaMoi.Player;
using UnityEngine;
using UnityEngine.UI;

namespace LucDiaMoi.UI
{
    /// <summary>
    /// Màn hình bắt đầu: đặt tên, tạo phòng, chọn phòng thấy trong mạng LAN, hoặc nhập địa chỉ IP.
    /// Vào chơi rồi thì ẩn đi và bật giao diện trong game.
    /// </summary>
    public sealed class LobbyMenu : MonoBehaviour
    {
        const string NameKey = "TenNguoiChoi";

        [SerializeField] GameSession session;
        [SerializeField] RoomFinder finder;
        [SerializeField] GameObject menuScreen;
        [SerializeField] GameObject playScreen;

        [Header("Ô nhập")]
        [SerializeField] InputField playerName;
        [SerializeField] InputField roomName;
        [SerializeField] InputField maxPlayers;
        [SerializeField] InputField address;

        [Header("Nút")]
        [SerializeField] MenuButton hostButton;
        [SerializeField] MenuButton joinButton;
        [SerializeField] MenuButton quitButton;

        [Header("Danh sách phòng")]
        [SerializeField] RoomRow rowPrefab;
        [SerializeField] Text empty;
        [SerializeField] int visibleRows = 5;
        [SerializeField] float rowHeight = 74f;
        [SerializeField] Text notice;

        readonly List<RoomRow> rows = new List<RoomRow>();

        void Awake()
        {
            playerName.text = PlayerPrefs.GetString(NameKey, "");
            hostButton.Clicked += () => session.Host(PlayerName(), CharacterLook.Mine, RoomName(), int.TryParse(maxPlayers.text, out int max) ? max : 4);
            joinButton.Clicked += () => session.Join(PlayerName(), CharacterLook.Mine, address.text.Trim());
            quitButton.Clicked += Application.Quit;

            rowPrefab.gameObject.SetActive(false);
            for (int i = 0; i < visibleRows; i++)
            {
                var row = Instantiate(rowPrefab, rowPrefab.transform.parent);
                ((RectTransform)row.transform).anchoredPosition += Vector2.down * (rowHeight * i);
                row.Clicked += room => session.Join(PlayerName(), CharacterLook.Mine, room.Address, room.port);
                rows.Add(row);
            }
        }

        void OnEnable()
        {
            session.Changed += Show;
            Show(session.Current);
        }

        void OnDisable() => session.Changed -= Show;

        void Show(GameSession.State state)
        {
            menuScreen.SetActive(state != GameSession.State.Playing);
            playScreen.SetActive(state == GameSession.State.Playing);
            if (state == GameSession.State.Menu) finder.StartSearching();
            else finder.StopSearching();
            notice.text = state == GameSession.State.Connecting ? "Đang vào phòng..." : GameSession.Notice;
        }

        void Update()
        {
            if (session.Current != GameSession.State.Menu) return;
            for (int i = 0; i < rows.Count; i++)
            {
                bool used = i < finder.Rooms.Count;
                rows[i].gameObject.SetActive(used);
                if (used) rows[i].Show(finder.Rooms[i]);
            }
            empty.enabled = finder.Rooms.Count == 0;
            empty.text = "Đang tìm phòng" + new string('.', 1 + (int)(Time.unscaledTime * 2f) % 3);
        }

        string PlayerName()
        {
            string text = playerName.text.Trim();
            if (text.Length == 0) text = "Người chơi";
            PlayerPrefs.SetString(NameKey, text);
            return text;
        }

        string RoomName() => roomName.text.Trim().Length > 0 ? roomName.text : "Phòng của " + PlayerName();
    }
}
