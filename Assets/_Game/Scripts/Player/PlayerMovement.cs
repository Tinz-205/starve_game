using LucDiaMoi.World;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LucDiaMoi.Player
{
    /// <summary>
    /// Di chuyển bằng WASD hoặc phím mũi tên. Lội nước nông thì chậm, bơi ở nước sâu hoặc đi trên tuyết dày còn chậm hơn.
    /// Ngồi thuyền thì đi theo tốc độ của thuyền và không lên bờ được.
    /// Mỗi máy tự điều khiển nhân vật của mình, NetworkTransform gửi vị trí cho các máy khác.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class PlayerMovement : NetworkBehaviour
    {
        [Tooltip("Số ô đi được mỗi giây.")]
        [SerializeField] float speed = 5f;
        [Tooltip("Tốc độ còn lại khi lội nước nông. 0,8 nghĩa là chậm hơn 20%.")]
        [SerializeField, Range(0, 1)] float shallowFactor = .8f;
        [Tooltip("Tốc độ còn lại khi bơi ở nước sâu. 0,65 nghĩa là chậm hơn 35%.")]
        [SerializeField, Range(0, 1)] float deepFactor = .65f;
        [Tooltip("Tốc độ còn lại khi đi trên tuyết dày.")]
        [SerializeField, Range(0, 1)] float deepSnowFactor = .65f;
        [SerializeField] PlayerBoat boat;

        Rigidbody2D body;
        InputAction move;
        Vector2 last;
        Vector2 smoothVelocity;
        Vector2 pushed;
        float slowUntil;

        /// <summary>Hướng đang đi, dài tối đa 1. Bằng 0 khi đứng yên.</summary>
        public Vector2 Direction { get; private set; }
        /// <summary>Loại nền ngay dưới chân.</summary>
        public Ground Ground { get; private set; } = Ground.Grass;
        /// <summary>Bật thì đứng im, dùng khi nhân vật đã chết.</summary>
        public bool Frozen { get; set; }
        /// <summary>Có giá trị thì đi theo hướng này thay vì đọc bàn phím. Người chơi giả dùng.</summary>
        public Vector2? Autopilot { get; set; }

        void Awake()
        {
            body = GetComponent<Rigidbody2D>();

            move = new InputAction("Move", InputActionType.Value);
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
        }

        void OnEnable() => move.Enable();
        void OnDisable() => move.Disable();

        public override void OnDestroy()
        {
            move.Dispose();
            base.OnDestroy();
        }

        public override void OnNetworkSpawn()
        {
            last = transform.position;
            if (IsOwner) return;
            // Nhân vật của người khác: chỉ đi theo vị trí nhận được, không tự chịu lực.
            body.bodyType = RigidbodyType2D.Kinematic;
            body.interpolation = RigidbodyInterpolation2D.None;
        }

        // Đọc phím trong Update để không bỏ lỡ lần bấm nào.
        void Update()
        {
            if (!IsSpawned) return;
            if (IsOwner) Direction = Frozen ? Vector2.zero : Vector2.ClampMagnitude(Autopilot ?? (GameKeys.Typing ? Vector2.zero : move.ReadValue<Vector2>()), 1f);
            else GuessDirection();
            Ground = ForestBuilder.Current.GroundAt(transform.position);
        }

        /// <summary>Nhìn vị trí thay đổi để biết người khác đang đi hướng nào, khỏi phải gửi thêm dữ liệu.</summary>
        void GuessDirection()
        {
            Vector2 position = transform.position;
            var velocity = (position - last) / Mathf.Max(Time.deltaTime, .0001f);
            last = position;
            smoothVelocity = Vector2.Lerp(smoothVelocity, velocity, 1f - Mathf.Exp(-12f * Time.deltaTime));
            Direction = smoothVelocity.magnitude > .6f ? smoothVelocity.normalized : Vector2.zero;
        }

        float GroundFactor => Ground switch
        {
            Ground.Deep => deepFactor,
            Ground.Shallow => shallowFactor,
            Ground.DeepSnow => deepSnowFactor,
            _ => 1f
        };

        /// <summary>Thuyền chỉ đi trên nước: hướng nào đâm vào bờ thì bỏ hướng đó, để thuyền trượt dọc theo bờ.</summary>
        Vector2 Afloat(Vector2 velocity)
        {
            if (velocity.x != 0 && !IsWater(new Vector2(Mathf.Sign(velocity.x) * .8f, 0))) velocity.x = 0;
            if (velocity.y != 0 && !IsWater(new Vector2(0, Mathf.Sign(velocity.y) * .6f))) velocity.y = 0;
            return velocity;
        }

        bool IsWater(Vector2 ahead) => ForestBuilder.Current.GroundAt(body.position + ahead) <= Ground.Shallow;

        /// <summary>Bị đẩy lùi một đoạn ngắn khi trúng đòn.</summary>
        public void Push(Vector2 velocity) => pushed = velocity;

        /// <summary>Đi chậm bằng một nửa trong chừng này giây.</summary>
        public void SlowDown(float seconds) => slowUntil = Time.time + seconds;

        /// <summary>Đưa nhân vật của mình tới chỗ khác ngay lập tức.</summary>
        public void TeleportTo(Vector2 position)
        {
            transform.position = position;
            body.position = position;
            body.linearVelocity = Vector2.zero;
            GetComponent<NetworkTransform>().Teleport(position, Quaternion.identity, Vector3.one);
        }

        // Đẩy Rigidbody2D trong FixedUpdate, là nhịp của hệ vật lý, để va chạm chính xác.
        void FixedUpdate()
        {
            if (!IsSpawned || !IsOwner) return;

            var velocity = boat.Current != null ? Afloat(Direction * boat.Current.Speed) : Direction * (speed * GroundFactor);
            if (Time.time < slowUntil) velocity *= .5f;
            body.linearVelocity = velocity + pushed;
            pushed = Vector2.MoveTowards(pushed, Vector2.zero, 30f * Time.fixedDeltaTime);
        }
    }
}
