using LucDiaMoi.Player;
using LucDiaMoi.World;
using UnityEngine;
using UnityEngine.UI;

namespace LucDiaMoi.UI
{
    /// <summary>
    /// Những gì phủ lên màn hình theo nơi đang đứng: tuyết rơi, màn trắng của bão tuyết, màu nước khi lặn,
    /// cát bay ở sa mạc, tàn lửa ở vùng dung nham, lá rơi và đom đóm trong rừng, và viền đỏ khi quá nóng.
    /// Chỉ là hình ảnh trên máy này. Lạnh bao nhiêu thì PlayerStats tính.
    /// </summary>
    public sealed class WeatherView : MonoBehaviour
    {
        [SerializeField] Image stormVeil;
        [SerializeField] Image waterVeil;
        [Tooltip("Hạt tuyết, luôn nằm phía trên camera.")]
        [SerializeField] ParticleSystem snowfall;
        [Tooltip("Màn cam quanh mép màn hình ở vùng nóng.")]
        [SerializeField] Image heatVeil;
        [SerializeField] ParticleSystem dust;
        [SerializeField] ParticleSystem embers;
        [SerializeField] ParticleSystem leaves;
        [Tooltip("Chỉ có trong rừng ban đêm.")]
        [SerializeField] ParticleSystem fireflies;
        [SerializeField] float dustPerSecond = 26f;
        [SerializeField] float embersPerSecond = 20f;
        [SerializeField] float leavesPerSecond = 2.2f;
        [SerializeField] float firefliesPerSecond = 9f;

        [Header("Số bông tuyết mỗi giây và gió, tính bằng ô mỗi giây")]
        [SerializeField] float calmFlakes = 45f;
        [SerializeField] float stormFlakes = 420f;
        [SerializeField] float calmWind = -.8f;
        [SerializeField] float stormWind = -13f;

        Transform view;
        float snow, water, desert, lava, forest, hot;

        void Start() => view = Camera.main.transform;

        void OnDisable()
        {
            snow = water = desert = lava = forest = hot = 0;
            stormVeil.enabled = waterVeil.enabled = heatVeil.enabled = false;
            foreach (var particles in new[] { snowfall, dust, embers, leaves, fireflies })
                if (particles != null) particles.Clear();
        }

        void LateUpdate()
        {
            var player = GamePlayer.Local;
            if (player == null) return;
            var zone = ForestBuilder.Current.ZoneAt(player.transform.position);
            float step = Time.deltaTime / 2.5f;
            snow = Mathf.MoveTowards(snow, zone == Zone.Snow ? 1f : 0, step);
            desert = Mathf.MoveTowards(desert, zone == Zone.Desert ? 1f : 0, step);
            lava = Mathf.MoveTowards(lava, zone == Zone.Lava ? 1f : 0, step);
            forest = Mathf.MoveTowards(forest, zone == Zone.Forest ? 1f : 0, step);
            water = Mathf.MoveTowards(water, player.Diving.IsUnder ? 1f : 0, Time.deltaTime / .35f);
            float storm = snow * SnowWeather.Current.Strength;

            // Ban đêm màn trắng cũng phải tối và xanh theo, không thì sáng hơn cả lửa trại.
            var light = Color.Lerp(Color.white, new Color(.1f, .13f, .24f), DayNight.Current.Darkness);
            Show(stormVeil, storm, light);
            Show(waterVeil, water, light);

            // Càng nóng thì viền cam càng rõ và phập phồng, để không nhìn thanh Nhiệt cũng biết.
            float danger = Mathf.InverseLerp(60f, 100f, player.Stats.Warmth) * (.85f + .15f * Mathf.Sin(Time.time * 4f));
            float air = Mathf.Max(lava * .16f, desert * .14f * (1f - DayNight.Current.Darkness));
            hot = Mathf.MoveTowards(hot, Mathf.Max(danger, air), step);
            Show(heatVeil, hot, Color.Lerp(Color.white, new Color(.45f, .3f, .28f), DayNight.Current.Darkness));

            Blow(dust, desert * dustPerSecond);
            Blow(embers, lava * embersPerSecond);
            Blow(leaves, forest * leavesPerSecond);
            Blow(fireflies, forest * firefliesPerSecond * Mathf.InverseLerp(.4f, .8f, DayNight.Current.Darkness));
            snowfall.transform.position = new Vector3(view.position.x, view.position.y, 0);
            var emission = snowfall.emission;
            emission.rateOverTime = snow * Mathf.Lerp(calmFlakes, stormFlakes, storm);
            var wind = snowfall.velocityOverLifetime;
            wind.x = Mathf.Lerp(calmWind, stormWind, storm);
            wind.y = Mathf.Lerp(-2.2f, -5f, storm);
        }

        /// <summary>Đặt khung sinh hạt theo camera và chỉnh số hạt mỗi giây.</summary>
        void Blow(ParticleSystem particles, float perSecond)
        {
            particles.transform.position = new Vector3(view.position.x, view.position.y, 0);
            var emission = particles.emission;
            emission.rateOverTime = perSecond;
        }

        static void Show(Image veil, float strength, Color light)
        {
            veil.enabled = strength > .01f;
            if (veil.enabled) veil.color = new Color(light.r, light.g, light.b, strength);
        }
    }
}
