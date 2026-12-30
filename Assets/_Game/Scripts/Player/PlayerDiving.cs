using LucDiaMoi.World;
using Unity.Netcode;
using UnityEngine;

namespace LucDiaMoi.Player
{
    /// <summary>
    /// Lặn xuống và ngoi lên bằng phím cách, chỉ ở nước sâu. Dưới nước mới lấy được trai ngọc.
    /// Người chơi tự quyết định lúc nào lặn, còn hơi thở thì máy chủ tính trong PlayerStats.
    /// </summary>
    public sealed class PlayerDiving : NetworkBehaviour
    {
        [SerializeField] PlayerStats stats;
        [SerializeField] PlayerBoat boat;
        [SerializeField] WaterLook water;
        [Tooltip("Thân và món đang cầm, giấu đi khi đang lặn.")]
        [SerializeField] GameObject person;
        [Tooltip("Bóng người mờ dưới mặt nước.")]
        [SerializeField] SpriteRenderer silhouette;
        [SerializeField] Sprite[] silhouetteFrames;

        readonly NetworkVariable<bool> under = new NetworkVariable<bool>(false, writePerm: NetworkVariableWritePermission.Owner);

        /// <summary>Lặn được khi đang bơi ở nước sâu và không ngồi thuyền.</summary>
        public bool CanDive => IsSpawned && stats.Alive && boat.Current == null && ForestBuilder.Current.GroundAt(transform.position) == Ground.Deep;
        public bool IsUnder => under.Value && CanDive;

        /// <summary>Lặn xuống hoặc ngoi lên. Chỉ gọi trên máy của chính người đó.</summary>
        public void SetUnder(bool value) => under.Value = value && CanDive;

        void Update()
        {
            if (!IsSpawned || !IsOwner) return;
            if (GameKeys.Board != null && GameKeys.Board.spaceKey.wasPressedThisFrame) SetUnder(!under.Value);
            else if (under.Value && !CanDive) under.Value = false; // vào chỗ nông thì tự đứng lên
        }

        void LateUpdate()
        {
            bool hidden = IsUnder;
            if (person.activeSelf == hidden) person.SetActive(!hidden);
            water.Submerged = hidden;
            silhouette.enabled = hidden;
            if (hidden) silhouette.sprite = silhouetteFrames[(int)(Time.time * 2.5f) % silhouetteFrames.Length];
        }
    }
}
