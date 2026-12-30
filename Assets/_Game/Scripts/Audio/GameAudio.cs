using System;
using LucDiaMoi.Player;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace LucDiaMoi.Audio
{
    /// <summary>
    /// Nơi phát mọi tiếng động. Chỗ nào trong game cần tiếng thì gọi GameAudio.Play.
    /// Có sẵn một số AudioSource dùng luân phiên, nên không phải tạo và hủy vật thể mỗi lần phát.
    /// </summary>
    [NoAutoStaticsCleanup] // lớp này tự dọn biến static khi bị hủy
    public sealed class GameAudio : MonoBehaviour
    {
        const string EffectsKey = "AmLuongTiengDong", MusicKey = "AmLuongNhac";
        const int Voices = 28;
        const float SameSoundPause = .045f; // cùng một tiếng phát dồn trong tích tắc thì chỉ nghe to lên, nên bỏ bớt

        [SerializeField] SoundBank bank;

        readonly AudioSource[] voices = new AudioSource[Voices];
        readonly float[] lastPlayed = new float[256];
        AudioLowPassFilter muffle;
        int next;

        public static GameAudio Current { get; private set; }

        /// <summary>Âm lượng do người chơi chọn, từ 0 đến 1. Máy nhớ cho lần chơi sau.</summary>
        public static float EffectsVolume
        {
            get => PlayerPrefs.GetFloat(EffectsKey, .8f);
            set => PlayerPrefs.SetFloat(EffectsKey, value);
        }

        public static float MusicVolume
        {
            get => PlayerPrefs.GetFloat(MusicKey, .6f);
            set => PlayerPrefs.SetFloat(MusicKey, value);
        }

        void Awake()
        {
            if (Application.isBatchMode) // chương trình người chơi giả không cần nghe gì
            {
                gameObject.SetActive(false);
                return;
            }
            Current = this;
            Array.Fill(lastPlayed, -1f);
            for (int i = 0; i < Voices; i++)
            {
                voices[i] = gameObject.AddComponent<AudioSource>();
                voices[i].playOnAwake = false;
            }
            muffle = FindAnyObjectByType<AudioListener>().gameObject.AddComponent<AudioLowPassFilter>();
            muffle.cutoffFrequency = 900;
            muffle.enabled = false;
        }

        void OnDestroy()
        {
            if (Current == this) Current = null;
        }

        void Update()
        {
            var player = GamePlayer.Local;
            muffle.enabled = player != null && player.Diving.IsUnder; // lặn xuống thì mọi tiếng nghe đục đi
        }

        /// <summary>Tiếng không có vị trí: giao diện và những gì xảy ra với chính mình.</summary>
        public static void Play(Sfx id)
        {
            if (Current != null) Current.Emit(id, 1f, 0);
        }

        /// <summary>Tiếng phát ra ở một chỗ trong thế giới: càng xa càng nhỏ, và lệch sang tai trái hoặc phải.</summary>
        public static void Play(Sfx id, Vector2 where, float volume = 1f)
        {
            if (Current == null || id == Sfx.None) return;
            var player = GamePlayer.Local;
            if (player == null) return;
            var way = where - (Vector2)player.transform.position;
            float near = 1f - way.magnitude / Current.bank[id].range;
            if (near > 0) Current.Emit(id, volume * near * near, Mathf.Clamp(way.x / 14f, -.7f, .7f));
        }

        void Emit(Sfx id, float volume, float pan)
        {
            var sound = bank[id];
            if (sound.clips == null || sound.clips.Length == 0) return;
            if (Time.unscaledTime < lastPlayed[(int)id] + SameSoundPause) return;
            lastPlayed[(int)id] = Time.unscaledTime;

            var voice = voices[next];
            next = (next + 1) % Voices;
            voice.clip = sound.clips[UnityEngine.Random.Range(0, sound.clips.Length)];
            voice.volume = sound.volume * volume * EffectsVolume;
            voice.pitch = 1f + UnityEngine.Random.Range(-sound.pitchSpread, sound.pitchSpread);
            voice.panStereo = pan;
            voice.Play();
        }
    }
}
