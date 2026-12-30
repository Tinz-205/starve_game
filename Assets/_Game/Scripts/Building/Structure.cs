using System;
using System.Collections;
using System.Collections.Generic;
using LucDiaMoi.Audio;
using LucDiaMoi.Combat;
using LucDiaMoi.Items;
using LucDiaMoi.Player;
using LucDiaMoi.UI;
using Unity.Netcode;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace LucDiaMoi.Building
{
    /// <summary>
    /// Mọi thứ người chơi đặt xuống: có độ bền, có chủ, bị thú và người lạ phá được.
    /// Cửa, rương, luống đất... là lớp này cộng thêm một lớp riêng cho phần việc của nó.
    /// </summary>
    [NoAutoStaticsCleanup] // lớp này tự dọn biến static khi bị tắt hoặc bị hủy
    public sealed class Structure : NetworkBehaviour, IHittable
    {
        /// <summary>Lớp va chạm của tường, cửa, hàng rào và rương.</summary>
        public const int Layer = 10;
        /// <summary>Mỗi tổ đội đặt được tối đa chừng này công trình, để máy chủ không quá tải.</summary>
        public const int MaxPerTeam = 150;

        const ulong Nobody = ulong.MaxValue;
        const float WeaponShare = .5f;  // vũ khí chỉ gây nửa sát thương lên công trình

        static readonly List<Structure> all = new List<Structure>();
        static readonly RaycastHit2D[] rayHits = new RaycastHit2D[8];

        [Tooltip("Món đồ đã đặt ra công trình này. Tháo ra thì nhận lại món đó.")]
        [SerializeField] ItemData item;
        [SerializeField, Min(1)] int maxHealth = 100;
        [Tooltip("Thú cào cắn thì chịu bao nhiêu phần sát thương. Thuyền chịu trọn.")]
        [SerializeField, Range(0, 1)] float animalShare = .35f;
        [Tooltip("Cao quá đầu thì không đánh xuyên qua được. Hàng rào và rương thì thấp.")]
        [SerializeField] bool tall;

        /// <summary>Tường và cửa: thú không cắn xuyên qua được, và có bóng râm.</summary>
        public bool Tall => tall;
        [SerializeField] SpriteRenderer body;
        [Tooltip("Cả thanh độ bền, chỉ hiện một lúc sau khi bị đánh.")]
        [SerializeField] GameObject healthBar;
        [SerializeField] Transform healthLeft;

        static readonly Color HitColor = new Color(1f, .62f, .55f);

        readonly NetworkVariable<ushort> health = new NetworkVariable<ushort>();
        readonly NetworkVariable<ulong> builder = new NetworkVariable<ulong>(Nobody);
        float showBarUntil;

        public ItemData Item => item;
        public int Health => health.Value;
        public bool CanBeHit => IsSpawned && health.Value > 0;
        /// <summary>Người đặt đã rời phòng mà không còn đồng đội nào, nên giờ là đồ vô chủ, ai cũng dùng được.</summary>
        public bool Ownerless => builder.Value == Nobody;
        /// <summary>Giữa thân công trình, để đo khoảng cách.</summary>
        public Vector2 Center => (Vector2)transform.position + Vector2.up * (item.onGrid ? .5f : .3f);

        /// <summary>Chỉ phát ra ở máy chủ, ngay trước khi bị phá hủy.</summary>
        public event Action Collapsing;

        void OnEnable()
        {
            all.Add(this);
            healthBar.SetActive(false);
        }

        void OnDisable() => all.Remove(this);

        public override void OnNetworkSpawn()
        {
            if (IsServer) health.Value = (ushort)maxHealth;
        }

        /// <summary>Chỉ máy chủ gọi, ngay sau khi đặt.</summary>
        public void Claim(ulong clientId) => builder.Value = clientId;

        public bool BelongsTo(GamePlayer player) => !Ownerless && player.Team.IsFriend(builder.Value);
        public bool UsableBy(GamePlayer player) => Ownerless || BelongsTo(player);

        // ------------------------------------------------- bị đánh

        public void TakeHit(int damage, Vector2 push, GamePlayer attacker, string reason)
        {
            // Đánh trúng nhà mình thì không sao. Muốn bỏ đi thì cầm rìu bấm chuột phải để tháo.
            if (!CanBeHit || (attacker != null && BelongsTo(attacker))) return;
            damage = Mathf.Max(1, Mathf.RoundToInt(damage * (attacker != null ? WeaponShare : animalShare)));
            health.Value = (ushort)Mathf.Max(0, health.Value - damage);
            WasHitRpc((ushort)damage, health.Value == 0);
            if (health.Value > 0) return;

            Collapsing?.Invoke();
            NetworkObject.Despawn();
            if (attacker != null) attacker.Inventory.Say($"Đã phá {item.displayName.ToLower()}");
        }

        /// <summary>Công trình đứng yên nên không có gì để làm chậm.</summary>
        public void Slow(float seconds) { }

        [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Server)]
        void WasHitRpc(ushort damage, bool broken)
        {
            GameAudio.Play(broken ? Sfx.BuildBreak : Sfx.BuildHit, Center);
            showBarUntil = Time.time + 5f;
            StopAllCoroutines();
            StartCoroutine(Flash());
            if (HitNumbers.Current != null) HitNumbers.Current.Show(Center + Vector2.up * .6f, damage, false);
        }

        IEnumerator Flash()
        {
            body.color = HitColor;
            yield return new WaitForSeconds(.12f);
            body.color = Color.white;
            healthBar.SetActive(true);
            while (Time.time < showBarUntil)
            {
                healthLeft.localScale = new Vector3(Mathf.Ceil(20f * health.Value / maxHealth) / 4f, healthLeft.localScale.y, 1); // hình gốc rộng 4 pixel
                yield return new WaitForSeconds(.1f);
            }
            healthBar.SetActive(false);
        }

        /// <summary>Chủ nhà tháo ra. Còn trên nửa độ bền thì lấy lại được món đồ. Chỉ máy chủ gọi.</summary>
        public void Dismantle(GamePlayer player)
        {
            if (TryGetComponent(out Chest chest) && !chest.Content.IsEmpty)
            {
                player.Inventory.Say("Lấy hết đồ trong rương ra đã", Sfx.Fail);
                return;
            }
            string itemName = item.displayName.ToLower();
            if (health.Value * 2 >= maxHealth)
            {
                if (player.Inventory.Bag.Add(item, 1) > 0)
                {
                    player.Inventory.Say("Túi đầy rồi", Sfx.Fail);
                    return;
                }
                player.Inventory.Say($"Đã tháo {itemName}", Sfx.BuildBreak);
            }
            else player.Inventory.Say($"Đã bỏ {itemName}, hỏng quá nên không lấy lại được", Sfx.BuildBreak);
            NetworkObject.Despawn();
        }

        // ------------------------------------------------- hỏi về các công trình

        /// <summary>Người này rời phòng thì nhà cửa về tay đồng đội, không có ai thì thành vô chủ. Chỉ máy chủ gọi.</summary>
        public static void PassOn(ulong from, ulong? to)
        {
            foreach (var structure in all)
                if (structure.IsSpawned && structure.builder.Value == from) structure.builder.Value = to ?? Nobody;
        }

        /// <summary>Tổ đội của người này đã đặt bao nhiêu công trình.</summary>
        public static int CountFor(GamePlayer player)
        {
            int count = 0;
            foreach (var structure in all)
                if (structure.BelongsTo(player)) count++;
            return count;
        }

        public static bool AnyNear(Vector2 position, float radius)
        {
            foreach (var structure in all)
                if (Vector2.Distance(position, structure.transform.position) < radius) return true;
            return false;
        }

        /// <summary>Công trình đầu tiên chắn giữa hai điểm, không có thì trả về null.</summary>
        /// <param name="tallOnly">Chỉ tính tường và cửa, bỏ qua những thứ thấp.</param>
        public static Structure Between(Vector2 from, Vector2 to, bool tallOnly)
        {
            var filter = new ContactFilter2D { useTriggers = false, useLayerMask = true, layerMask = 1 << Layer };
            int count = Physics2D.Linecast(from, to, filter, rayHits);
            for (int i = 0; i < count; i++) // đã xếp từ gần tới xa
                if (rayHits[i].collider.TryGetComponent(out Structure structure) && (structure.tall || !tallOnly)) return structure;
            return null;
        }
    }
}
