using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.UI;

namespace LucDiaMoi.UI
{
    /// <summary>Con số sát thương bay lên từ chỗ vừa trúng đòn. Dùng lại chữ cũ thay vì tạo mới liên tục.</summary>
    [NoAutoStaticsCleanup] // lớp này tự dọn biến static khi bị tắt
    public sealed class HitNumbers : MonoBehaviour
    {
        sealed class Entry
        {
            public Text Label;
            public Vector2 World;
            public float Born;
        }

        [SerializeField] Text prefab;
        [SerializeField] float seconds = .8f;
        [SerializeField] Color animalColor = new Color32(255, 243, 214, 255);
        [SerializeField] Color playerColor = new Color32(255, 120, 104, 255);

        readonly List<Entry> entries = new List<Entry>();
        Camera view;

        public static HitNumbers Current { get; private set; }

        void OnEnable()
        {
            Current = this;
            view = Camera.main;
            prefab.gameObject.SetActive(false);
        }

        void OnDisable()
        {
            if (Current == this) Current = null;
        }

        public void Show(Vector2 world, int damage, bool onPlayer)
        {
            var entry = entries.Find(e => !e.Label.gameObject.activeSelf);
            if (entry == null) entries.Add(entry = new Entry { Label = Instantiate(prefab, transform) });
            entry.Label.gameObject.SetActive(true);
            entry.Label.text = damage.ToString();
            entry.Label.color = onPlayer ? playerColor : animalColor;
            entry.World = world + new Vector2(Random.Range(-.3f, .3f), 0);
            entry.Born = Time.time;
        }

        void LateUpdate()
        {
            foreach (var entry in entries)
            {
                if (!entry.Label.gameObject.activeSelf) continue;
                float age = (Time.time - entry.Born) / seconds;
                if (age >= 1f)
                {
                    entry.Label.gameObject.SetActive(false);
                    continue;
                }
                var point = view.WorldToScreenPoint(entry.World + Vector2.up * (1.2f * (1f - (1f - age) * (1f - age))));
                entry.Label.transform.position = new Vector3(Mathf.Round(point.x), Mathf.Round(point.y));
                entry.Label.canvasRenderer.SetAlpha(Mathf.Clamp01((1f - age) * 3f));
            }
        }
    }
}
