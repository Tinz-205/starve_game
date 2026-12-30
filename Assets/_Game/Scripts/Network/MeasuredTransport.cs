using System;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;

namespace LucDiaMoi.Network
{
    /// <summary>Đường truyền của Unity, thêm việc đếm số byte đã gửi để xem mạng có bị quá tải không.</summary>
    public sealed class MeasuredTransport : UnityTransport
    {
        public long SentBytes { get; private set; }

        public override void Send(ulong clientId, ArraySegment<byte> payload, NetworkDelivery networkDelivery)
        {
            SentBytes += payload.Count;
            base.Send(clientId, payload, networkDelivery);
        }
    }
}
