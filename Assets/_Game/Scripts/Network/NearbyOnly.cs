using Unity.Netcode;
using UnityEngine;

namespace LucDiaMoi.Network
{
    /// <summary>
    /// Gắn vào vật nào thì vật đó chỉ được gửi cho những người chơi đứng gần.
    /// Nhờ vậy 40 người rải khắp bản đồ không phải nhận dữ liệu của nhau.
    /// Chỉ máy chủ làm việc này. Trên máy khách, vật ở xa tự biến mất và hiện lại khi tới gần.
    /// </summary>
    public sealed class NearbyOnly : NetworkBehaviour
    {
        const float CheckSeconds = .25f;

        [Tooltip("Vào trong bán kính này thì bắt đầu thấy, tính bằng ô.")]
        [SerializeField] float showRadius = 24f;
        [Tooltip("Ra khỏi bán kính này mới thôi thấy. Lớn hơn một chút để người đi dọc ranh giới không bị ẩn hiện liên tục.")]
        [SerializeField] float hideRadius = 28f;

        float nextCheck;

        // Thư viện mạng hỏi câu này khi vật vừa xuất hiện và khi có người mới vào phòng.
        void Awake() => GetComponent<NetworkObject>().CheckObjectVisibility = clientId => IsWithin(clientId, showRadius);

        public override void OnNetworkSpawn() => nextCheck = Time.time + Random.value * CheckSeconds; // rải đều, không dồn vào một khung hình

        void Update()
        {
            if (!IsSpawned || !IsServer || Time.time < nextCheck) return;
            nextCheck = Time.time + CheckSeconds;

            foreach (ulong clientId in NetworkManager.ConnectedClientsIds)
            {
                if (clientId == NetworkManager.ServerClientId) continue; // máy chủ luôn biết mọi thứ
                bool visible = NetworkObject.IsNetworkVisibleTo(clientId);
                if (!visible && IsWithin(clientId, showRadius)) NetworkObject.NetworkShow(clientId);
                else if (visible && !IsWithin(clientId, hideRadius)) NetworkObject.NetworkHide(clientId);
            }
        }

        bool IsWithin(ulong clientId, float radius)
        {
            if (clientId == NetworkManager.ServerClientId || (NetworkObject.IsPlayerObject && clientId == OwnerClientId)) return true;
            if (!NetworkManager.ConnectedClients.TryGetValue(clientId, out var client) || client.PlayerObject == null) return false;
            return ((Vector2)(client.PlayerObject.transform.position - transform.position)).sqrMagnitude <= radius * radius;
        }
    }
}
