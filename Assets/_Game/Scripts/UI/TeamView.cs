using LucDiaMoi.Player;
using UnityEngine;
using UnityEngine.UI;

namespace LucDiaMoi.UI
{
    /// <summary>Danh sách đồng đội ở góc trên bên trái: tên và máu của từng người.</summary>
    public sealed class TeamView : MonoBehaviour
    {
        [SerializeField] GameObject[] rows;
        [SerializeField] Text[] names;
        [SerializeField] StatBar[] healths;

        void LateUpdate()
        {
            if (GamePlayer.Local == null) return; // vừa rời phòng
            var mates = GamePlayer.Local.Team.Mates;
            for (int i = 0; i < rows.Length; i++)
            {
                bool shown = i < mates.Count;
                rows[i].SetActive(shown);
                if (!shown) continue;
                var mate = mates[i];
                names[i].text = mate.Health > 0 ? mate.Name.ToString() : mate.Name + " · đã chết";
                healths[i].Show(mate.Health, mate.Health > 0 && mate.Health < 20);
            }
        }
    }
}
