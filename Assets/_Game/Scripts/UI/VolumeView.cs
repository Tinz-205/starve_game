using LucDiaMoi.Audio;
using UnityEngine;
using UnityEngine.UI;

namespace LucDiaMoi.UI
{
    /// <summary>Hai thanh kéo chỉnh âm lượng nhạc và tiếng động. Có ở màn hình bắt đầu và ở bảng Esc.</summary>
    public sealed class VolumeView : MonoBehaviour
    {
        [SerializeField] Slider music;
        [SerializeField] Slider effects;

        float nextSample;

        void Awake()
        {
            music.onValueChanged.AddListener(value => GameAudio.MusicVolume = value);
            effects.onValueChanged.AddListener(value =>
            {
                GameAudio.EffectsVolume = value;
                if (Time.unscaledTime < nextSample) return;
                nextSample = Time.unscaledTime + .15f; // vừa kéo vừa nghe thử
                GameAudio.Play(Sfx.Click);
            });
        }

        void OnEnable()
        {
            music.SetValueWithoutNotify(GameAudio.MusicVolume);
            effects.SetValueWithoutNotify(GameAudio.EffectsVolume);
        }
    }
}
