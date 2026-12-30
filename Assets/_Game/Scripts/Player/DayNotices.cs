using LucDiaMoi.Audio;
using LucDiaMoi.World;
using Unity.Netcode;
using UnityEngine;

namespace LucDiaMoi.Player
{
    /// <summary>Nhắc người chơi khi trời sắp tối và thưởng điểm khi sống qua đêm. Chạy ở máy chủ.</summary>
    public sealed class DayNotices : NetworkBehaviour
    {
        [SerializeField] PlayerStats stats;
        [SerializeField] PlayerInventory inventory;
        [SerializeField] int pointsPerNight = 50;

        bool aliveSinceDusk;

        public override void OnNetworkSpawn()
        {
            if (IsServer) DayNight.Current.PhaseChanged += OnPhase;
        }

        public override void OnNetworkDespawn()
        {
            if (DayNight.Current != null) DayNight.Current.PhaseChanged -= OnPhase;
        }

        void Update() => aliveSinceDusk &= stats.Alive;

        void OnPhase(DayPhase phase)
        {
            switch (phase)
            {
                case DayPhase.Dusk:
                    aliveSinceDusk = stats.Alive;
                    inventory.Say("Trời sắp tối. Gom gỗ và chuẩn bị lửa trại!", Sfx.Danger);
                    break;
                case DayPhase.Night:
                    inventory.Say("Đêm xuống rồi. Ở gần lửa để giữ ấm và tránh sói.");
                    break;
                default:
                    if (!aliveSinceDusk) break;
                    inventory.AddScore(pointsPerNight);
                    inventory.Say($"Bạn đã sống qua đêm! +{pointsPerNight} điểm", Sfx.Good);
                    break;
            }
        }
    }
}
