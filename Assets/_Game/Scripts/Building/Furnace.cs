using System.Collections.Generic;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

namespace LucDiaMoi.Building
{
    /// <summary>Lò nung. Đứng gần thì nung được quặng thành thỏi trong bảng chế đồ.</summary>
    [NoAutoStaticsCleanup] // lớp này tự dọn biến static khi bị tắt hoặc bị hủy
    public sealed class Furnace : MonoBehaviour
    {
        const float Reach = 3.5f;

        static readonly List<Furnace> all = new List<Furnace>();

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        public static bool IsNear(Vector2 position)
        {
            foreach (var furnace in all)
                if (Vector2.Distance(position, furnace.transform.position) <= Reach) return true;
            return false;
        }
    }
}
