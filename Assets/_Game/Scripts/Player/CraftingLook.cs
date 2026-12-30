using LucDiaMoi.Audio;
using LucDiaMoi.Items;
using UnityEngine;

namespace LucDiaMoi.Player
{
    /// <summary>
    /// Hiệu ứng khi nhân vật đang chế đồ: tay gõ búa, khâu hoặc khuấy nồi, vụn bay ra theo từng nhịp,
    /// trên đầu có hình món đang làm và thanh tiến độ. Làm xong thì món đó nảy lên.
    /// </summary>
    public sealed class CraftingLook : MonoBehaviour
    {
        const float PopSeconds = .5f;

        [SerializeField] PlayerCrafting crafting;
        [SerializeField] PlayerSprite sprite;
        [SerializeField] PlayerInventory inventory;
        [Tooltip("Vụn gỗ, tia lửa, sợi vải hoặc hơi nước bay ra theo từng nhịp tay.")]
        [SerializeField] ParticleSystem chips;

        [Header("Trên đầu")]
        [SerializeField] Transform badge;
        [SerializeField] SpriteRenderer picture;
        [SerializeField] SpriteRenderer barBack;
        [SerializeField] SpriteRenderer barFill;
        [Tooltip("Độ cao so với chân. Người khác có tên trên đầu nên phải để cao hơn.")]
        [SerializeField] float height = 1.6f;
        [SerializeField] float heightAboveName = 2.3f;

        [Header("Dụng cụ cầm trên tay")]
        [SerializeField] Sprite hammer;
        [SerializeField] Sprite needle;
        [SerializeField] Sprite ladle;
        [Tooltip("Số giây của một nhịp tay.")]
        [SerializeField] float beatSeconds = .5f;

        int beat;
        float popUntil;
        float fullWidth;

        public bool IsWorking => crafting.IsWorking;

        void Awake() => fullWidth = barFill.transform.localScale.x;
        void OnEnable() => crafting.Finished += Pop;
        void OnDisable() => crafting.Finished -= Pop;

        void Pop(RecipeData recipe)
        {
            picture.sprite = recipe.result.icon;
            popUntil = Time.time + PopSeconds;
            Burst(badge.position + Vector3.up * .5f, new Color(1f, .87f, .45f), 10);
        }

        void LateUpdate()
        {
            bool working = crafting.IsWorking;
            float pop = Mathf.Clamp01((popUntil - Time.time) / PopSeconds); // 1 là vừa xong, 0 là hết nảy
            badge.gameObject.SetActive(working || pop > 0);
            if (!badge.gameObject.activeSelf)
            {
                beat = 0;
                return;
            }

            badge.localPosition = new Vector3(0, inventory.IsOwner ? height : heightAboveName);
            barBack.enabled = barFill.enabled = working;
            if (pop > 0)
            {
                picture.transform.localScale = Vector3.one * (.75f + .5f * Mathf.Sin(pop * Mathf.PI));
                picture.transform.localPosition = new Vector3(0, .5f + (1f - pop) * .5f);
                picture.color = new Color(1, 1, 1, Mathf.Clamp01(pop * 3f));
            }
            else
            {
                picture.sprite = crafting.Current.result.icon;
                picture.transform.localScale = Vector3.one * .75f;
                picture.transform.localPosition = new Vector3(0, .5f);
                picture.color = Color.white;
            }
            if (!working) return;

            // Thanh đầy dần từ trái sang phải.
            float width = fullWidth * crafting.Progress;
            var scale = barFill.transform.localScale;
            barFill.transform.localScale = new Vector3(width, scale.y, 1);
            barFill.transform.localPosition = new Vector3((width - fullWidth) * barFill.sprite.bounds.extents.x, 0);

            int now = (int)(crafting.Elapsed / beatSeconds);
            if (now != beat && now > 0) Beat(crafting.Current);
            beat = now;
        }

        /// <summary>Một nhịp tay: tiếng động, vụn bay, người nhún theo.</summary>
        void Beat(RecipeData recipe)
        {
            sprite.WorkNod();
            var hand = transform.position + new Vector3(.62f * Side, .45f);
            switch (recipe.style)
            {
                case CraftStyle.Sew:
                    GameAudio.Play(Sfx.Rustle, transform.position, .3f);
                    Burst(hand, new Color(.96f, .9f, .78f), 2);
                    break;
                case CraftStyle.Cook:
                    if (beat % 2 == 0) GameAudio.Play(Sfx.Fuel, transform.position, .3f);
                    Burst(hand + Vector3.up * .3f, new Color(1, 1, 1, .7f), 3);
                    break;
                default:
                    GameAudio.Play(recipe.needsFurnace ? Sfx.Mine : Sfx.BuildHit, transform.position, .4f);
                    Burst(hand, recipe.needsFurnace ? new Color(1f, .62f, .2f) : new Color(.8f, .65f, .47f), 4);
                    break;
            }
        }

        void Burst(Vector3 where, Color color, int count)
        {
            chips.transform.position = where;
            chips.Emit(new ParticleSystem.EmitParams { startColor = color, applyShapeToPosition = true }, count);
        }

        float Side => sprite.LooksLeft ? -1f : 1f;

        /// <summary>Vẽ dụng cụ trên tay thay cho món đang cầm. HeldItem gọi khi đang chế đồ.</summary>
        public void PoseTool(Transform tool, SpriteRenderer body, float size)
        {
            var style = crafting.Current.style;
            body.sprite = style == CraftStyle.Sew ? needle : style == CraftStyle.Cook ? ladle : hammer;

            float t = Mathf.Repeat(crafting.Elapsed / beatSeconds, 1f);
            float angle; // hướng của cán, 0 là nằm ngang ra phía trước, 90 là dựng đứng
            var grip = new Vector2(.42f, .42f);
            switch (style)
            {
                case CraftStyle.Sew:
                    angle = 35f;
                    grip += new Vector2(.12f, .08f) * Mathf.Sin(t * Mathf.PI * 2f);
                    break;
                case CraftStyle.Cook:
                    angle = -60f + 18f * Mathf.Sin(t * Mathf.PI * 2f);
                    grip = new Vector2(.42f, .72f);
                    break;
                default:
                    // Giơ búa lên chậm, gõ xuống nhanh. Búa chạm đúng lúc hết nhịp.
                    angle = t < .7f ? Mathf.SmoothStep(5f, 95f, t / .7f) : Mathf.Lerp(95f, 5f, Mathf.Pow((t - .7f) / .3f, 2f));
                    break;
            }

            // Hình vẽ sẵn nghiêng 45 độ. Nửa chiều dài hình khoảng 0,6 ô, tính từ chỗ tay nắm.
            var offset = grip + (Vector2)(Quaternion.Euler(0, 0, angle) * Vector3.right) * (.6f * size);
            tool.localPosition = new Vector3(offset.x * Side, offset.y);
            tool.localRotation = Quaternion.Euler(0, 0, (angle - 45f) * Side);
            tool.localScale = new Vector3(Side, 1, 1) * size;
            body.sortingOrder = sprite.LooksUp ? -1 : 1;
        }
    }
}
