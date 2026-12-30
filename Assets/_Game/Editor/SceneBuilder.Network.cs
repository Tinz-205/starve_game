using System.IO;
using System.Linq;
using LucDiaMoi.Animals;
using LucDiaMoi.Items;
using LucDiaMoi.Network;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEngine;

namespace LucDiaMoi.EditorTools
{
    /// <summary>Phần dựng mạng và đóng gói bản chơi.</summary>
    public static partial class SceneBuilder
    {
        const string BuildPath = "Builds/LucDiaMoi/LucDiaMoi.exe";

        static GameSession CreateSession(GameObject player, Animal[] animals)
        {
            var go = new GameObject("Mạng");
            var transport = go.AddComponent<MeasuredTransport>();
            transport.MaxPacketQueueSize = 512; // 40 người gửi cùng lúc thì hàng đợi mặc định 128 dễ đầy
            transport.MaxConnectAttempts = 8; // mỗi lần chờ một giây, không ai trả lời thì báo lỗi
            var network = go.AddComponent<NetworkManager>();
            network.NetworkConfig = new NetworkConfig
            {
                NetworkTransport = transport,
                PlayerPrefab = player,
                TickRate = 15,                  // gửi dữ liệu 15 lần mỗi giây như trong GDD
                ConnectionApproval = true,      // chủ phòng xét từng người vào
                EnableSceneManagement = false   // game chỉ có một cảnh, máy nào cũng mở sẵn
            };

            var session = new GameObject("Phòng chơi").AddComponent<GameSession>();
            var finder = session.gameObject.AddComponent<RoomFinder>();
            Assign(session.gameObject.AddComponent<BotCrowd>(), ("session", session));
            var room = RoomPrefab(animals);
            Assign(session, ("network", network), ("transport", transport), ("finder", finder), ("roomPrefab", room));
            AssignArray(session, "sharedPrefabs", new[]
            {
                room.gameObject, LoadPrefab("loot_bag")
            }.Concat(LoadAll<ItemData>(ItemFolder).Where(item => item.placedPrefab != null).Select(item => item.placedPrefab)).Concat(animals.Select(animal => animal.gameObject)).ToArray());

            PlayerSettings.runInBackground = true; // cửa sổ bị che thì phòng vẫn phải chạy
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow; // toàn màn hình, bấm Alt + Enter để thu thành cửa sổ
            PlayerSettings.defaultIsNativeResolution = true;
            PlayerSettings.defaultScreenWidth = 1440;
            PlayerSettings.defaultScreenHeight = 810;
            PlayerSettings.resizableWindow = true;
            return session;
        }

        static Room RoomPrefab(Animal[] animals)
        {
            var go = new GameObject("Thế giới chung");
            go.AddComponent<NetworkObject>();
            go.AddComponent<Room>();
            AssignArray(go.AddComponent<Wildlife>(), "species", animals);
            return SavePrefab(go, "phong_choi").GetComponent<Room>();
        }

        static GameObject LoadPrefab(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabFolder}/{name}.prefab");

        /// <summary>Tạo thư mục Builds/LucDiaMoi. Chép cả thư mục sang máy khác là chơi chung được.</summary>
        [MenuItem("Lục địa mới/Đóng gói bản chơi Windows", priority = 40)]
        static void BuildGame()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(BuildPath));
            var report = BuildPipeline.BuildPlayer(new[] { ScenePath }, BuildPath, BuildTarget.StandaloneWindows64, BuildOptions.None);
            if (report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
            {
                Debug.Log("Lục địa mới: đã đóng gói xong vào " + Path.GetFullPath(BuildPath));
                if (!Application.isBatchMode) EditorUtility.RevealInFinder(BuildPath);
            }
            else Debug.LogError("Lục địa mới: đóng gói chưa được, xem lỗi phía trên trong Console.");
        }

        /// <summary>
        /// Mở một phòng trên máy này rồi chọn menu này để có thêm 39 người chơi giả. Rời phòng thì họ tự tắt.
        /// Chạy bằng bản đã đóng gói, chia làm 4 chương trình không có hình.
        /// </summary>
        [MenuItem("Lục địa mới/Thêm 39 người chơi giả", priority = 41)]
        static void AddBots()
        {
            var path = Path.GetFullPath(BuildPath);
            if (!File.Exists(path))
            {
                Debug.LogError("Lục địa mới: chưa có bản đóng gói. Chọn menu Lục địa mới > Đóng gói bản chơi Windows trước.");
                return;
            }
            foreach (int count in new[] { 10, 10, 10, 9 })
                System.Diagnostics.Process.Start(path, $"-batchmode -nographics -nguoichoigia 127.0.0.1 {count}");
            Debug.Log("Lục địa mới: 39 người chơi giả đang vào phòng trên máy này. Bấm F3 trong game để xem máy có chạy kịp không.");
        }
    }
}
