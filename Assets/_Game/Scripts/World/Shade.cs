using LucDiaMoi.Building;
using UnityEngine;

namespace LucDiaMoi.World
{
    /// <summary>Bóng râm: chỗ sát bên tảng đá lớn, cây, xương rồng, hoặc bên tường nhà.</summary>
    public static class Shade
    {
        const float Reach = 1.15f;
        static readonly Collider2D[] near = new Collider2D[8];

        public static bool At(Vector2 position)
        {
            var solid = new ContactFilter2D { useTriggers = false };
            int count = Physics2D.OverlapCircle(position + Vector2.up * .2f, Reach, solid, near);
            for (int i = 0; i < count; i++)
            {
                if (near[i].TryGetComponent(out ResourceNode node) && node.CastsShade && !node.IsEmpty) return true;
                if (near[i].TryGetComponent(out Structure structure) && structure.Tall) return true;
            }
            return false;
        }
    }
}
