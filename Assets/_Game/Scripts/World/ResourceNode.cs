using System;
using System.Collections;
using System.Collections.Generic;
using LucDiaMoi.Audio;
using LucDiaMoi.Building;
using LucDiaMoi.Items;
using UnityEngine;

namespace LucDiaMoi.World
{
    /// <summary>
    /// Vật hái lượm được: cây, đá, bụi quả, cành khô. Hết đồ thì biến mất hoặc đổi hình.
    /// Lớp này chỉ giữ số liệu và hình ảnh. Việc trừ đồ và mọc lại do máy chủ quyết định trong Room.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class ResourceNode : MonoBehaviour
    {
        [Serializable]
        public struct Extra
        {
            public ItemData item;
            [Min(1)] public int count;
        }

        [SerializeField] ItemData drop;
        [Tooltip("Tổng số đồ trước khi hết.")]
        [SerializeField, Range(1, 255)] int total = 1;
        [Tooltip("Số đồ mỗi lần đánh trúng.")]
        [SerializeField, Min(1)] int perHit = 1;
        [Tooltip("Công cụ giúp lấy nhanh gấp đôi.")]
        [SerializeField] ToolType bestTool;
        [Tooltip("Bật thì phải có đúng công cụ mới lấy được.")]
        [SerializeField] bool toolRequired;
        [Tooltip("Cuốc phải mạnh tới bậc này: 1 đá, 2 sắt, 3 vàng, 4 băng lam, 5 lam thạch.")]
        [SerializeField, Range(1, 5)] int toolTier = 1;
        [Tooltip("Nằm dưới đáy nước, phải lặn mới lấy được.")]
        [SerializeField] bool underwater;
        [Tooltip("Đủ to để đứng cạnh thì có bóng râm.")]
        [SerializeField] bool castsShade;
        [Tooltip("Lấy hết thì được thêm những món này, ví dụ trong rương kho báu.")]
        [SerializeField] Extra[] extras;
        [SerializeField] float regrowSeconds = 300f;

        [Header("Khi đã hết đồ")]
        [Tooltip("Để trống thì vật biến mất.")]
        [SerializeField] Sprite emptySprite;
        [Tooltip("Vật con cần tắt đi, ví dụ vùng tán lá.")]
        [SerializeField] GameObject hideWhenEmpty;

        SpriteRenderer body;
        Collider2D solid;
        Sprite fullSprite;
        Vector3 home;
        Color fullColor;

        /// <summary>Số thứ tự trong bản đồ. Mọi máy gọi cùng một cây bằng cùng một số.</summary>
        public int Id { get; set; }
        public int Left { get; private set; }
        public int Total => total;
        public float RegrowSeconds => regrowSeconds;
        public ItemData Drop => drop;
        public ToolType BestTool => bestTool;
        public bool IsEmpty => Left <= 0;
        public bool Underwater => underwater;
        public bool CastsShade => castsShade;
        public IReadOnlyList<Extra> Extras => extras;
        /// <summary>Tên công cụ cần có, để nhắc người chơi.</summary>
        public string ToolName => bestTool == ToolType.Axe ? "rìu đá"
            : toolTier switch { 1 => "cuốc đá", 2 => "cuốc sắt", 3 => "cuốc vàng", 4 => "cuốc băng lam", _ => "cuốc lam thạch" };

        void Awake()
        {
            body = GetComponent<SpriteRenderer>();
            solid = GetComponent<Collider2D>();
            fullSprite = body.sprite;
            fullColor = body.color;
            home = transform.position;
            Left = total;
        }

        /// <summary>Cầm món này thì có lấy được không. Tay không thì truyền null.</summary>
        public bool CanHarvest(ItemData held) =>
            !toolRequired || (held != null && held.tool == bestTool && held.toolTier >= toolTier);

        /// <summary>Đánh một cái bằng món này thì rơi ra bao nhiêu. Cuốc càng mạnh hơn mức cần thì càng nhanh.</summary>
        public int AmountFor(ItemData held)
        {
            if (IsEmpty || !CanHarvest(held)) return 0;
            int amount = perHit;
            if (toolRequired) amount += held.toolTier - toolTier;
            else if (bestTool != ToolType.None && held != null && held.tool == bestTool) amount *= 2;
            return Mathf.Min(Left, amount);
        }

        /// <summary>Có người hoặc công trình ở đúng chỗ này thì chưa mọc lại được.</summary>
        public bool Blocked
        {
            get
            {
                foreach (var other in Physics2D.OverlapCircleAll(home, .6f))
                    if (other.CompareTag("Player") || other.TryGetComponent<Structure>(out _)) return true;
                return false;
            }
        }

        /// <summary>Cập nhật hình theo số đồ còn lại.</summary>
        public void Show(int left, bool animate)
        {
            bool hit = left < Left;
            bool wasEmpty = IsEmpty;
            Left = left;

            if (hit && animate) GameAudio.Play(HitSound, home);
            StopAllCoroutines();
            transform.position = home;
            if (IsEmpty != wasEmpty) SetEmpty(IsEmpty);
            else if (hit && animate && isActiveAndEnabled) StartCoroutine(Shake());
        }

        Sfx HitSound => bestTool switch
        {
            ToolType.Axe => IsEmpty ? Sfx.TreeFall : Sfx.Chop,
            ToolType.Pickaxe => IsEmpty ? Sfx.RockBreak : Sfx.Mine,
            _ => Sfx.Pick
        };

        void SetEmpty(bool empty)
        {
            body.color = fullColor;
            if (emptySprite != null) body.sprite = empty ? emptySprite : fullSprite;
            else
            {
                body.enabled = !empty;
                if (solid != null) solid.enabled = !empty;
            }
            if (hideWhenEmpty != null) hideWhenEmpty.SetActive(!empty);
        }

        IEnumerator Shake()
        {
            for (int i = 0; i < 4; i++)
            {
                transform.position = home + Vector3.right * (i % 2 == 0 ? 1 / 16f : -1 / 16f);
                yield return new WaitForSeconds(.04f);
            }
            transform.position = home;
        }
    }
}
