using System;
using System.Collections;
using System.Collections.Generic;
using LucDiaMoi.Player;
using LucDiaMoi.UI;
using LucDiaMoi.World;
using Unity.Netcode;
using UnityEngine;

namespace LucDiaMoi.Network
{
    /// <summary>
    /// Đám người chơi giả để thử tải. Chạy game không có hình với dòng lệnh:
    /// LucDiaMoi.exe -batchmode -nographics -nguoichoigia 127.0.0.1 10
    /// thì 10 người chơi giả vào phòng ở địa chỉ đó. Mỗi người là một kết nối mạng thật, máy chủ không phân biệt được với người thật.
    /// Thêm -tutap ở cuối thì cả đám đứng gần nhau. Phòng đóng thì chương trình tự tắt.
    /// </summary>
    public sealed class BotCrowd : MonoBehaviour
    {
        const string Argument = "-nguoichoigia";

        [SerializeField] GameSession session;

        readonly List<NetworkManager> clients = new List<NetworkManager>();

        void Start()
        {
            var words = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(words, Argument);
            if (at < 0 || at + 2 >= words.Length || !int.TryParse(words[at + 2], out int count)) return;
            StartCoroutine(Run(words[at + 1], Mathf.Clamp(count, 1, 40), Array.IndexOf(words, "-tutap") > 0));
        }

        IEnumerator Run(string address, int count, bool together)
        {
            Application.targetFrameRate = 30;
            QualitySettings.vSyncCount = 0;
            // Không ai nhìn nên bỏ camera và giao diện. Phòng của chương trình này cũng không dùng tới.
            Destroy(FindAnyObjectByType<LobbyMenu>().gameObject);
            Camera.main.gameObject.SetActive(false);
            session.enabled = false;
            session.GetComponent<RoomFinder>().enabled = false;

            for (int i = 0; i < count; i++)
            {
                var client = session.NewClient($"Máy {UnityEngine.Random.Range(100, 1000)}", address);
                clients.Add(client);
                client.StartClient();
                StartCoroutine(Drive(client, together));
                yield return new WaitForSeconds(.25f);
            }

            yield return new WaitForSeconds(12f);
            while (clients.Exists(client => client.IsConnectedClient)) yield return new WaitForSeconds(1f);
            Application.Quit();
        }

        static IEnumerator Drive(NetworkManager client, bool together)
        {
            while (client.LocalClient?.PlayerObject == null) yield return null;
            var spots = ForestBuilder.Current.Map.SpawnPoints;
            var (x, y) = spots[spots.Count / 2];
            var meeting = new Vector2(x + .5f, y + .5f);
            client.LocalClient.PlayerObject.gameObject.AddComponent<BotBrain>().Begin(together ? meeting : (Vector2?)null);
        }

        void LateUpdate()
        {
            if (clients.Count == 0) return;
            // Trong chương trình này mỗi nhân vật có nhiều bản sao, mỗi kết nối giữ một bản. Tắt va chạm của bản sao để chúng không xô nhau.
            foreach (var player in GamePlayer.All)
                if (!player.IsOwner && player.TryGetComponent(out Rigidbody2D body) && body.simulated) body.simulated = false;
        }
    }
}
