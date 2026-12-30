using LucDiaMoi.World;
using UnityEngine;

namespace LucDiaMoi.Player
{
    /// <summary>Phả ra làn hơi trắng khi đứng ở vùng tuyết.</summary>
    [RequireComponent(typeof(ParticleSystem))]
    public sealed class ColdBreath : MonoBehaviour
    {
        [SerializeField] PlayerStats stats;
        [SerializeField] PlayerSprite sprite;
        [Tooltip("Số giây giữa hai hơi thở.")]
        [SerializeField] float pause = 1.8f;

        ParticleSystem puff;
        float next;

        void Awake() => puff = GetComponent<ParticleSystem>();

        void Update()
        {
            if (Time.time < next) return;
            next = Time.time + pause;
            if (!stats.IsSpawned || !stats.Alive || sprite.LooksUp || ForestBuilder.Current.ZoneAt(transform.position) != Zone.Snow) return;
            puff.Emit(4);
        }
    }
}
