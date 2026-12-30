using LucDiaMoi.Network;
using Unity.Netcode;
using UnityEngine;

namespace LucDiaMoi.Player
{
    /// <summary>Gửi lời nhắn của người chơi lên máy chủ. Máy chủ kiểm tra rồi phát cho cả phòng.</summary>
    public sealed class PlayerChat : NetworkBehaviour
    {
        public const int MaxLength = 80;

        [SerializeField] GamePlayer player;
        [Tooltip("Gửi nhanh hơn chừng này giây một câu thì bị bỏ qua, để không ai làm trôi hết khung chat.")]
        [SerializeField] float pauseSeconds = .5f;

        float readyAt;

        public void Send(string text)
        {
            text = text.Trim();
            if (text.Length > 0) SendRpc(text.Length > MaxLength ? text.Substring(0, MaxLength) : text);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void SendRpc(string text)
        {
            if (Time.time < readyAt) return;
            readyAt = Time.time + pauseSeconds;
            text = text.Trim();
            if (text.Length == 0 || text.Length > MaxLength) return;
            Room.Current.Tell(player.DisplayName, text);
        }
    }
}
