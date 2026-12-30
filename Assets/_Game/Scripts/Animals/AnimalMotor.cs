using LucDiaMoi.Building;
using LucDiaMoi.World;
using Unity.Netcode.Components;
using UnityEngine;

namespace LucDiaMoi.Animals
{
    /// <summary>
    /// Đôi chân của con thú. Bộ não chỉ nói "đi tới chỗ kia", phần này lo lách qua cây đá,
    /// không bước vào nền cấm và tránh lửa. Chỉ chạy trên máy chủ.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class AnimalMotor : MonoBehaviour
    {
        const float SteerSeconds = .1f;
        const float FireDistance = 5.5f; // con sợ lửa không bước vào gần hơn chừng này

        // Thử đi thẳng trước, bị chặn thì lệch dần sang hai bên.
        static readonly float[] Turns = { 0, 25, -25, 50, -50, 75, -75, 105, -105, 140, -140 };

        [SerializeField] Animal animal;
        [SerializeField] Rigidbody2D body;
        [SerializeField] CircleCollider2D feet;
        [SerializeField] float acceleration = 30f;

        readonly RaycastHit2D[] blocked = new RaycastHit2D[4];
        ContactFilter2D solid;
        Vector2 goal, velocity, push, dash;
        float speed, nextSteer, dashUntil;
        float side = 1f;
        bool moving;

        public float FeetRadius => feet.radius;
        public bool Dashing => Time.time < dashUntil;
        /// <summary>Có lúc phải mặc kệ lửa, ví dụ khi vừa bị đánh.</summary>
        public bool IgnoresFire { get; set; }

        void Awake() => solid = new ContactFilter2D { useTriggers = false, useLayerMask = true, layerMask = 1 << 0 | 1 << Structure.Layer }; // cây, đá, công trình

        public void MoveTo(Vector2 point, float atSpeed)
        {
            if (!moving) nextSteer = 0;
            moving = true;
            goal = point;
            speed = atSpeed;
        }

        public void Stop()
        {
            moving = false;
            dashUntil = 0;
        }

        public void Dash(Vector2 direction, float atSpeed, float seconds)
        {
            dash = direction * atSpeed;
            dashUntil = Time.time + seconds;
        }

        public void Push(Vector2 amount) => push = amount;

        public void TeleportTo(Vector2 position)
        {
            Stop();
            velocity = push = Vector2.zero;
            body.linearVelocity = Vector2.zero;
            transform.position = body.position = position;
            GetComponent<NetworkTransform>().Teleport(position, Quaternion.identity, Vector3.one);
        }

        void FixedUpdate()
        {
            if (!animal.IsSpawned) return;
            Vector2 wanted = Vector2.zero;
            if (Dashing) velocity = wanted = dash;
            else if (moving && !animal.Dead) wanted = Steer();
            if (animal.Slowed) wanted *= .5f;

            velocity = Vector2.MoveTowards(velocity, wanted, acceleration * Time.fixedDeltaTime);
            push = Vector2.MoveTowards(push, Vector2.zero, 30f * Time.fixedDeltaTime);

            var total = velocity + push;
            // Cú lao hoặc cú đẩy không được đưa nó tới chỗ nó không đứng được.
            if ((Dashing || push != Vector2.zero) && !GroundFits(body.position + total * .1f, Dashing)) total = Vector2.zero;
            body.linearVelocity = total;
        }

        Vector2 current;

        Vector2 Steer()
        {
            var way = goal - body.position;
            float left = way.magnitude;
            if (left < .15f) return Vector2.zero;
            if (Time.time >= nextSteer)
            {
                nextSteer = Time.time + SteerSeconds;
                current = Choose(way / left, Mathf.Min(left, 1.3f));
            }
            return current * Mathf.Min(speed, left / SteerSeconds);
        }

        Vector2 Choose(Vector2 straight, float look)
        {
            foreach (float turn in Turns)
            {
                // Đã lách sang bên nào thì thử tiếp bên đó trước, để không lắc qua lắc lại trước một gốc cây.
                var direction = (Vector2)(Quaternion.Euler(0, 0, turn * side) * straight);
                if (!Free(direction, look)) continue;
                if (turn < 0) side = -side;
                return direction;
            }
            return straight; // kẹt hẳn thì cứ đi thẳng, còn hơn đứng im mãi
        }

        bool Free(Vector2 direction, float look)
        {
            var ahead = body.position + direction * look;
            if (!GroundFits(ahead, false)) return false;
            if (animal.Data.fearsFire && !IgnoresFire && NearsFire(ahead)) return false;
            return Physics2D.CircleCast(body.position + feet.offset, feet.radius * .9f, direction, solid, blocked, look) == 0;
        }

        bool NearsFire(Vector2 ahead)
        {
            var fire = Campfire.BurningNear(ahead, FireDistance);
            if (fire == null) return false;
            // Đang ở trong vùng lửa thì vẫn được bước ra.
            Vector2 center = fire.transform.position;
            return Vector2.Distance(ahead, center) < Vector2.Distance(body.position, center);
        }

        bool GroundFits(Vector2 point, bool lunging)
        {
            var forest = ForestBuilder.Current;
            if (!forest.Bounds.Contains(point)) return false;
            var ground = forest.GroundAt(point);
            // Cá sấu lao được lên bãi cát để táp người, nhưng không lên tới cỏ. Cá mập thì không rời nước sâu.
            var highest = lunging && animal.Data.temperament == Temperament.Ambusher ? Ground.Sand : animal.Data.highestGround;
            return ground >= animal.Data.lowestGround && ground <= highest;
        }
    }
}
