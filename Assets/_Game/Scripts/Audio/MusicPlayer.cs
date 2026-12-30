using System;
using LucDiaMoi.Animals;
using LucDiaMoi.Player;
using LucDiaMoi.World;
using UnityEngine;

namespace LucDiaMoi.Audio
{
    /// <summary>
    /// Nhạc nền và tiếng môi trường, đổi theo vùng, theo giờ, theo thời tiết. Mọi thứ lên xuống từ từ chứ không cắt ngang.
    /// Hết một bản nhạc thì nghỉ một lúc, chỉ còn tiếng gió tiếng chim, để nghe lâu không chán.
    /// </summary>
    public sealed class MusicPlayer : MonoBehaviour
    {
        [Header("Nhạc theo vùng: rừng, tuyết, biển, sa mạc, dung nham")]
        [SerializeField] AudioClip[] zoneMusic;
        [SerializeField] AudioClip nightMusic;
        [SerializeField] AudioClip bossMusic;

        [Header("Tiếng môi trường, cùng thứ tự")]
        [SerializeField] AudioClip[] zoneAmbience;
        [SerializeField] AudioClip nightAmbience;
        [SerializeField] AudioClip stormAmbience;
        [SerializeField] AudioClip underwaterAmbience;
        [SerializeField] AudioClip fireAmbience;

        [Header("Cách phát")]
        [SerializeField] float fadeSeconds = 3f;
        [Tooltip("Nghỉ bao lâu trước khi phát bản tiếp theo.")]
        [SerializeField] float restSeconds = 35f;
        [Tooltip("Qua vùng khác được chừng này giây thì mới đổi nhạc, để đi dọc ranh giới không bị đổi liên tục.")]
        [SerializeField] float settleSeconds = 4f;
        [SerializeField] float bossDistance = 18f;
        [SerializeField] float fireDistance = 9f;

        /// <summary>Một tiếng lặp mãi, âm lượng trôi dần tới mức cần có.</summary>
        sealed class Layer
        {
            readonly AudioSource source;
            readonly float loudest;
            float level;

            public Layer(GameObject owner, AudioClip clip, float loudest)
            {
                source = owner.AddComponent<AudioSource>();
                source.clip = clip;
                source.loop = true;
                source.playOnAwake = false;
                this.loudest = loudest;
            }

            public void Move(float target, float speed)
            {
                level = Mathf.MoveTowards(level, target, speed * Time.unscaledDeltaTime);
                source.volume = level * loudest * GameAudio.EffectsVolume;
                if (level > 0 && !source.isPlaying) source.Play();
                else if (level <= 0 && source.isPlaying) source.Stop();
            }
        }

        AudioSource music;
        AudioClip wanted, candidate;
        float musicLevel, candidateSince, restUntil;
        bool played;
        Layer[] zones;
        Layer night, storm, underwater, fire;

        void Start()
        {
            music = gameObject.AddComponent<AudioSource>();
            music.playOnAwake = false;
            zones = Array.ConvertAll(zoneAmbience, clip => new Layer(gameObject, clip, .5f));
            night = new Layer(gameObject, nightAmbience, .5f);
            storm = new Layer(gameObject, stormAmbience, .8f);
            underwater = new Layer(gameObject, underwaterAmbience, .7f);
            fire = new Layer(gameObject, fireAmbience, .55f);
        }

        void Update()
        {
            var player = GamePlayer.Local;
            bool playing = player != null;
            Vector2 here = playing ? player.transform.position : Vector2.zero;
            var zone = playing ? ForestBuilder.Current.ZoneAt(here) : Zone.Forest;
            float dark = playing ? DayNight.Current.Darkness : 0;

            PlayMusic(Choose(playing, zone, dark, here));
            PlayAmbience(playing, zone, dark, here, playing && player.Diving.IsUnder);
        }

        // ------------------------------------------------- nhạc

        AudioClip Choose(bool playing, Zone zone, float dark, Vector2 here)
        {
            if (!playing) return zoneMusic[0];
            if (BossNear(here)) return bossMusic;
            return dark > .5f && zone != Zone.Lava ? nightMusic : zoneMusic[(int)zone];
        }

        bool BossNear(Vector2 here)
        {
            foreach (var animal in Animal.All)
                if (animal.Data.boss && animal.IsSpawned && !animal.Dead && Vector2.Distance(animal.transform.position, here) < bossDistance) return true;
            return false;
        }

        void PlayMusic(AudioClip clip)
        {
            if (clip != candidate)
            {
                candidate = clip;
                candidateSince = Time.unscaledTime;
            }
            bool urgent = clip == bossMusic || wanted == null;
            if (clip != wanted && (urgent || Time.unscaledTime > candidateSince + settleSeconds))
            {
                wanted = clip;
            }

            bool right = music.clip == wanted;
            musicLevel = Mathf.MoveTowards(musicLevel, right ? 1f : 0, Time.unscaledDeltaTime / fadeSeconds);
            if (!right && musicLevel <= 0) // bản cũ đã nhỏ hẳn thì mới đổi
            {
                music.Stop();
                music.clip = wanted;
                music.loop = wanted == bossMusic;
                played = false;
                restUntil = 0;
            }
            else if (right && !music.isPlaying)
            {
                if (played) // vừa hết bản
                {
                    played = false;
                    restUntil = Time.unscaledTime + restSeconds;
                }
                else if (Time.unscaledTime >= restUntil)
                {
                    played = true;
                    music.Play();
                }
            }
            music.volume = musicLevel * GameAudio.MusicVolume * .7f;
        }

        // ------------------------------------------------- tiếng môi trường

        void PlayAmbience(bool playing, Zone zone, float dark, Vector2 here, bool under)
        {
            float speed = 1f / fadeSeconds;
            float open = under ? 0 : 1f; // dưới nước thì chỉ nghe tiếng nước
            float snowstorm = zone == Zone.Snow && playing ? SnowWeather.Current.Strength : 0;
            for (int i = 0; i < zones.Length; i++)
            {
                float level = (int)zone == i ? open : 0;
                if (i == (int)Zone.Forest) level *= 1f - dark; // chim ngủ, dế thay ca
                if (i == (int)Zone.Snow) level *= 1f - snowstorm;
                if (i == (int)Zone.Sea && playing) level = open * NearSea(here);
                zones[i].Move(level, speed);
            }
            bool crickets = zone is Zone.Forest or Zone.Desert;
            night.Move(crickets ? dark * open : 0, speed);
            storm.Move(snowstorm * open, speed);
            underwater.Move(under ? 1f : 0, 3f);
            fire.Move(playing ? NearFire(here) * open : 0, 2f);
        }

        /// <summary>Đứng trên bờ đã nghe tiếng sóng, càng ra gần nước càng rõ.</summary>
        static float NearSea(Vector2 here) =>
            Mathf.InverseLerp(-12f, 2f, ForestBuilder.Current.Map.OffShore(Mathf.FloorToInt(here.x), Mathf.FloorToInt(here.y)));

        float NearFire(Vector2 here)
        {
            var nearest = Campfire.BurningNear(here, fireDistance);
            return nearest == null ? 0 : 1f - Vector2.Distance(here, nearest.transform.position) / fireDistance;
        }
    }
}
