using System.Collections.Generic;
using LucDiaMoi.Animals;
using LucDiaMoi.Items;
using LucDiaMoi.World;
using UnityEngine;

namespace LucDiaMoi.Player
{
    /// <summary>
    /// Bộ não của người chơi giả: tìm cây đá để hái, chế đồ, nhóm lửa ban đêm, ăn uống, chết thì chơi lại.
    /// Nó chỉ dùng những việc mà người thật làm được, nên máy chủ phải làm việc y như có người thật.
    /// </summary>
    [RequireComponent(typeof(GamePlayer))]
    public sealed class BotBrain : MonoBehaviour
    {
        const float ThinkSeconds = .2f;

        GamePlayer player;
        PlayerMovement movement;
        PlayerActions actions;
        Vector2? home;

        ResourceNode target;
        Vector2 goal;
        bool thirsty;
        float giveUpAt, nextThink, nextChore, respawnAt, dodgeUntil;
        Vector2 dodge, lastPosition;
        readonly List<ResourceNode> choices = new List<ResourceNode>();

        /// <param name="meetingPoint">Có thì cả đám quanh quẩn ở đó, không thì đi khắp nơi.</param>
        public void Begin(Vector2? meetingPoint)
        {
            home = meetingPoint;
            player = GetComponent<GamePlayer>();
            movement = GetComponent<PlayerMovement>();
            actions = GetComponent<PlayerActions>();
            player.Death.Respawned += GoHome;
            nextChore = Time.time + Random.value * 3f;
            GoHome();
        }

        void OnDestroy()
        {
            if (player != null) player.Death.Respawned -= GoHome;
        }

        void GoHome()
        {
            if (home.HasValue) movement.TeleportTo(home.Value + Random.insideUnitCircle * 6f);
            target = null;
        }

        void Update()
        {
            if (player == null || !player.IsSpawned || Time.time < nextThink) return;
            nextThink = Time.time + ThinkSeconds;

            if (!player.Stats.Alive)
            {
                movement.Autopilot = Vector2.zero;
                if (respawnAt == 0) respawnAt = Time.time + Random.Range(3f, 6f);
                else if (Time.time > respawnAt)
                {
                    respawnAt = 0;
                    player.Death.Respawn();
                }
                return;
            }

            if (FightBack()) return;
            if (player.Crafting.IsWorking) // vung tay là hỏng việc, nên đứng yên chờ xong
            {
                movement.Autopilot = Vector2.zero;
                return;
            }
            if (Time.time > nextChore)
            {
                nextChore = Time.time + 2.5f;
                if (DoChore()) return;
            }
            if (Time.time > giveUpAt || (!thirsty && (target == null || target.IsEmpty))) Choose();
            Act();
        }

        /// <summary>Thú dữ lại gần thì cầm vũ khí tốt nhất và đánh trả.</summary>
        bool FightBack()
        {
            Animal closest = null;
            float best = 2.6f;
            foreach (var animal in Animal.All)
            {
                // Trong chương trình này mỗi người chơi giả có thế giới riêng, chỉ nhìn thú trong thế giới của mình.
                if (animal.NetworkManager != player.NetworkManager || !animal.CanBeHit || animal.Data.damage == 0) continue;
                float distance = Vector2.Distance(animal.transform.position, transform.position);
                if (distance >= best || (animal.Data.temperament == Temperament.Defensive && animal.HealthShare >= 1f)) continue;
                best = distance;
                closest = animal;
            }
            if (closest == null) return false;

            int weapon = SlotOf(item => item.damage >= 10);
            if (weapon >= 0 && weapon != player.Inventory.Selected) player.Inventory.Select(weapon);
            movement.Autopilot = Vector2.zero;
            actions.SwingAt((Vector2)closest.transform.position + Vector2.up * .3f);
            return true;
        }

        void Act()
        {
            Vector2 position = transform.position;
            var way = goal - position;
            if (way.magnitude > .9f)
            {
                // Đi mà không nhích được là đang vướng cây, thử lách sang một bên.
                if (Time.time > dodgeUntil && Vector2.Distance(position, lastPosition) < .2f && movement.Direction != Vector2.zero)
                {
                    dodge = Vector2.Perpendicular(way.normalized) * (Random.value < .5f ? 1f : -1f);
                    dodgeUntil = Time.time + .6f;
                }
                movement.Autopilot = Time.time < dodgeUntil ? dodge : way.normalized;
                lastPosition = position;
                return;
            }

            movement.Autopilot = Vector2.zero;
            if (thirsty)
            {
                actions.UseAt(goal);
                thirsty = player.Stats.Water < 90;
            }
            else if (target != null) actions.SwingAt((Vector2)target.transform.position + Vector2.up * .2f);
        }

