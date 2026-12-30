using LucDiaMoi.Audio;
using LucDiaMoi.Player;
using UnityEngine;
using UnityEngine.EventSystems;

namespace LucDiaMoi.UI
{
    /// <summary>Nút "Chơi lại" trên màn hình chết.</summary>
    public sealed class RespawnButton : MonoBehaviour, IPointerClickHandler
    {
        public void OnPointerClick(PointerEventData e)
        {
            GameAudio.Play(Sfx.Click);
            GamePlayer.Local.Death.Respawn();
        }
    }
}
