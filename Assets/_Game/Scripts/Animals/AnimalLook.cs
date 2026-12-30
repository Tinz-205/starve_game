using System.Collections;
using UnityEngine;

namespace LucDiaMoi.Animals
{
    /// <summary>Hình ảnh của con thú trên mọi máy: Animator, quay trái phải, chớp đỏ khi trúng đòn, thanh máu.</summary>
    public sealed class AnimalLook : MonoBehaviour
    {
        static readonly int PoseParameter = Animator.StringToHash("Pose");
        static readonly int PaceParameter = Animator.StringToHash("Pace");

        [SerializeField] Animal animal;
        [SerializeField] Animator animator;
        [SerializeField] SpriteRenderer body;
        [Tooltip("Cả thanh máu, chỉ hiện một lúc sau khi trúng đòn.")]
        [SerializeField] GameObject healthBar;
        [Tooltip("Phần máu còn lại, điểm neo ở mép trái.")]
        [SerializeField] Transform healthLeft;
        [Tooltip("Chiều rộng của thanh máu khi đầy, tính bằng pixel.")]
        [SerializeField] int barPixels = 20;

        static readonly Color HitColor = new Color(1f, .42f, .38f);
        static readonly Color ColdColor = new Color(.6f, .82f, 1f);

        Vector3 last;
        float pace, showBarUntil;
        bool fading, flashing;

        void OnEnable()
        {
            animal.WasHit += OnHit;
            last = transform.position;
        }

        void OnDisable() => animal.WasHit -= OnHit;

        void LateUpdate()
        {
            if (!animal.IsSpawned) return;
            body.flipX = animal.FacesLeft;
            if (!fading && !flashing) body.color = animal.Slowed ? ColdColor : Color.white;
            animator.SetInteger(PoseParameter, (int)animal.Pose);

            // Chân bước nhanh hay chậm theo tốc độ thật, để không có cảm giác trượt trên băng.
            float speed = Vector3.Distance(transform.position, last) / Mathf.Max(Time.deltaTime, .0001f);
            last = transform.position;
            pace = Mathf.Lerp(pace, speed, 1f - Mathf.Exp(-10f * Time.deltaTime));
            animator.SetFloat(PaceParameter, Mathf.Clamp(pace / 2.6f, .5f, 2.2f));

            bool bar = Time.time < showBarUntil && !animal.Dead;
            healthBar.SetActive(bar);
            if (bar) healthLeft.localScale = new Vector3(Mathf.Ceil(barPixels * animal.HealthShare) / 4f, healthLeft.localScale.y, 1); // hình gốc rộng 4 pixel

            if (animal.Dead && !fading) StartCoroutine(FadeAway());
        }

        void OnHit()
        {
            showBarUntil = Time.time + 5f;
            if (!fading) StartCoroutine(Flash());
        }

        IEnumerator Flash()
        {
            flashing = true;
            body.color = HitColor;
            yield return new WaitForSeconds(.12f);
            flashing = false;
        }

        IEnumerator FadeAway()
        {
            fading = true;
            for (float t = 0; t < 1f; t += Time.deltaTime / .5f)
            {
                body.color = Color.Lerp(HitColor, new Color(1, 1, 1, 0), t);
                yield return null;
            }
            body.enabled = false;
        }
    }
}
