using LucDiaMoi.Items;
using LucDiaMoi.World;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace LucDiaMoi.Player
{
    /// <summary>Vẽ món đang cầm, vung nó khi đánh, và phát sáng nếu món đó là đuốc.</summary>
    public sealed class HeldItem : MonoBehaviour
    {
        const float SwingSeconds = .25f;

        [SerializeField] PlayerInventory inventory;
        [SerializeField] PlayerSprite sprite;
        [SerializeField] CraftingLook crafting;
        [SerializeField] SpriteRenderer body;
        [Tooltip("Ánh sáng quanh người chơi. Đêm không có lửa thì chỉ nhìn thấy sát chân mình.")]
        [SerializeField] Light2D glow;

        [SerializeField] float bareRadius = 2.2f;
        [SerializeField] Color bareColor = new Color(.62f, .7f, 1f);
        [SerializeField] Color torchColor = new Color(1f, .78f, .48f);
        [SerializeField] float toolSize = .65f;
        [SerializeField] float itemSize = .45f;

        float swingEnds;
        float swingAngle;

        public void Swing(Vector2 direction)
        {
            swingAngle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            swingEnds = Time.time + SwingSeconds;
        }

        void LateUpdate()
        {
            var item = inventory.Held;
            bool working = crafting.IsWorking; // đang chế đồ thì tay cầm búa, kim hoặc muôi
            body.enabled = working || item != null;
            if (working) crafting.PoseTool(transform, body, toolSize);
            else if (item != null) Pose(item);
            Glow(item);
        }

        void Pose(ItemData item)
        {
            body.sprite = item.icon;
            float sizeItem = item.kind == ItemKind.Tool ? toolSize : itemSize;
            float left = (swingEnds - Time.time) / SwingSeconds;
            if (left > 0)
            {
                // Quét một cung 130 độ qua hướng đánh. Hình vẽ sẵn nghiêng 45 độ nên phải trừ đi.
                float angle = swingAngle + Mathf.Lerp(-65f, 65f, left);
                var direction = Quaternion.Euler(0, 0, angle) * Vector3.right;
                transform.localPosition = new Vector3(0, .55f) + direction * .75f;
                transform.localRotation = Quaternion.Euler(0, 0, angle - 45f);
                transform.localScale = Vector3.one * sizeItem;
                body.sortingOrder = direction.y > .3f ? -1 : 1;
                return;
            }

            // Cầm bên hông, cùng phía với mặt nhân vật.
            float side = sprite.LooksLeft ? -1f : 1f;
            transform.localPosition = new Vector3(.42f * side, .5f);
            transform.localRotation = Quaternion.identity;
            transform.localScale = new Vector3(side, 1, 1) * sizeItem;
            body.sortingOrder = sprite.LooksUp ? -1 : 1;
        }

        void Glow(ItemData item)
        {
            float darkness = DayNight.Current != null ? DayNight.Current.Darkness : 0;
            bool torch = item != null && item.lightRadius > 0;
            // Quầng sáng mờ quanh người chỉ chính mình thấy, còn đuốc của người khác thì ai cũng thấy.
            glow.enabled = darkness > .01f && (torch || inventory.IsOwner);
            if (!glow.enabled) return;

            float flicker = torch ? .95f + .05f * Mathf.PerlinNoise(Time.time * 6f, 0) : 1f;
            glow.pointLightOuterRadius = (torch ? item.lightRadius : bareRadius) * flicker;
            glow.color = torch ? torchColor : bareColor;
            glow.intensity = darkness * (torch ? 1f : .55f);
        }
    }
}
