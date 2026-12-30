using System;
using LucDiaMoi.Audio;
using LucDiaMoi.Combat;
using LucDiaMoi.UI;
using Unity.Netcode;
using UnityEngine;

namespace LucDiaMoi.Player
{
    /// <summary>
    /// Nhân vật trúng đòn của thú hoặc của người khác. Máy chủ trừ giáp và máu,
    /// rồi báo cho mọi máy ở gần để cùng thấy nhân vật chớp đỏ.
    /// </summary>
    public sealed class PlayerCombat : NetworkBehaviour, IHittable
    {
        [SerializeField] PlayerStats stats;
        [SerializeField] PlayerInventory inventory;
        [SerializeField] PlayerMovement movement;
        [SerializeField] SpriteRenderer body;
        [SerializeField] PlayerBoat boat;

        static readonly Color HitColor = new Color(1f, .42f, .38f);

        static readonly Color ColdColor = new Color(.6f, .82f, 1f);
        static readonly Color PoisonColor = new Color(.66f, 1f, .56f);
        static readonly Color BurnColor = new Color(1f, .7f, .45f);

        float flashUntil, slowUntil;

        public bool CanBeHit => IsSpawned && stats.Alive;

        /// <summary>Phát ra trên mọi máy, kèm số máu vừa mất.</summary>
        public event Action<int> WasHit;

        public void TakeHit(int damage, Vector2 push, GamePlayer attacker, string reason)
        {
            if (!CanBeHit || (attacker != null && attacker.Team.IsFriend(OwnerClientId))) return; // đồng đội không đánh trúng nhau
            if (attacker == null && boat.Current != null)
            {
                boat.Current.Structure.TakeHit(damage, push, null, reason); // thú biển húc thuyền trước đã
                return;
            }
            float armor = inventory.Worn != null ? inventory.Worn.armor : 0;
            int hurt = Mathf.Max(1, Mathf.RoundToInt(damage * (1f - armor)));
            WasHitRpc((byte)Mathf.Min(hurt, 255), push);
            stats.Hurt(hurt, reason);
            if (!stats.Alive && attacker != null) attacker.Inventory.Say($"Bạn đã hạ {GetComponent<GamePlayer>().DisplayName}", Sfx.Good);
        }

        [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Server)]
        void WasHitRpc(byte damage, Vector2 push)
        {
            flashUntil = Time.time + .15f;
            if (IsOwner) movement.Push(push); // mỗi máy tự lo bước chân của nhân vật mình
            WasHit?.Invoke(damage);
            GameAudio.Play(Sfx.Hit, transform.position);
            GameAudio.Play(Sfx.Hurt, transform.position, IsOwner ? 1f : .6f);
            if (HitNumbers.Current != null) HitNumbers.Current.Show((Vector2)transform.position + Vector2.up * 1.6f, damage, true);
        }

        public void Slow(float seconds)
        {
            if (CanBeHit) SlowRpc(seconds);
        }

        [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Server)]
        void SlowRpc(float seconds)
        {
            slowUntil = Time.time + seconds;
            if (IsOwner) movement.SlowDown(seconds);
        }

        void LateUpdate()
        {
            if (Time.time < flashUntil) body.color = HitColor;
            else if (stats.Ailment != Ailment.None && Time.time % .5f < .3f) body.color = stats.Ailment == Ailment.Burning ? BurnColor : PoisonColor;
            else body.color = Time.time < slowUntil ? ColdColor : Color.white;
        }
    }
}