        /// <summary>Chọn việc tiếp theo: khát thì tìm nước, không thì tìm một thứ gần đó để hái.</summary>
        void Choose()
        {
            Vector2 center = home ?? (Vector2)transform.position;
            giveUpAt = Time.time + Random.Range(10f, 18f);
            target = null;

            thirsty = player.Stats.Water < 50 && FindWater(transform.position, out goal);
            if (thirsty) return;

            choices.Clear();
            foreach (var node in ForestBuilder.Current.Nodes)
                if (node != null && !node.IsEmpty && Vector2.Distance(node.transform.position, center) < 12f && CanHarvest(node)) choices.Add(node);

            if (choices.Count > 0)
            {
                target = choices[Random.Range(0, choices.Count)];
                goal = target.transform.position;
            }
            else goal = center + Random.insideUnitCircle * 14f;
        }

        bool CanHarvest(ResourceNode node)
        {
            if (node.Underwater) return false;
            if (node.CanHarvest(null)) return true;
            return SlotOf(node.CanHarvest) >= 0;
        }

        static bool FindWater(Vector2 from, out Vector2 spot)
        {
            spot = from;
            float best = float.MaxValue;
            for (int i = 0; i < 300; i++)
            {
                var point = from + Random.insideUnitCircle * 40f;
                float distance = Vector2.Distance(from, point);
                if (distance >= best || ForestBuilder.Current.GroundAt(point) != Ground.Shallow) continue;
                best = distance;
                spot = point;
            }
            return best < float.MaxValue;
        }

        /// <summary>Việc lặt vặt: ăn, chế đồ, nhóm lửa, cầm đúng công cụ. Trả về true nếu vừa bận tay.</summary>
        bool DoChore()
        {
            int food = SlotOf(item => item.kind == ItemKind.Food && item.food > 0);
            if (player.Stats.Food < 60 && food >= 0) return Use(food, (Vector2)transform.position + Vector2.up * .5f);

            int coat = SlotOf(item => item.kind == ItemKind.Wearable);
            if (coat >= 0 && player.Inventory.Worn == null) return Use(coat, transform.position);

            // Ban đêm thì nhóm lửa, còn tường và những thứ khác thì thỉnh thoảng đặt.
            int build = SlotOf(item => item.kind == ItemKind.Placeable && !item.onWater && (item.onGrid ? Random.value < .5f : DayNight.Current.IsNight));
            if (build >= 0) return Use(build, (Vector2)transform.position + Random.insideUnitCircle.normalized * 1.8f);

            var recipes = player.Inventory.Data.recipes;
            var recipe = recipes[Random.Range(0, recipes.Length)];
            if (player.Inventory.Bag.CanCraft(recipe) && SlotOf(item => item == recipe.result) < 0) player.Crafting.Craft(recipe);

            // Cầm công cụ hợp với thứ đang hái, ban đêm thì cầm đuốc nếu có.
            int torch = DayNight.Current.IsNight ? SlotOf(item => item.lightRadius > 0) : -1;
            int tool = torch >= 0 ? torch : target != null ? SlotOf(item => item.tool != ToolType.None && item.tool == target.BestTool && target.CanHarvest(item)) : -1;
            if (tool >= 0 && tool != player.Inventory.Selected) player.Inventory.Select(tool);
            return false;
        }

        bool Use(int slot, Vector2 aim)
        {
            if (player.Inventory.Selected != slot) player.Inventory.Select(slot);
            actions.UseAt(aim);
            return true;
        }

        /// <summary>Tìm trong tám ô đồ nhanh, vì chỉ những ô đó mới cầm lên tay được.</summary>
        int SlotOf(System.Predicate<ItemData> wanted)
        {
            for (int i = 0; i < Inventory.QuickSlots; i++)
            {
                var item = player.Inventory.Bag[i].Item;
                if (item != null && wanted(item)) return i;
            }
            return -1;
        }
    }
}
