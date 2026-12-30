using System.Collections;
using LucDiaMoi.Player;
using LucDiaMoi.World;
using Unity.Netcode;
using UnityEngine;

namespace LucDiaMoi.Animals
{
    /// <summary>
    /// Hai chiêu của Khổng lồ nham thạch, ngoài cú đập ở gần:
    /// ném đá vào chỗ từng người đang đứng, và khi còn nửa máu thì cho lửa phụt lên thành từng vòng quanh mình.
    /// Chiêu nào cũng báo trước bằng vòng đỏ trên mặt đất, nên người chơi nhìn đất mà né được.
    /// Máy chủ chọn chỗ và trừ máu, mọi máy cùng vẽ vòng đỏ.
    /// </summary>
    public sealed class GiantAttacks : NetworkBehaviour
    {
        [SerializeField] Animal animal;
        [SerializeField] DangerZone warning;

        [Header("Ném đá")]
        [SerializeField] int rockDamage = 25;
        [SerializeField] float rockDelay = 1.25f;
        [SerializeField] float throwDistance = 17f;
        [Tooltip("Mỗi lần ném tối đa bao nhiêu hòn, chia cho những người ở gần.")]
        [SerializeField] int rocksPerThrow = 5;

        [Header("Vòng lửa, chỉ khi còn dưới nửa máu")]
        [SerializeField] int flameDamage = 20;
        [SerializeField] float flameDelay = 1.1f;

        [Header("Chung")]
        [Tooltip("Vòng đỏ của đá và lửa rộng bao nhiêu ô, tính từ giữa.")]
        [SerializeField] float smallRadius = 1.5f;
        [SerializeField] float burnSeconds = 3f;
        [Tooltip("Nghỉ bao lâu giữa hai chiêu, lúc còn nhiều máu và lúc nổi giận.")]
        [SerializeField] float calmPause = 7f;
        [SerializeField] float angryPause = 4.5f;

        float nextSpecial;
        bool flamesNext;

        bool Furious => animal.HealthShare < .5f;

        // ------------------------------------------------- chỉ máy chủ gọi

        /// <summary>Tới lúc ra chiêu thì bắt đầu và cho biết phải đứng giơ tay bao lâu.</summary>
        public bool TryBegin(float distance, out float seconds)
        {
            seconds = 0;
            if (Time.time < nextSpecial) return false;
            nextSpecial = Time.time + (Furious ? angryPause : calmPause);

            if (Furious && flamesNext)
            {
                flamesNext = false;
                seconds = flameDelay;
                RingOfFire(3.6f, 7, flameDelay);
                RingOfFire(6.8f, 12, flameDelay + .55f);
                RingOfFire(10f, 17, flameDelay + 1.1f);
                return true;
            }
            flamesNext = true;
            seconds = rockDelay * .6f;
            ThrowRocks();
            return true;
        }

        /// <summary>Báo trước cú đập quanh chân nó.</summary>
        public void WarnAround(float radius, float delay) => WarnRpc(transform.position, radius, delay, false);

        void ThrowRocks()
        {
            int left = rocksPerThrow;
            while (left > 0)
            {
                bool anyone = false;
                foreach (var player in GamePlayer.All)
                {
                    if (left == 0 || !player.Stats.Alive || Vector2.Distance(player.transform.position, transform.position) > throwDistance) continue;
                    // Hòn đầu rơi đúng chỗ đang đứng, những hòn sau rơi quanh đó để người chơi phải chọn hướng chạy.
                    var spot = (Vector2)player.transform.position + (left == rocksPerThrow ? Vector2.zero : Random.insideUnitCircle * 3.5f);
                    StartCoroutine(Land(spot, rockDamage, rockDelay + (rocksPerThrow - left) * .12f, true, "trúng đá của khổng lồ nham thạch"));
                    left--;
                    anyone = true;
                }
                if (!anyone) return;
            }
        }

        void RingOfFire(float radius, int count, float delay)
        {
            float turn = Random.value * Mathf.PI * 2f;
            for (int i = 0; i < count; i++)
            {
                float angle = turn + i * Mathf.PI * 2f / count;
                var spot = (Vector2)transform.position + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                if (ForestBuilder.Current.Bounds.Contains(spot)) StartCoroutine(Land(spot, flameDamage, delay, false, "bị lửa của khổng lồ nham thạch thiêu"));
            }
        }

        IEnumerator Land(Vector2 spot, int damage, float delay, bool rock, string reason)
        {
            WarnRpc(spot, smallRadius, delay, rock);
            yield return new WaitForSeconds(delay);
            if (animal.Dead) yield break;
            foreach (var player in GamePlayer.All)
            {
                Vector2 way = (Vector2)player.transform.position - spot;
                if (!player.Combat.CanBeHit || way.magnitude > smallRadius) continue;
                player.Combat.TakeHit(damage, way.normalized * 6f, null, reason);
                player.Stats.Burn(burnSeconds);
            }
        }

        // ------------------------------------------------- mọi máy

        [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Server)]
        void WarnRpc(Vector2 spot, float radius, float delay, bool rock) =>
            Instantiate(warning, spot, Quaternion.identity).Show(radius, delay, rock);
    }
}
