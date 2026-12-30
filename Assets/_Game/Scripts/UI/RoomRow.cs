using System;
using LucDiaMoi.Network;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LucDiaMoi.UI
{
    /// <summary>Một phòng trong danh sách. Bấm vào là xin vào phòng.</summary>
    public sealed class RoomRow : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] Text title;
        [SerializeField] Text detail;

        RoomFinder.RoomInfo room;

        public event Action<RoomFinder.RoomInfo> Clicked;

        public void Show(RoomFinder.RoomInfo info)
        {
            room = info;
            title.text = info.name;
            detail.text = info.version == GameSession.Version ? $"{info.players}/{info.max} người · {info.Address}" : "Khác bản game, không vào được";
        }

        public void OnPointerClick(PointerEventData e) => Clicked?.Invoke(room);
    }
}
