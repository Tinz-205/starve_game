using LucDiaMoi.Player;
using UnityEngine;

namespace LucDiaMoi.Combat
{
    /// <summary>Thứ có thể bị đánh trúng: thú và người chơi. Chỉ máy chủ gọi.</summary>
    public interface IHittable
    {
        bool CanBeHit { get; }

        /// <param name="push">Hướng và độ mạnh của cú đẩy lùi.</param>
        /// <param name="attacker">Người chơi vừa đánh. Bị thú cắn thì để null.</param>
        /// <param name="reason">Ghi vào màn hình chết, ví dụ "bị sói xám cắn".</param>
        void TakeHit(int damage, Vector2 push, GamePlayer attacker, string reason);

        /// <summary>Đi chậm bằng một nửa trong chừng này giây, ví dụ khi trúng kiếm băng lam.</summary>
        void Slow(float seconds);
    }
}
