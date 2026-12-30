using System;
using System.Collections.Generic;
using LucDiaMoi.Items;
using LucDiaMoi.Network;
using Unity.Netcode;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace LucDiaMoi.Building
{
    /// <summary>
    /// Luống đất: cầm quả mọng hoặc nấm bấm chuột phải để gieo, chờ chín rồi hái.
    /// Cây chín vào giờ nào được tính theo đồng hồ của phòng, nên chỉ gửi qua mạng một lần lúc gieo.
    /// </summary>
    [NoAutoStaticsCleanup] // lớp này tự dọn biến static khi bị tắt hoặc bị hủy
    public sealed class Plot : NetworkBehaviour
    {
        [Serializable]
        public struct Crop
        {
            [Tooltip("Gieo món này xuống, và cũng thu về món này.")]
            public ItemData item;
            public float growSeconds;
            [Min(1)] public int harvest;
            [Tooltip("Ba hình: mới nhú, đang lớn, đã chín.")]
            public Sprite[] stages;
        }

        static readonly List<Plot> all = new List<Plot>();

        [SerializeField] Structure structure;
        [SerializeField] SpriteRenderer plant;
        [SerializeField] Crop[] crops;

        /// <summary>0 là đất trống, 1 trở đi là cây thứ mấy trong danh sách.</summary>
        readonly NetworkVariable<byte> planted = new NetworkVariable<byte>();
        readonly NetworkVariable<double> ripeAt = new NetworkVariable<double>();

        public Structure Structure => structure;
        public bool IsEmpty => planted.Value == 0;
        public float SecondsLeft => IsEmpty || Room.Current == null ? 0 : Mathf.Max(0, (float)(ripeAt.Value - Room.Current.Now));
        public bool IsRipe => !IsEmpty && SecondsLeft <= 0;

        Crop Current => crops[planted.Value - 1];

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        void Update()
        {
            plant.enabled = !IsEmpty;
            if (IsEmpty) return;
            float grown = 1f - SecondsLeft / Current.growSeconds;
            plant.sprite = Current.stages[grown >= 1f ? 2 : grown > .4f ? 1 : 0];
        }

        public bool CanSow(ItemData item) => Array.Exists(crops, crop => crop.item == item);

        /// <summary>Chỉ máy chủ gọi.</summary>
        public void Sow(ItemData item)
        {
            int index = Array.FindIndex(crops, crop => crop.item == item);
            ripeAt.Value = Room.Current.Now + crops[index].growSeconds;
            planted.Value = (byte)(index + 1);
        }

        /// <summary>Chỉ máy chủ gọi. Hái xong thì đất trống trở lại.</summary>
        public (ItemData item, int count) Harvest()
        {
            var crop = Current;
            planted.Value = 0;
            return (crop.item, crop.harvest);
        }

        /// <summary>Luống đất nằm ngay dưới điểm này.</summary>
        public static Plot At(Vector2 point)
        {
            foreach (var plot in all)
            {
                var away = point - plot.structure.Center;
                if (Mathf.Abs(away.x) <= .5f && Mathf.Abs(away.y) <= .5f) return plot;
            }
            return null;
        }
    }
}
