using System.Collections.Generic;
using LucDiaMoi.Audio;
using LucDiaMoi.Building;
using LucDiaMoi.Network;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LucDiaMoi.Player
{
    /// <summary>
    /// Tổ đội tối đa 3 người. Bấm F khi trỏ vào ai đó để mời, người kia bấm F để nhận lời.
    /// Đồng đội không đánh trúng nhau, dùng chung cửa và rương, và luôn thấy máu và vị trí của nhau.
    /// Danh sách thật nằm ở máy chủ. Mỗi máy chỉ nhận thông tin về đồng đội của chính mình.
    /// </summary>
    public sealed class PlayerTeam : NetworkBehaviour
    {
        public const int MaxSize = 3;

        const float InviteReach = 8f;
        const float InviteSeconds = 15f;
        const float ShareSeconds = .25f;

        [SerializeField] GamePlayer player;

        NetworkList<MateInfo> mates;

        // Chỉ máy chủ dùng. Mọi thành viên cùng trỏ tới một danh sách. Null là đang chơi một mình.
        List<PlayerTeam> team;
        PlayerTeam invitedBy;
        float inviteEnds, nextShare;

        /// <summary>Đồng đội của mình, không tính mình. Chỉ có trên máy của chính người đó và trên máy chủ.</summary>
        public NetworkList<MateInfo> Mates => mates;

        void Awake() => mates = new NetworkList<MateInfo>(null, NetworkVariableReadPermission.Owner);

        public override void OnNetworkDespawn()
        {
            if (!IsServer || NetworkManager.ShutdownInProgress) return;
            var heir = team?.Find(member => member != this);
            Leave($"{player.DisplayName} đã rời phòng");
            Structure.PassOn(OwnerClientId, heir != null ? heir.OwnerClientId : (ulong?)null);
        }

        /// <summary>Là chính mình hoặc đồng đội. Hỏi được trên máy của người đó và trên máy chủ.</summary>
        public bool IsFriend(ulong clientId)
        {
            if (clientId == OwnerClientId) return true;
            if (IsServer) return team != null && team.Exists(member => member.OwnerClientId == clientId);
            foreach (var mate in mates)
                if (mate.Id == clientId) return true;
            return false;
        }

        void Update()
        {
            if (!IsSpawned) return;
            if (IsServer && Time.time >= nextShare)
            {
                nextShare = Time.time + ShareSeconds;
                ShareMates();
            }
            if (IsOwner && player.Stats.Alive && GameKeys.Board != null && GameKeys.Board.fKey.wasPressedThisFrame) PressF();
        }

        /// <summary>Gửi cho chủ nhân vật này máu và vị trí của đồng đội, kể cả khi họ ở rất xa.</summary>
        void ShareMates()
        {
            int index = 0;
            if (team != null)
                foreach (var member in team)
                {
                    if (member == this) continue;
                    var info = member.Describe();
                    if (index == mates.Count) mates.Add(info);
                    else if (!mates[index].Equals(info)) mates[index] = info;
                    index++;
                }
            while (mates.Count > index) mates.RemoveAt(mates.Count - 1);
        }

        MateInfo Describe() => new MateInfo
        {
            Id = OwnerClientId, Name = new FixedString64Bytes(player.DisplayName), Health = (byte)player.Stats.Health,
            X = (ushort)Mathf.Max(0, transform.position.x), Y = (ushort)Mathf.Max(0, transform.position.y)
        };

        // ------------------------------------------------- người chơi bấm F

        void PressF()
        {
            var target = Pointed();
            AskRpc(target != null ? target.OwnerClientId : OwnerClientId);
        }

        /// <summary>Người lạ đứng gần con trỏ chuột nhất, trong tầm nói chuyện.</summary>
        GamePlayer Pointed()
        {
            Vector2 aim = Camera.main.ScreenToWorldPoint(Mouse.current != null ? (Vector3)Mouse.current.position.ReadValue() : Vector3.zero);
            GamePlayer best = null;
            float closest = float.MaxValue;
            foreach (var other in GamePlayer.All)
            {
                if (IsFriend(other.OwnerClientId) || !other.Stats.Alive) continue;
                if (Vector2.Distance(other.transform.position, transform.position) > InviteReach) continue;
                float distance = Vector2.Distance((Vector2)other.transform.position + Vector2.up * .7f, aim);
                if (distance >= closest) continue;
                closest = distance;
                best = other;
            }
            return best;
        }

        /// <summary>Đang có lời mời thì nhận lời, không thì mời người được trỏ vào. Mã của chính mình nghĩa là không trỏ vào ai.</summary>
        public void Ask(ulong targetId) => AskRpc(targetId);
        public void AskToLeave() => LeaveRpc();

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void AskRpc(ulong targetId)
        {
            if (invitedBy != null && invitedBy.IsSpawned && Time.time < inviteEnds) Accept();
            else if (targetId == OwnerClientId) player.Inventory.Say("Lại gần một người rồi bấm F để mời vào tổ đội");
            else Invite(targetId);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void LeaveRpc()
        {
            if (team == null) return;
            Leave($"{player.DisplayName} đã rời tổ đội");
            player.Inventory.Say("Bạn đã rời tổ đội");
        }

        // ------------------------------------------------- chỉ máy chủ

        void Invite(ulong targetId)
        {
            GamePlayer target = null;
            foreach (var other in GamePlayer.All)
                if (other.OwnerClientId == targetId) target = other;
            if (target == null || Vector2.Distance(target.transform.position, transform.position) > InviteReach + 1f) return;

            if (team != null && team.Count >= MaxSize) player.Inventory.Say($"Tổ đội đã đủ {MaxSize} người");
            else if (target.Team.team != null) player.Inventory.Say($"{target.DisplayName} đang ở trong một tổ đội khác");
            else
            {
                target.Team.invitedBy = this;
                target.Team.inviteEnds = Time.time + InviteSeconds;
                target.Inventory.Say($"{player.DisplayName} mời bạn vào tổ đội. Bấm F để nhận lời", Sfx.Good);
                player.Inventory.Say($"Đã mời {target.DisplayName}, chờ họ bấm F");
            }
        }

        void Accept()
        {
            var host = invitedBy;
            invitedBy = null;
            if (team != null || host == this) return;
            host.team ??= new List<PlayerTeam> { host };
            if (host.team.Count >= MaxSize)
            {
                player.Inventory.Say($"Tổ đội đã đủ {MaxSize} người");
                return;
            }
            Tell(host.team, $"{player.DisplayName} đã vào tổ đội");
            team = host.team;
            team.Add(this);
            player.Inventory.Say($"Bạn đã vào tổ đội của {host.player.DisplayName}", Sfx.Good);
        }

        void Leave(string news)
        {
            if (team == null) return;
            var old = team;
            team = null;
            old.Remove(this);
            Tell(old, news);
            if (old.Count == 1) old[0].team = null; // còn một mình thì tổ đội giải tán
        }

        static void Tell(List<PlayerTeam> members, string text)
        {
            foreach (var member in members) member.player.Inventory.Say(text);
        }
    }
}
