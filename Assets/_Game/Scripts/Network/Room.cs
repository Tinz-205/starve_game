using System.Collections.Generic;
using LucDiaMoi.Audio;
using LucDiaMoi.Player;
using LucDiaMoi.World;
using Unity.Collections;
using Unity.Netcode;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace LucDiaMoi.Network
{
    /// <summary>
    /// Phần thế giới dùng chung của cả phòng: mã số bản đồ, đồng hồ, những cây đá đã bị hái, trò chuyện và bảng xếp hạng.
    /// Chỉ máy chủ được sửa. Người vào sau tự nhận đủ trạng thái hiện tại.
    /// </summary>
    [NoAutoStaticsCleanup] // lớp này tự dọn biến static khi bị hủy
    public sealed class Room : NetworkBehaviour
    {
        readonly NetworkVariable<int> seed = new NetworkVariable<int>();
        readonly NetworkVariable<double> clockOffset = new NetworkVariable<double>();
        readonly NetworkVariable<FixedString64Bytes> title = new NetworkVariable<FixedString64Bytes>();
        readonly NetworkVariable<byte> playerCount = new NetworkVariable<byte>();
        NetworkList<NodeState> nodes;
        NetworkList<RankRow> ranks;

        const int RankRows = 5, KeptLines = 30;
        const float RankPause = 2f;

        /// <summary>Một dòng trò chuyện hoặc thông báo của phòng, và lúc nhận được.</summary>
        public readonly struct ChatLine
        {
            public readonly string Name, Text;
            public readonly float At;
            public ChatLine(string name, string text) => (Name, Text, At) = (name, text, Time.time);
        }

        // Chỉ máy chủ dùng: vật nào mọc lại lúc nào.
        readonly Dictionary<int, double> regrowAt = new Dictionary<int, double>();
        readonly List<int> ready = new List<int>();
        readonly List<ChatLine> chat = new List<ChatLine>();
        float nextRegrowCheck, nextRanking;
        string chosenTitle = "";

        public static Room Current { get; private set; }

        /// <summary>Đồng hồ của thế giới, tính bằng giây. Mọi máy đọc ra cùng một giờ.</summary>
        public double Now => NetworkManager.ServerTime.Time + clockOffset.Value;
        public string Title => title.Value.ToString();
        /// <summary>Số người trong phòng. Máy khách chỉ thấy người ở gần nên phải hỏi máy chủ.</summary>
        public int PlayerCount => playerCount.Value;

        /// <summary>Những dòng trò chuyện gần đây, dòng mới nhất nằm cuối. Tên để trống là thông báo của phòng.</summary>
        public IReadOnlyList<ChatLine> Chat => chat;
        /// <summary>Đếm mọi dòng từ đầu, để giao diện biết khi nào có dòng mới.</summary>
        public int ChatCount { get; private set; }
        /// <summary>Những người nhiều điểm nhất, xếp từ cao xuống thấp.</summary>
        public NetworkList<RankRow> Ranks => ranks;

        void Awake()
        {
            nodes = new NetworkList<NodeState>();
            ranks = new NetworkList<RankRow>();
        }

        /// <summary>Máy chủ gọi ngay trước khi đưa phòng lên mạng.</summary>
        public void Setup(string roomTitle) => chosenTitle = roomTitle;

        public override void OnNetworkSpawn()
        {
            Current = this;
            if (IsServer)
            {
                title.Value = chosenTitle;
                seed.Value = ForestBuilder.Current.Seed;
                clockOffset.Value = DayNight.Current.StartSecond - NetworkManager.ServerTime.Time;
            }

            // Cây và đá không gửi qua mạng: mỗi máy tự dựng từ mã số, rồi chỉ sửa những vật đã thay đổi.
            ForestBuilder.Current.Build(seed.Value);
            nodes.OnListChanged += OnNodeChanged;
            foreach (var state in nodes) ForestBuilder.Current.Node(state.Id)?.Show(state.Left, false);
        }

        public override void OnNetworkDespawn()
        {
            nodes.OnListChanged -= OnNodeChanged;
            if (Current == this) Current = null;
        }

        void OnNodeChanged(NetworkListEvent<NodeState> change)
        {
            var node = ForestBuilder.Current.Node(change.Value.Id);
            if (node == null) return;
            bool removed = change.Type == NetworkListEvent<NodeState>.EventType.RemoveAt;
            node.Show(removed ? node.Total : change.Value.Left, true);
        }

        void Update()
        {
            if (!IsServer || Time.time < nextRegrowCheck) return;
            nextRegrowCheck = Time.time + 1f;
            playerCount.Value = (byte)NetworkManager.ConnectedClientsIds.Count;
            Regrow();
            if (Time.time < nextRanking) return;
            nextRanking = Time.time + RankPause;
            Rank();
        }

        /// <summary>Xếp lại bảng điểm. Dòng nào không đổi thì không gửi lại.</summary>
        void Rank()
        {
            var best = new List<GamePlayer>(GamePlayer.All);
            best.Sort((a, b) => b.Inventory.Score.CompareTo(a.Inventory.Score));
            int count = Mathf.Min(best.Count, RankRows);
            while (ranks.Count > count) ranks.RemoveAt(ranks.Count - 1);
            for (int i = 0; i < count; i++)
            {
                var row = new RankRow { Id = best[i].OwnerClientId, Name = best[i].DisplayName, Score = best[i].Inventory.Score };
                if (i == ranks.Count) ranks.Add(row);
                else if (!ranks[i].Equals(row)) ranks[i] = row;
            }
        }

        // ------------------------------------------------- trò chuyện

        /// <summary>Gửi một câu tới cả phòng. Chỉ máy chủ gọi. Tên để trống là thông báo của phòng.</summary>
        public void Tell(string playerName, string text) => TellRpc(playerName, text);

        /// <summary>Báo cho cả phòng, ví dụ có người vừa vào. Phòng chưa mở hoặc đang đóng thì bỏ qua.</summary>
        public static void Announce(string text)
        {
            if (Current != null && Current.IsSpawned && !Current.NetworkManager.ShutdownInProgress) Current.Tell("", text);
        }

        [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Server)]
        void TellRpc(string playerName, string text)
        {
            chat.Add(new ChatLine(playerName, text));
            if (chat.Count > KeptLines) chat.RemoveAt(0);
            ChatCount++;
            if (playerName.Length > 0) GameAudio.Play(Sfx.Chat);
        }

        // ------------------------------------------------- chỉ máy chủ gọi

        /// <summary>Lấy bớt đồ khỏi một vật và báo cho mọi máy.</summary>
        public void Take(ResourceNode node, int amount)
        {
            int left = node.Left - amount;
            var state = new NodeState { Id = (ushort)node.Id, Left = (byte)left };
            int index = IndexOf(node.Id);
            if (index < 0) nodes.Add(state);
            else nodes[index] = state;
            if (left <= 0) regrowAt[node.Id] = Now + node.RegrowSeconds;
        }

        void Regrow()
        {
            ready.Clear();
            foreach (var pair in regrowAt)
                if (pair.Value <= Now) ready.Add(pair.Key);

            foreach (int id in ready)
            {
                if (ForestBuilder.Current.Node(id).Blocked) continue; // có người đứng đó thì lần sau xem lại
                regrowAt.Remove(id);
                nodes.RemoveAt(IndexOf(id));
            }
        }

        int IndexOf(int id)
        {
            for (int i = 0; i < nodes.Count; i++)
                if (nodes[i].Id == id) return i;
            return -1;
        }

        /// <summary>Cho thời gian trôi nhanh thêm một đoạn.</summary>
        public void Advance(double seconds) => clockOffset.Value += seconds;
    }
}
