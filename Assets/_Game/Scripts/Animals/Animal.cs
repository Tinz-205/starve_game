using System;
using System.Collections.Generic;
using LucDiaMoi.Audio;
using LucDiaMoi.Combat;
using LucDiaMoi.Player;
using LucDiaMoi.UI;
using Unity.Netcode;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace LucDiaMoi.Animals
{
    /// <summary>Dáng của con thú. Số này được đưa thẳng vào Animator, nên thứ tự phải khớp với các ô trong Animator.</summary>
    public enum Pose : byte { Idle, Walk, Ready, Strike, Hide, Dead }

    /// <summary>
    /// Một con thú trong thế giới chung: máu, dáng, hướng nhìn, và chuyện gì xảy ra khi nó bị hạ.
    /// Suy nghĩ nằm ở <see cref="AnimalBrain"/>, chỉ chạy trên máy chủ. Hình ảnh nằm ở <see cref="AnimalLook"/>, chạy trên mọi máy.
    /// </summary>
    [NoAutoStaticsCleanup] // lớp này tự dọn biến static khi bị tắt hoặc bị hủy
    public sealed class Animal : NetworkBehaviour, IHittable
    {
        const float VanishSeconds = .6f;

        static readonly List<Animal> all = new List<Animal>();

        [SerializeField] AnimalData data;
        [SerializeField] AnimalBrain brain;
        [SerializeField] AnimalMotor motor;

        readonly NetworkVariable<ushort> health = new NetworkVariable<ushort>();
        readonly NetworkVariable<Pose> pose = new NetworkVariable<Pose>();
        readonly NetworkVariable<bool> facesLeft = new NetworkVariable<bool>();

        public static IReadOnlyList<Animal> All => all;

        public AnimalData Data => data;
        public AnimalBrain Brain => brain;
        public float FeetRadius => motor.FeetRadius;
        public Pose Pose { get => pose.Value; set => pose.Value = value; }
        public bool FacesLeft { get => facesLeft.Value; set => facesLeft.Value = value; }
        public float HealthShare => (float)health.Value / data.health;
        public bool Dead => pose.Value == Pose.Dead;
        public bool CanBeHit => IsSpawned && !Dead && !Buried;
        /// <summary>Đang vùi mình dưới cát.</summary>
        public bool Buried => data.burrows && pose.Value == Pose.Hide;

        /// <summary>Phát ra trên mọi máy khi con thú trúng đòn.</summary>
        public event Action WasHit;
        /// <summary>Đang bị làm chậm thì hình ngả xanh. Đúng trên mọi máy.</summary>
        public bool Slowed => Time.time < slowUntil;
        /// <summary>Chỉ phát ra ở máy chủ.</summary>
        public event Action<Animal> Fell;

        readonly HashSet<GamePlayer> hunters = new HashSet<GamePlayer>(); // những người đã đánh trúng nó, chỉ máy chủ biết
        float slowUntil;

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        public override void OnNetworkSpawn()
        {
            if (IsServer) health.Value = (ushort)data.health;
            // Máy khách chỉ vẽ con thú theo vị trí nhận được, không cần tính va chạm cho nó.
            GetComponent<Rigidbody2D>().simulated = IsServer;
            brain.enabled = motor.enabled = IsServer;
        }

        public void Heal()
        {
            health.Value = (ushort)data.health;
            hunters.Clear();
        }

        public void TakeHit(int damage, Vector2 push, GamePlayer attacker, string reason)
        {
            if (!CanBeHit) return;
            health.Value = (ushort)Mathf.Max(0, health.Value - damage);
            if (attacker != null) hunters.Add(attacker);
            WasHitRpc((ushort)damage);
            if (health.Value > 0) brain.OnHit(attacker, push);
            else Fall(attacker);
        }

        [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Server)]
        void WasHitRpc(ushort damage)
        {
            WasHit?.Invoke();
            GameAudio.Play(Sfx.Hit, transform.position);
            if (HitNumbers.Current != null) HitNumbers.Current.Show((Vector2)transform.position + Vector2.up * 1.2f, damage, false);
        }

        public void Slow(float seconds)
        {
            if (CanBeHit) SlowRpc(seconds);
        }

        [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Server)]
        void SlowRpc(float seconds) => slowUntil = Time.time + seconds;

        /// <summary>Hết máu: người hạ nhận thịt, da và điểm (với trùm thì mọi người góp sức đều nhận), còn con thú mờ dần rồi biến mất.</summary>
        void Fall(GamePlayer attacker)
        {
            Pose = Pose.Dead;
            motor.Stop();
            foreach (var part in GetComponents<Collider2D>()) part.enabled = false;
            if (data.boss)
            {
                foreach (var hunter in hunters)
                    if (hunter != null && hunter.IsSpawned && hunter.Stats.Alive) Reward(hunter);
            }
            else if (attacker != null) Reward(attacker);
            Fell?.Invoke(this);
            Invoke(nameof(Vanish), VanishSeconds);
        }

        void Reward(GamePlayer hunter)
        {
            foreach (var loot in data.loot)
            {
                int count = UnityEngine.Random.Range(loot.min, loot.max + 1);
                if (count > 0) hunter.Inventory.Receive(loot.item, count);
            }
            hunter.Inventory.AddScore(data.points);
            hunter.Inventory.Say($"Hạ được {data.displayName.ToLower()}, +{data.points} điểm", Sfx.Pickup);
        }

        /// <summary>Chỉ máy chủ gọi.</summary>
        public void Vanish()
        {
            if (IsSpawned) NetworkObject.Despawn();
        }
    }
}
