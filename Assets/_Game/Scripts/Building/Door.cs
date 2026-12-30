using System.Collections.Generic;
using LucDiaMoi.Audio;
using LucDiaMoi.Player;
using Unity.Netcode;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace LucDiaMoi.Building
{
    /// <summary>Cửa: chủ nhà và đồng đội bấm E để mở hoặc đóng. Người lạ và thú phải phá.</summary>
    [NoAutoStaticsCleanup] // lớp này tự dọn biến static khi bị tắt hoặc bị hủy
    public sealed class Door : NetworkBehaviour
    {
        static readonly List<Door> all = new List<Door>();
        static readonly Collider2D[] inside = new Collider2D[1];

        [SerializeField] Structure structure;
        [SerializeField] SpriteRenderer body;
        [SerializeField] Collider2D solid;
        [SerializeField] Sprite closedSprite;
        [SerializeField] Sprite openSprite;

        readonly NetworkVariable<bool> open = new NetworkVariable<bool>();

        public static IReadOnlyList<Door> All => all;
        public Structure Structure => structure;
        public bool IsOpen => open.Value;

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        public override void OnNetworkSpawn()
        {
            open.OnValueChanged += OnChanged;
            Show(open.Value);
        }

        public override void OnNetworkDespawn() => open.OnValueChanged -= OnChanged;

        void OnChanged(bool before, bool now)
        {
            Show(now);
            GameAudio.Play(now ? Sfx.DoorOpen : Sfx.DoorClose, structure.Center);
        }

        void Show(bool isOpen)
        {
            body.sprite = isOpen ? openSprite : closedSprite;
            solid.isTrigger = isOpen; // mở ra thì đi qua được, nhưng vẫn đánh trúng được
        }

        /// <summary>Chỉ máy chủ gọi.</summary>
        public void Toggle(GamePlayer player)
        {
            if (!structure.UsableBy(player))
            {
                player.Inventory.Say("Cửa này của người khác", Sfx.Fail);
                return;
            }
            var filter = new ContactFilter2D { useTriggers = false };
            if (open.Value && Physics2D.OverlapBox(structure.Center, Vector2.one * .9f, 0, filter, inside) > 0)
            {
                player.Inventory.Say("Có ai đang đứng ở cửa", Sfx.Fail);
                return;
            }
            open.Value = !open.Value;
        }
    }
}
