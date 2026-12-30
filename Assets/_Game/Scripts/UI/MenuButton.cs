using System;
using LucDiaMoi.Audio;
using UnityEngine;
using UnityEngine.EventSystems;

namespace LucDiaMoi.UI
{
    /// <summary>Nút bấm đơn giản, chỉ báo là đã được bấm.</summary>
    public sealed class MenuButton : MonoBehaviour, IPointerClickHandler
    {
        public event Action Clicked;

        public void OnPointerClick(PointerEventData e)
        {
            GameAudio.Play(Sfx.Click);
            Clicked?.Invoke();
        }
    }
}
