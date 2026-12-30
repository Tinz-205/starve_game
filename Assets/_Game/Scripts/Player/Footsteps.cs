using LucDiaMoi.Audio;
using LucDiaMoi.World;
using UnityEngine;

namespace LucDiaMoi.Player
{
    /// <summary>Tiếng bước chân theo loại nền, tiếng lội nước, chèo thuyền và lặn. Mỗi máy tự nghe từ chuyển động nhìn thấy.</summary>
    public sealed class Footsteps : MonoBehaviour
    {
        [SerializeField] GamePlayer player;
        [SerializeField] PlayerMovement movement;
        [Tooltip("Đi được chừng này ô thì có một tiếng bước.")]
        [SerializeField] float stride = 1.35f;
        [SerializeField] float othersVolume = .55f;

        Vector2 last;
        float walked;
        bool wasUnder, wasInWater;

        void OnEnable() => last = transform.position;

        void Update()
        {
            if (!player.IsSpawned) return;
            Vector2 here = transform.position;
            float moved = Vector2.Distance(here, last);
            last = here;
            if (moved > 3f) return; // vừa được đưa đi chỗ khác, không phải bước chân
            if (!player.Stats.Alive) return;

            float volume = player.IsOwner ? 1f : othersVolume;
            var ground = movement.Ground;
            bool aboard = player.Boat.Current != null;
            bool under = player.Diving.IsUnder;
            bool inWater = ground <= Ground.Shallow && !aboard;
            if (under != wasUnder || (inWater && !wasInWater)) GameAudio.Play(under || ground == Ground.Deep ? Sfx.Plunge : Sfx.Splash, here, volume);
            wasUnder = under;
            wasInWater = inWater;
            if (under) return;

            walked += moved;
            if (walked < (aboard ? stride * 2.4f : stride)) return;
            walked = 0;
            GameAudio.Play(aboard ? Sfx.Paddle : StepOn(ground), here, volume);
        }

        static Sfx StepOn(Ground ground) => ground switch
        {
            Ground.Deep => Sfx.Paddle,
            Ground.Shallow => Sfx.Splash,
            Ground.Sand or Ground.Dune => Sfx.StepSand,
            Ground.Snow or Ground.DeepSnow => Sfx.StepSnow,
            Ground.Ash or Ground.Lava => Sfx.StepStone,
            _ => Sfx.StepGrass
        };
    }
}
