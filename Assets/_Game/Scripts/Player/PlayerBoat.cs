using LucDiaMoi.Audio;
using LucDiaMoi.Building;
using LucDiaMoi.World;
using Unity.Netcode;
using UnityEngine;

namespace LucDiaMoi.Player
{
    /// <summary>
    /// Lên và xuống thuyền. Người ngồi thuyền vẫn tự di chuyển như lúc đi bộ,
    /// chỉ khác tốc độ, còn chiếc thuyền thì đi theo chân người đó.
    /// </summary>
    public sealed class PlayerBoat : NetworkBehaviour
    {
        const float Reach = 2.2f;

        [SerializeField] GamePlayer player;
        [SerializeField] PlayerMovement movement;
        [SerializeField] WaterLook water;

        Boat last;
        bool aboard;
        Vector2? landing;

        /// <summary>Thuyền đang ngồi, không có thì null. Đúng trên mọi máy.</summary>
        public Boat Current => IsSpawned ? Boat.RiddenBy(OwnerClientId) : null;

        /// <summary>Chiếc thuyền trống gần nhất với tới được.</summary>
        public Boat Nearby => Boat.Near(transform.position, Reach);

        void Update()
        {
            var boat = Current;
            if (boat == last && boat != null == aboard) return; // thuyền vừa bị phá thì last cũng thành null, nên phải nhớ riêng
            last = boat;
            aboard = boat != null;
            if (aboard) water.Sit(boat.SeatHeight, boat.HiddenPixels);
            else water.StandUp();

            if (!IsOwner) return;
            if (aboard) movement.TeleportTo(boat.Mooring); // không lấy vị trí hiện tại của thuyền, vì nó có thể đã chạy theo chân người trên bờ
            else if (landing.HasValue) movement.TeleportTo(landing.Value);
            landing = null;
        }

        // ------------------------------------------------- người chơi gọi trên máy mình

        public void Board(Boat boat) => BoardRpc(boat);

        /// <summary>Xuống thuyền. Gần bờ thì bước thẳng lên bờ, không thì xuống nước bơi.</summary>
        public void Leave()
        {
            landing = NearestShore(); // chờ máy chủ cho xuống thuyền rồi mới bước đi
            LeaveRpc();
        }

        Vector2? NearestShore()
        {
            Vector2 center = transform.position;
            Vector2? best = null;
            float nearest = 2.6f;
            for (int dy = -3; dy <= 3; dy++)
            for (int dx = -3; dx <= 3; dx++)
            {
                var spot = new Vector2(Mathf.Floor(center.x) + dx + .5f, Mathf.Floor(center.y) + dy + .4f);
                float distance = Vector2.Distance(center, spot);
                if (distance >= nearest || ForestBuilder.Current.GroundAt(spot) < Ground.Sand) continue;
                if (Physics2D.OverlapCircle(spot, .35f, new ContactFilter2D { useTriggers = false }, new Collider2D[1]) > 0) continue;
                nearest = distance;
                best = spot;
            }
            return best;
        }

        // ------------------------------------------------- yêu cầu gửi lên máy chủ

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void BoardRpc(NetworkBehaviourReference target)
        {
            if (!player.Stats.Alive || Current != null || !target.TryGet(out Boat boat, NetworkManager)) return;
            if (!boat.IsFree || Vector2.Distance(transform.position, boat.transform.position) > Reach + .8f) return;
            if (!boat.Structure.UsableBy(player)) player.Inventory.Say("Thuyền này của người khác", Sfx.Fail);
            else boat.Take(OwnerClientId);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void LeaveRpc()
        {
            var boat = Current;
            if (boat != null) boat.Release();
        }
    }
}
