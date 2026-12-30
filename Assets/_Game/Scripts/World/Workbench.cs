using System.Collections.Generic;
using Unity.Netcode;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace LucDiaMoi.World
{
    /// <summary>Bàn chế tạo. Đứng gần thì làm được những món khó hơn. Ai cũng dùng chung được.</summary>
    [NoAutoStaticsCleanup] // lớp này tự dọn biến static khi bị tắt hoặc bị hủy
    public sealed class Workbench : NetworkBehaviour
    {
        const float Reach = 3.5f;

        static readonly List<Workbench> all = new List<Workbench>();

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        public static bool IsNear(Vector2 position)
        {
            foreach (var bench in all)
                if (Vector2.Distance(position, bench.transform.position) <= Reach) return true;
            return false;
        }
    }
}
