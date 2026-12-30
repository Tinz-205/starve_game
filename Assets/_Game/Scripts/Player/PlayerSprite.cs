using LucDiaMoi.Items;
using UnityEngine;

namespace LucDiaMoi.Player
{
    public enum Facing { Down, Up, Side }

    /// <summary>Đổi hình nhân vật theo hướng đi: xuống, lên, và nghiêng (lật ngang khi sang trái).</summary>
    public sealed class PlayerSprite : MonoBehaviour
    {
        [SerializeField] PlayerMovement movement;
        [SerializeField] SpriteRenderer target;

        [SerializeField] PlayerInventory inventory;
        [Tooltip("Bộ đồ khi không mặc gì thêm.")]
        [SerializeField] OutfitData everyday;
        [SerializeField] GamePlayer player;
        [SerializeField] LookPainter painter;

        [SerializeField] float idleFramesPerSecond = 1.6f;
        [SerializeField] float walkFramesPerSecond = 8f;

        Facing facing = Facing.Down;
        bool wasWalking;
        float time;
        Vector2 look;
        float lookUntil;
        Vector3 home;

        /// <summary>Đứng yên chế đồ thì quay mặt ra trước và nhún theo nhịp tay. Đang đi thì thôi.</summary>
        public void WorkNod()
        {
            if (!wasWalking) FaceTo(Vector2.down * .5f);
        }

        public bool LooksLeft => target.flipX;
        public bool LooksUp => facing == Facing.Up;

        void Awake() => home = transform.localPosition;

        /// <summary>Quay mặt về hướng vừa đánh trong chốc lát, kèm một cú nhích người nhẹ.</summary>
        public void FaceTo(Vector2 direction)
        {
            look = direction;
            lookUntil = Time.time + .3f;
        }

        void Update()
        {
            var direction = movement.Direction;
            bool walking = direction.sqrMagnitude > .01f;

            float push = Mathf.Clamp01((lookUntil - Time.time) / .3f);
            transform.localPosition = home + (Vector3)(look * (Mathf.Sin(push * Mathf.PI) * .12f));

            // Đi chéo thì ưu tiên hình nghiêng. Khi đánh thì nhìn theo hướng nào lệch nhiều hơn.
            if (push > 0) Turn(look, Mathf.Abs(look.x) > Mathf.Abs(look.y));
            else if (walking) Turn(direction, Mathf.Abs(direction.x) > .1f);

            if (walking != wasWalking) time = 0;
            wasWalking = walking;
            time += Time.deltaTime * (walking ? walkFramesPerSecond : idleFramesPerSecond);

            var worn = inventory.Worn;
            var outfit = worn != null && worn.outfit != null ? worn.outfit : everyday;
            var frames = Frames(outfit, walking);
            target.sprite = painter.Paint(frames[(int)time % frames.Length], Frames(outfit, false)[0], facing, outfit, player.Look);
        }

        void Turn(Vector2 direction, bool sideways)
        {
            facing = sideways ? Facing.Side : direction.y > 0 ? Facing.Up : Facing.Down;
            target.flipX = sideways && direction.x < 0;
        }

        Sprite[] Frames(OutfitData outfit, bool walking) => facing switch
        {
            Facing.Up => walking ? outfit.walkUp : outfit.idleUp,
            Facing.Side => walking ? outfit.walkSide : outfit.idleSide,
            _ => walking ? outfit.walkDown : outfit.idleDown
        };
    }
}
