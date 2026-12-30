using System;
using System.Collections.Generic;
using LucDiaMoi.Audio;
using LucDiaMoi.Building;
using LucDiaMoi.Items;
using LucDiaMoi.Network;
using LucDiaMoi.World;
using Unity.Netcode;
using UnityEngine;

namespace LucDiaMoi.Player
{
    /// <summary>
    /// Chế đồ. Mỗi món tốn một khoảng thời gian riêng, ghi trong công thức của món đó (craftSeconds).
    /// Nguyên liệu chỉ bị lấy lúc làm xong, nên dừng giữa chừng không mất gì.
    /// Máy chủ tính giờ. Ai đứng gần cũng biết người này đang chế gì, để vẽ hiệu ứng.
    /// </summary>
    public sealed class PlayerCrafting : NetworkBehaviour
    {
        const int MaxCount = 99;

        [SerializeField] GamePlayer player;
        [SerializeField] GameData data;

        readonly NetworkVariable<CraftJob> job = new NetworkVariable<CraftJob>();
        readonly HashSet<RecipeData> crafted = new HashSet<RecipeData>(); // chỉ máy chủ dùng

        /// <summary>Công thức đang làm, rảnh tay thì là null.</summary>
        public RecipeData Current => RecipeOf(job.Value);
        public bool IsWorking => job.Value.Recipe > 0;
        /// <summary>Còn phải làm mấy lần, tính cả lần đang làm dở.</summary>
        public int Count => job.Value.Count;
        /// <summary>Số giây đã làm của món hiện tại.</summary>
        public float Elapsed => IsWorking ? Mathf.Max(0, (float)(NetworkManager.ServerTime.Time - job.Value.StartedAt)) : 0;
        /// <summary>Từ 0 đến 1.</summary>
        public float Progress => IsWorking ? Mathf.Clamp01(Elapsed / Current.craftSeconds) : 0;

        /// <summary>Vừa làm xong một món. Có ở mọi máy đang thấy nhân vật này.</summary>
        public event Action<RecipeData> Finished;

        RecipeData RecipeOf(CraftJob value) => value.Recipe > 0 ? data.recipes[value.Recipe - 1] : null;

        public override void OnNetworkSpawn()
        {
            job.OnValueChanged += OnJobChanged;
            if (IsServer) player.Stats.Died += OnDied;
        }

        public override void OnNetworkDespawn()
        {
            job.OnValueChanged -= OnJobChanged;
            player.Stats.Died -= OnDied;
        }

        void OnJobChanged(CraftJob before, CraftJob now)
        {
            if (now.Done != before.Done && before.Recipe > 0) Finished?.Invoke(RecipeOf(before));
        }

        // ------------------------------------------------- người chơi gọi trên máy mình

        /// <summary>Bắt đầu chế. Đang chế đúng món này rồi thì làm thêm một cái nữa.</summary>
        public void Craft(RecipeData recipe) => CraftRpc((byte)Array.IndexOf(data.recipes, recipe));

        public void Cancel() => CancelRpc();

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void CraftRpc(byte index)
        {
            if (!player.Stats.Alive || index >= data.recipes.Length) return;
            var recipe = data.recipes[index];
            var bag = player.Inventory.Bag;
            if (IsWorking && recipe != Current)
            {
                Say($"Đang {Verb(Current)} {Name(Current)}, chờ xong đã", Sfx.Fail);
                return;
            }
            int count = Count + 1;
            string problem = !bag.CanCraft(recipe, count) ? (IsWorking ? "Không đủ nguyên liệu làm thêm" : "Không đủ nguyên liệu")
                : MissingPlace(recipe) ?? (bag.HasRoomAfter(recipe) ? null : "Túi đầy rồi");
            if (problem != null || count > MaxCount)
            {
                if (problem != null) Say(problem, Sfx.Fail);
                return;
            }

            var next = job.Value;
            next.Recipe = (byte)(index + 1);
            next.Count = (byte)count;
            if (!IsWorking) next.StartedAt = NetworkManager.ServerTime.Time;
            job.Value = next;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void CancelRpc() => Stop("");

        // ------------------------------------------------- chỉ máy chủ gọi

        /// <summary>Dừng tay, nguyên liệu còn nguyên trong túi. Lý do được báo cho người chơi.</summary>
        public void Stop(string reason)
        {
            if (!IsWorking) return;
            Say($"Dừng {Verb(Current)} {Name(Current)}" + (reason.Length > 0 ? ": " + reason : ""), Sfx.Fail);
            Clear();
        }

        void Clear() => job.Value = new CraftJob { Done = job.Value.Done };

        /// <summary>Chết là chơi lại như người mới, nên món nào cũng lại là món mới.</summary>
        void OnDied()
        {
            Clear();
            crafted.Clear();
        }

        void Update()
        {
            if (!IsSpawned || !IsServer || !IsWorking) return;
            var recipe = Current;
            string place = MissingPlace(recipe);
            if (place != null) Stop(place.ToLower());
            else if (!player.Inventory.Bag.CanCraft(recipe)) Stop("không còn đủ nguyên liệu");
            else if (Elapsed >= recipe.craftSeconds) Finish(recipe);
        }

        void Finish(RecipeData recipe)
        {
            if (!player.Inventory.Bag.Craft(recipe))
            {
                Stop("túi đầy rồi");
                return;
            }
            Say($"Đã {Verb(recipe)} {Name(recipe)}", recipe.needsFire ? Sfx.Cook : Sfx.Craft);
            if (crafted.Add(recipe)) player.Inventory.AddScore(10); // chế món mới lần đầu thì được điểm

            bool more = Count > 1;
            job.Value = new CraftJob
            {
                Recipe = more ? job.Value.Recipe : (byte)0,
                Count = (byte)(Count - 1),
                Done = (byte)(job.Value.Done + 1),
                StartedAt = NetworkManager.ServerTime.Time
            };
        }

        /// <summary>Món cần bàn, lò hoặc lửa mà không đứng cạnh thì trả về lời nhắc. Đủ rồi thì là null.</summary>
        string MissingPlace(RecipeData recipe)
        {
            if (recipe.needsBench && !Workbench.IsNear(transform.position)) return "Phải đứng cạnh bàn chế tạo";
            if (recipe.needsFurnace && !Furnace.IsNear(transform.position)) return "Phải đứng cạnh lò nung";
            if (recipe.needsFire && !Campfire.WarmAt(transform.position)) return "Phải đứng cạnh lửa trại đang cháy";
            return null;
        }

        static string Verb(RecipeData recipe) => recipe.needsFire ? "nấu" : "chế";
        static string Name(RecipeData recipe) => recipe.result.displayName.ToLower();
        void Say(string text, Sfx sound) => player.Inventory.Say(text, sound);
    }
}
