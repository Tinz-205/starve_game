using LucDiaMoi.Animals;
using LucDiaMoi.Player;
using Unity.Netcode;
using UnityEngine;

namespace LucDiaMoi.Building
{
    /// <summary>Hàng rào gai: người lạ và thú chạm vào thì bị đâm. Chủ nhà và đồng đội thì không sao. Chỉ máy chủ tính.</summary>
    public sealed class Thorns : NetworkBehaviour
    {
        const float CheckSeconds = .25f;

        [SerializeField] Structure structure;
        [SerializeField] int damage = 8;
        [Tooltip("Đâm xong một lần thì nghỉ chừng này giây.")]
        [SerializeField] float pauseSeconds = 1f;

        float nextCheck;

        void Update()
        {
            if (!IsSpawned || !IsServer || Time.time < nextCheck) return;
            nextCheck = Time.time + CheckSeconds;

            bool pricked = false;
            foreach (var player in GamePlayer.All)
            {
                if (!player.Combat.CanBeHit || !Touches(player.transform.position, .45f) || structure.BelongsTo(player)) continue;
                player.Combat.TakeHit(damage, Away(player.transform.position), null, "bị gai đâm");
                pricked = true;
            }
            foreach (var animal in Animal.All)
            {
                if (!animal.CanBeHit || !Touches(animal.transform.position, animal.FeetRadius + .2f)) continue;
                animal.TakeHit(damage, Away(animal.transform.position), null, "");
                pricked = true;
                break; // con thú có thể vừa bị hạ, danh sách đã đổi thì dừng ở đây
            }
            if (pricked) nextCheck = Time.time + pauseSeconds;
        }

        /// <summary>Khoảng cách từ chân tới mép của ô đất có hàng rào.</summary>
        bool Touches(Vector2 feet, float distance)
        {
            var away = feet - structure.Center;
            var outside = new Vector2(Mathf.Max(0, Mathf.Abs(away.x) - .5f), Mathf.Max(0, Mathf.Abs(away.y) - .5f));
            return outside.sqrMagnitude <= distance * distance;
        }

        Vector2 Away(Vector2 from) => (from - structure.Center).normalized * 4f;
    }
}
