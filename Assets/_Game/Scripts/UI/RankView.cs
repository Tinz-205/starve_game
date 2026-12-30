using LucDiaMoi.Network;
using UnityEngine;
using UnityEngine.UI;

namespace LucDiaMoi.UI
{
    /// <summary>Bảng xếp hạng năm người nhiều điểm nhất phòng. Chơi một mình thì ẩn đi.</summary>
    public sealed class RankView : MonoBehaviour
    {
        [SerializeField] RectTransform panel;
        [SerializeField] Text[] names;
        [SerializeField] Text[] scores;
        [SerializeField] float headHeight = 44f;
        [SerializeField] float rowHeight = 34f;

        float nextLook;

        static readonly Color Mine = new Color(1f, .84f, .45f);

        void OnEnable() => nextLook = 0;

        void Update()
        {
            if (Time.time < nextLook) return;
            nextLook = Time.time + .5f; // điểm chỉ đổi hai giây một lần
            var room = Room.Current;
            int count = room != null && room.IsSpawned ? room.Ranks.Count : 0;
            bool shown = count > 1;
            if (panel.gameObject.activeSelf != shown) panel.gameObject.SetActive(shown);
            if (!shown) return;

            panel.sizeDelta = new Vector2(panel.sizeDelta.x, headHeight + rowHeight * count + 12f);
            for (int i = 0; i < names.Length; i++)
            {
                names[i].enabled = scores[i].enabled = i < count;
                if (i >= count) continue;
                var row = room.Ranks[i];
                names[i].text = $"{i + 1}. {row.Name}";
                scores[i].text = row.Score.ToString();
                names[i].color = scores[i].color = row.Id == room.NetworkManager.LocalClientId ? Mine : Color.white;
            }
        }
    }
}
