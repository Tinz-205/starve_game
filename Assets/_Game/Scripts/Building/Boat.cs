using System.Collections.Generic;
using LucDiaMoi.Player;
using Unity.Netcode;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace LucDiaMoi.Building
{
    /// <summary>
    /// Thuyền gỗ và bè gỗ: thả xuống nước rồi ngồi lên. Độ bền và chủ nhân do Structure lo.
    /// Có người ngồi thì mọi máy tự vẽ thuyền ngay dưới người đó, nên không phải gửi vị trí của thuyền.
    /// </summary>
    [NoAutoStaticsCleanup] // lớp này tự dọn biến static khi bị tắt hoặc bị hủy
    public sealed class Boat : NetworkBehaviour
    {
        const ulong Nobody = ulong.MaxValue;

        static readonly List<Boat> all = new List<Boat>();

        [SerializeField] Structure structure;
        [SerializeField] SpriteRenderer body;
        [SerializeField] Sprite sideSprite;
        [Tooltip("Hình khi đi lên hoặc đi xuống. Bè thì dùng chung một hình.")]
        [SerializeField] Sprite frontSprite;
        [Tooltip("Số ô đi được mỗi giây.")]
        [SerializeField] float speed = 6.5f;
        [Tooltip("Người ngồi cao hơn mặt nước chừng này ô.")]
        [SerializeField] float seatHeight = .8f;
        [Tooltip("Giấu đi chừng này pixel ở chân, phần khuất trong lòng thuyền.")]
        [SerializeField] float hiddenPixels = 5f;

        readonly NetworkVariable<ulong> rider = new NetworkVariable<ulong>(Nobody);
        readonly NetworkVariable<Vector2> moored = new NetworkVariable<Vector2>();

        public Structure Structure => structure;
        public float Speed => speed;
        public float SeatHeight => seatHeight;
        public float HiddenPixels => hiddenPixels;
        public bool IsFree => rider.Value == Nobody;
        /// <summary>Chỗ thuyền đậu trước khi có người ngồi lên.</summary>
        public Vector2 Mooring => moored.Value;

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        public override void OnNetworkSpawn()
        {
            if (IsServer) moored.Value = transform.position;
        }

        /// <summary>Đi theo người ngồi. Chạy sau khi mọi nhân vật đã di chuyển xong.</summary>
        void LateUpdate()
        {
            if (!IsSpawned) return;
            if (IsFree)
            {
                if ((Vector2)transform.position != moored.Value) transform.position = moored.Value;
                return;
            }

            var player = Rider();
            if (player == null || !player.Stats.Alive)
            {
                if (IsServer) Release(); // người ngồi vừa chết hoặc rời phòng
                return;
            }
            transform.position = player.transform.position + Vector3.up * .02f; // nhích lên một chút để người luôn vẽ đè lên thuyền
            var direction = player.GetComponent<PlayerMovement>().Direction;
            if (Mathf.Abs(direction.x) > .1f)
            {
                body.sprite = sideSprite;
                body.flipX = direction.x < 0;
            }
            else if (direction.y != 0) body.sprite = frontSprite;
        }

        GamePlayer Rider()
        {
            foreach (var player in GamePlayer.All)
                if (player.OwnerClientId == rider.Value) return player;
            return null;
        }

        // ------------------------------------------------- chỉ máy chủ gọi

        public void Take(ulong clientId) => rider.Value = clientId;

        public void Release()
        {
            moored.Value = transform.position;
            rider.Value = Nobody;
        }

        // ------------------------------------------------- hỏi về các con thuyền

        public static Boat RiddenBy(ulong clientId)
        {
            foreach (var boat in all)
                if (boat.IsSpawned && boat.rider.Value == clientId) return boat;
            return null;
        }

        /// <summary>Chiếc thuyền trống gần nhất trong tầm.</summary>
        public static Boat Near(Vector2 position, float reach)
        {
            Boat best = null;
            foreach (var boat in all)
            {
                if (!boat.IsSpawned || !boat.IsFree) continue;
                float distance = Vector2.Distance(position, boat.transform.position);
                if (distance > reach) continue;
                reach = distance;
                best = boat;
            }
            return best;
        }
    }
}
