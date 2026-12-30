using System;
using System.Collections.Generic;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using UnityEngine;

namespace LucDiaMoi.Network
{
    /// <summary>
    /// Tìm phòng trong mạng LAN. Người tìm hét lên "có ai mở phòng không?" bằng tin quảng bá UDP,
    /// máy nào đang mở phòng thì trả lời riêng cho người đó.
    /// </summary>
    public sealed class RoomFinder : MonoBehaviour
    {
        [Serializable]
        public sealed class RoomInfo
        {
            public string id;
            public string name;
            public int players;
            public int max;
            public int port;
            public int version;

            [NonSerialized] public string Address;
            [NonSerialized] public float SeenAt;
        }

        const int Port = 47777;
        const string Question = "LUC-DIA-MOI?";

        UdpClient answering;
        UdpClient searching;
        Func<RoomInfo> describe;
        float nextQuestion;

        readonly List<RoomInfo> rooms = new List<RoomInfo>();
        /// <summary>Những phòng vừa trả lời trong vài giây gần đây.</summary>
        public IReadOnlyList<RoomInfo> Rooms => rooms;

        void OnDisable()
        {
            StopAnswering();
            StopSearching();
        }

        void Update()
        {
            if (answering != null) Answer();
            if (searching != null) Search();
        }

        // ------------------------------------------------- phía mở phòng

        public void StartAnswering(Func<RoomInfo> describeRoom)
        {
            StopAnswering();
            describe = describeRoom;
            try
            {
                answering = new UdpClient(new IPEndPoint(IPAddress.Any, Port));
            }
            catch (SocketException e)
            {
                Debug.LogWarning($"Không mở được cổng {Port} nên máy khác sẽ không tự thấy phòng, vẫn vào được bằng địa chỉ IP. {e.Message}");
            }
        }

        public void StopAnswering()
        {
            answering?.Close();
            answering = null;
        }

        void Answer()
        {
            while (Receive(answering, out string text, out var from))
                if (text == Question) Send(answering, JsonUtility.ToJson(describe()), from);
        }

        // ------------------------------------------------- phía tìm phòng

        public void StartSearching()
        {
            if (searching != null) return;
            rooms.Clear();
            nextQuestion = 0;
            searching = new UdpClient(new IPEndPoint(IPAddress.Any, 0)) { EnableBroadcast = true };
        }

        public void StopSearching()
        {
            searching?.Close();
            searching = null;
            rooms.Clear();
        }

        void Search()
        {
            if (Time.unscaledTime >= nextQuestion)
            {
                nextQuestion = Time.unscaledTime + 1f;
                foreach (var address in BroadcastAddresses()) Send(searching, Question, new IPEndPoint(address, Port));
            }

            while (Receive(searching, out string text, out var from)) Remember(text, from.Address.ToString());
            rooms.RemoveAll(room => Time.unscaledTime - room.SeenAt > 4f);
        }

        void Remember(string text, string address)
        {
            RoomInfo info;
            try { info = JsonUtility.FromJson<RoomInfo>(text); }
            catch (ArgumentException) { return; } // tin của chương trình khác
            if (info == null || string.IsNullOrEmpty(info.id)) return;

            info.Address = address;
            info.SeenAt = Time.unscaledTime;
            int index = rooms.FindIndex(room => room.id == info.id);
            if (index < 0) rooms.Add(info);
            else rooms[index] = info;
        }

        /// <summary>Một máy có thể có vài card mạng (Wi-Fi, dây, máy ảo), nên hỏi trên tất cả.</summary>
        static IEnumerable<IPAddress> BroadcastAddresses()
        {
            yield return IPAddress.Loopback; // phòng mở ngay trên máy này
            yield return IPAddress.Broadcast;
            foreach (var (address, mask) in LocalAddresses())
            {
                var bytes = address.GetAddressBytes();
                var maskBytes = mask.GetAddressBytes();
                for (int i = 0; i < bytes.Length; i++) bytes[i] |= (byte)~maskBytes[i];
                yield return new IPAddress(bytes);
            }
        }

        static List<(IPAddress address, IPAddress mask)> LocalAddresses()
        {
            var result = new List<(IPAddress, IPAddress)>();
            foreach (var card in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (card.OperationalStatus != OperationalStatus.Up || card.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                foreach (var ip in card.GetIPProperties().UnicastAddresses)
                    if (ip.Address.AddressFamily == AddressFamily.InterNetwork && ip.IPv4Mask != null)
                        result.Add((ip.Address, ip.IPv4Mask));
            }
            return result;
        }

        /// <summary>Địa chỉ IP của máy này trong mạng LAN, để đọc cho bạn bè nhập tay.</summary>
        public static string LocalAddress()
        {
            foreach (var card in NetworkInterface.GetAllNetworkInterfaces())
            {
                // Card mạng thật có cổng ra (gateway), còn card ảo thường không có.
                if (card.OperationalStatus != OperationalStatus.Up || card.GetIPProperties().GatewayAddresses.Count == 0) continue;
                foreach (var ip in card.GetIPProperties().UnicastAddresses)
                    if (ip.Address.AddressFamily == AddressFamily.InterNetwork) return ip.Address.ToString();
            }
            return "127.0.0.1";
        }

        // ------------------------------------------------- gửi và nhận

        static void Send(UdpClient socket, string text, IPEndPoint to)
        {
            var data = Encoding.UTF8.GetBytes(text);
            try { socket.Send(data, data.Length, to); }
            catch (SocketException) { } // card mạng này không gửi được, còn các card khác
        }

        static bool Receive(UdpClient socket, out string text, out IPEndPoint from)
        {
            text = null;
            from = new IPEndPoint(IPAddress.Any, 0);
            while (socket.Available > 0)
            {
                try
                {
                    text = Encoding.UTF8.GetString(socket.Receive(ref from));
                    return true;
                }
                catch (SocketException) { } // Windows báo "máy kia không nghe", bỏ qua và đọc tin tiếp theo
            }
            return false;
        }
    }
}
