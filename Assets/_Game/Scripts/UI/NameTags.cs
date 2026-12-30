using System.Collections.Generic;
using LucDiaMoi.Player;
using LucDiaMoi.World;
using UnityEngine;
using UnityEngine.UI;

namespace LucDiaMoi.UI
{
    /// <summary>Tên hiện trên đầu những người chơi khác. Ban đêm chỉ thấy tên khi đứng gần.</summary>
    public sealed class NameTags : MonoBehaviour
    {
        [SerializeField] Text tagPrefab;
        [Tooltip("Ban đêm, xa hơn chừng này ô thì không thấy tên.")]
        [SerializeField] float nightDistance = 5f;

        [SerializeField] Color strangerColor = new Color32(255, 243, 214, 255);
        [SerializeField] Color mateColor = new Color32(160, 236, 130, 255);

        readonly List<Text> tags = new List<Text>();
        Camera view;

        void Start()
        {
            view = Camera.main;
            tagPrefab.gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            int used = 0;
            foreach (var player in GamePlayer.All)
            {
                if (player == GamePlayer.Local || !player.Stats.Alive || !Visible(player)) continue;
                if (used == tags.Count) tags.Add(Instantiate(tagPrefab, transform));
                var label = tags[used++];
                label.gameObject.SetActive(true);
                label.text = player.DisplayName;
                label.color = GamePlayer.Local != null && GamePlayer.Local.Team.IsFriend(player.OwnerClientId) ? mateColor : strangerColor;
                var point = view.WorldToScreenPoint(player.transform.position + Vector3.up * 1.75f);
                label.transform.position = new Vector3(Mathf.Round(point.x), Mathf.Round(point.y)); // khớp pixel thì chữ mới nét
            }
            for (int i = used; i < tags.Count; i++) tags[i].gameObject.SetActive(false);
        }

        bool Visible(GamePlayer player)
        {
            if (GamePlayer.Local == null) return false;
            if (GamePlayer.Local.Team.IsFriend(player.OwnerClientId)) return true;
            float distance = Vector2.Distance(player.transform.position, GamePlayer.Local.transform.position);
            return distance < (DayNight.Current.Darkness > .5f ? nightDistance : 24f);
        }
    }
}
