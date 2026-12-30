using System;
using System.Collections;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using LucDiaMoi.Player;
using LucDiaMoi.World;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LucDiaMoi.Network
{
    /// <summary>Mở phòng, vào phòng, rời phòng. Người mở phòng vừa chơi vừa làm máy chủ.</summary>
    [NoAutoStaticsCleanup] // Notice phải sống qua lần nạp lại cảnh
    public sealed class GameSession : MonoBehaviour
    {
        public enum State { Menu, Connecting, Playing }

        /// <summary>Tăng số này mỗi khi đổi cách gửi dữ liệu, để hai bản khác nhau không vào chung phòng.</summary>
        public const int Version = 9;
        const ushort Port = 7777;
        const int MaxNameLength = 16;

        [SerializeField] NetworkManager network;
        [SerializeField] UnityTransport transport;
        [SerializeField] RoomFinder finder;
        [SerializeField] Room roomPrefab;
        [Tooltip("Những Prefab được tạo ra trong lúc chơi và mọi máy đều thấy.")]
        [SerializeField] GameObject[] sharedPrefabs;

        readonly Dictionary<ulong, string> names = new Dictionary<ulong, string>();
        readonly Dictionary<ulong, int> looks = new Dictionary<ulong, int>();
        readonly string roomId = Guid.NewGuid().ToString("N");
        int maxPlayers = 40;
        bool leaving;

        /// <summary>Lời nhắn hiện ở màn hình bắt đầu, ví dụ lý do bị thoát.</summary>
        public static string Notice { get; private set; } = "";

        public State Current { get; private set; }
        public event Action<State> Changed;

        void Awake()
        {
            network.NetworkConfig.NetworkTransport = transport;
            foreach (var prefab in sharedPrefabs) network.AddNetworkPrefab(prefab);
            network.ConnectionApprovalCallback = Approve;
            network.OnClientDisconnectCallback += OnDisconnected;
        }

        void OnApplicationQuit() => Notice = "";

        void OnDestroy()
        {
            if (network == null) return;
            network.ConnectionApprovalCallback = null;
            network.OnClientDisconnectCallback -= OnDisconnected;
        }

        void Update()
        {
            // Vào chơi khi đã có cả thế giới lẫn nhân vật của mình.
            if (Current != State.Playing && !leaving && Room.Current != null && GamePlayer.Local != null) Set(State.Playing);
        }

        void Set(State state)
        {
            Current = state;
            Changed?.Invoke(state);
        }

        // ------------------------------------------------- mở phòng, vào phòng

        public void Host(string playerName, CharacterLook look, string roomName, int max)
        {
            if (Current != State.Menu) return;
            maxPlayers = Mathf.Clamp(max, 1, 40);
            Prepare(playerName, look);
            transport.SetConnectionData(true, "127.0.0.1", Port, "0.0.0.0");
            if (!network.StartHost())
            {
                Leave("Không mở được phòng. Có thể máy này đang mở sẵn một phòng khác.");
                return;
            }

            var room = Instantiate(roomPrefab);
            room.Setup(Shorten(roomName, 20));
            room.GetComponent<NetworkObject>().Spawn();

            finder.StopSearching();
            finder.StartAnswering(() => new RoomFinder.RoomInfo
            {
                id = roomId, name = room.Title, players = network.ConnectedClientsIds.Count, max = maxPlayers, port = Port, version = Version
            });
        }

        public void Join(string playerName, CharacterLook look, string address, int port = Port)
        {
            if (Current != State.Menu) return;
            if (!IPAddress.TryParse(address, out var ip) || ip.AddressFamily != AddressFamily.InterNetwork)
            {
                Notice = "Địa chỉ IP chưa đúng. Ví dụ đúng: 192.168.1.5";
                Set(State.Menu);
                return;
            }

            Prepare(playerName, look);
            transport.SetConnectionData(true, ip.ToString(), (ushort)port);
            if (network.StartClient()) Set(State.Connecting);
            else Leave("Không bắt đầu kết nối được. Bạn thử lại nhé.");
        }

        void Prepare(string playerName, CharacterLook look)
        {
            Notice = "";
            network.NetworkConfig.ConnectionData = Greeting(playerName, look);
        }

        /// <summary>Lời chào gửi cho chủ phòng khi xin vào: số bản game, tên và dáng vẻ.</summary>
        static byte[] Greeting(string playerName, CharacterLook look) =>
            Encoding.UTF8.GetBytes(Version + "\n" + Shorten(playerName, MaxNameLength) + "\n" + look.Pack());

        /// <summary>Tạo thêm một kết nối riêng tới phòng ở địa chỉ này, dùng cho người chơi giả.</summary>
        public NetworkManager NewClient(string playerName, string address)
        {
            var client = Instantiate(network);
            var line = client.GetComponent<UnityTransport>();
            line.SetConnectionData(true, address, Port);
            client.NetworkConfig.NetworkTransport = line;
            client.NetworkConfig.ConnectionData = Greeting(playerName, CharacterLook.Any());
            foreach (var prefab in sharedPrefabs) client.AddNetworkPrefab(prefab);
            return client;
        }

        static string Shorten(string text, int length)
        {
            text = (text ?? "").Replace("\n", " ").Replace("<", "").Trim();
            return text.Length <= length ? text : text.Substring(0, length);
        }

        // ------------------------------------------------- phía máy chủ

        /// <summary>Máy chủ xem xét từng người xin vào.</summary>
        void Approve(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
        {
            var parts = Encoding.UTF8.GetString(request.Payload).Split('\n');
            if (parts.Length != 3 || parts[0] != Version.ToString()) response.Reason = "Bản game của bạn khác với bản của chủ phòng.";
            else if (network.ConnectedClientsIds.Count >= maxPlayers) response.Reason = "Phòng đã đủ người.";
            else
            {
                var playerName = Shorten(parts[1], MaxNameLength);
                names[request.ClientNetworkId] = playerName.Length > 0 ? playerName : "Người lạ " + request.ClientNetworkId;
                looks[request.ClientNetworkId] = int.TryParse(parts[2], out int look) ? look : 0;
                response.Approved = true;
                response.CreatePlayerObject = true;
                response.Position = ForestBuilder.Current.RandomSpawnPoint();
            }
        }

        public string NameOf(ulong clientId) => names.TryGetValue(clientId, out var playerName) ? playerName : "Người lạ";
        public int LookOf(ulong clientId) => looks.TryGetValue(clientId, out int look) ? look : 0;

        // ------------------------------------------------- rời phòng

        void OnDisconnected(ulong clientId)
        {
            if (network.IsServer)
            {
                names.Remove(clientId);
                looks.Remove(clientId);
                return;
            }
            string reason = network.DisconnectReason;
            if (Current == State.Playing) Leave("Đã mất kết nối với phòng. Có thể chủ phòng đã thoát.");
            else Leave(IsOwnReason(reason) ? reason : "Không vào được phòng. Kiểm tra địa chỉ IP và tường lửa của máy chủ phòng.");
        }

        /// <summary>Lý do do phòng gửi về là tiếng Việt, còn lý do của thư viện mạng là câu kỹ thuật tiếng Anh.</summary>
        static bool IsOwnReason(string reason) => reason != null && (reason.StartsWith("Bản game") || reason.StartsWith("Phòng"));

        public void Leave(string notice = "")
        {
            if (leaving) return;
            leaving = true;
            Notice = notice;
            StartCoroutine(Restart());
        }

        /// <summary>Tắt mạng rồi nạp lại cảnh, để mọi thứ trở về như lúc mới mở game.</summary>
        IEnumerator Restart()
        {
            finder.StopAnswering();
            yield return null; // chờ thư viện mạng xử lý xong tin hiện tại
            network.Shutdown();
            while (network.ShutdownInProgress) yield return null;
            Destroy(network.gameObject);
            yield return null;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }
}
