using System.Collections.Generic;
using LucDiaMoi.Player;

namespace LucDiaMoi.Animals
{
    /// <summary>Một đàn thú: cùng săn một người và thay phiên nhau lao vào. Con đi một mình thì là đàn một con.</summary>
    public sealed class Pack
    {
        public readonly List<AnimalBrain> Members = new List<AnimalBrain>();

        /// <summary>Người mà cả đàn đang nhắm tới.</summary>
        public GamePlayer Prey { get; set; }
        /// <summary>Con tiếp theo được lao vào từ lúc này.</summary>
        public float NextAttack { get; set; }

        /// <summary>Mỗi lúc chỉ một con ra đòn, để người chơi còn có cơ hội né.</summary>
        public bool SomeoneAttacks
        {
            get
            {
                foreach (var member in Members)
                    if (member.IsAttacking) return true;
                return false;
            }
        }
    }
}
