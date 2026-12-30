using LucDiaMoi.Audio;
using UnityEngine;

namespace LucDiaMoi.Animals
{
    /// <summary>Tiếng của con thú, chạy trên mọi máy: gầm khi sắp đánh, tiếng cắn, tiếng chui lên khỏi cát, thỉnh thoảng kêu lúc rảnh.</summary>
    public sealed class AnimalVoice : MonoBehaviour
    {
        [SerializeField] Animal animal;
        [Tooltip("Vừa kêu xong thì nghỉ chừng này giây, để cả đàn không gầm liên tục.")]
        [SerializeField] float pauseSeconds = 3f;

        Pose last;
        float quietUntil, nextIdleCall;

        void OnEnable()
        {
            last = Pose.Idle;
            nextIdleCall = Time.time + Random.Range(4f, 25f);
        }

        void Update()
        {
            if (!animal.IsSpawned) return;
            var pose = animal.Pose;
            if (pose != last)
            {
                React(last, pose);
                last = pose;
            }
            if (Time.time < nextIdleCall) return;
            nextIdleCall = Time.time + Random.Range(12f, 32f);
            bool gentle = animal.Data.temperament is Temperament.Timid or Temperament.Defensive;
            if (gentle && pose <= Pose.Walk) Call(.6f);
        }

        void React(Pose before, Pose now)
        {
            if (animal.Data.burrows && (before == Pose.Hide || now == Pose.Hide)) GameAudio.Play(Sfx.Rustle, transform.position);
            if (now == Pose.Dead) GameAudio.Play(animal.Data.boss ? animal.Data.voice : Sfx.AnimalDie, transform.position);
            else if (now == Pose.Strike) GameAudio.Play(animal.Data.attackSound, transform.position);
            else if (now == Pose.Ready) Call(1f);
        }

        void Call(float volume)
        {
            if (Time.time < quietUntil) return;
            quietUntil = Time.time + (animal.Data.boss ? pauseSeconds * 2.5f : pauseSeconds);
            GameAudio.Play(animal.Data.voice, transform.position, volume);
        }
    }
}
