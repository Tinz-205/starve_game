using System;
using UnityEngine;

namespace LucDiaMoi.Audio
{
    /// <summary>
    /// Danh sách tiếng động của game, là file _Game/Data/TiengDong. Muốn thay một tiếng thì kéo file âm thanh khác vào ô Clips.
    /// Một tiếng có nhiều file thì mỗi lần phát chọn ngẫu nhiên một file, nghe đỡ lặp.
    /// </summary>
    [CreateAssetMenu(menuName = "Lục địa mới/Danh sách tiếng động", fileName = "TiengDong")]
    public sealed class SoundBank : ScriptableObject
    {
        [Serializable]
        public struct Sound
        {
            [HideInInspector] public string name;
            public Sfx id;
            public AudioClip[] clips;
            [Range(0, 1)] public float volume;
            [Tooltip("Mỗi lần phát, giọng cao thấp lệch đi chừng này. 0,08 là lệch 8%.")]
            [Range(0, .3f)] public float pitchSpread;
            [Tooltip("Đứng xa hơn chừng này ô thì không nghe thấy.")]
            [Min(1)] public float range;
        }

        public Sound[] sounds;

        Sound[] byId;

        void OnEnable() => byId = null;

        public Sound this[Sfx id]
        {
            get
            {
                if (byId == null)
                {
                    byId = new Sound[256];
                    foreach (var sound in sounds) byId[(int)sound.id] = sound;
                }
                return byId[(int)id];
            }
        }
    }
}
