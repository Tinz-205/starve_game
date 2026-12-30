using System;
using System.Collections.Generic;
using LucDiaMoi.Audio;
using LucDiaMoi.Building;
using LucDiaMoi.Combat;
using LucDiaMoi.Items;
using LucDiaMoi.Network;
using LucDiaMoi.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace LucDiaMoi.Player
{
    /// <summary>
    /// Chuột trái: đánh, chặt, hái. Chuột phải: ăn, uống, mặc, băng bó, đặt đồ, thêm củi, nướng, gieo hạt, cầm rìu thì tháo công trình.
    /// E: nhặt đồ trên đất, mở cửa, mở rương, mở bàn chế tạo, lên xuống thuyền.
    /// Máy của người chơi chỉ gửi "tôi đánh về hướng này", còn trúng gì và được gì là máy chủ tính.
    /// </summary>
    public sealed class PlayerActions : NetworkBehaviour
    {
        [SerializeField] GamePlayer player;
        [SerializeField] PlayerStats stats;
        [SerializeField] PlayerInventory inventory;
        [SerializeField] PlayerSprite sprite;
        [SerializeField] HeldItem held;
        [SerializeField] ItemData wood;
        [Tooltip("Hình mờ báo chỗ sắp đặt công trình.")]
        [SerializeField] SpriteRenderer ghost;

        [SerializeField] float cooldown = .6f;
        [SerializeField] float swingReach = .75f;
        [SerializeField] float swingRadius = .8f;
        [SerializeField] float useReach = 3f;
        [SerializeField] int waterPerDrink = 15;
        [SerializeField] int bareHandDamage = 4;
        [Tooltip("Trúng đòn thì con thú hoặc người kia bị đẩy lùi mạnh chừng này.")]
        [SerializeField] float pushStrength = 7f;

        readonly List<Collider2D> hits = new List<Collider2D>();
        readonly HashSet<IHittable> struck = new HashSet<IHittable>();
        Camera view;
        float readyAt;
        float serverReadyAt;
        bool attacking;

        /// <summary>Lời nhắc cho thứ ở gần dùng được bằng phím E. Để trống nếu không có gì.</summary>
        public string Prompt { get; private set; } = "";
        /// <summary>Bấm E cạnh bàn chế tạo hoặc lò nung.</summary>
        public event Action WantsCrafting;

        Vector2 Body => (Vector2)transform.position + Vector2.up * .4f;

        void Start() => view = Camera.main;

        void Update()
        {
            ghost.enabled = false;
            var mouse = Mouse.current;
            if (!IsSpawned || !IsOwner || mouse == null || !stats.Alive) return;

            var aim = AimPoint(mouse.position.ReadValue());
            ShowGhost(aim);

            UseNearby(GameKeys.Board != null && GameKeys.Board.eKey.wasPressedThisFrame);

            // Cú bấm bắt đầu trên giao diện, ví dụ kéo đồ, thì không tính là đánh.
            bool overUI = OverUI();
            if (mouse.leftButton.wasPressedThisFrame) attacking = !overUI;
            if (attacking && mouse.leftButton.isPressed) SwingAt(aim);
            else if (!overUI && (mouse.rightButton.wasPressedThisFrame || (mouse.rightButton.isPressed && KeepsBuilding(aim)))) UseAt(aim);
        }

        /// <summary>Giữ chuột phải và rê đi thì đặt liên tiếp, để xây tường cho nhanh.</summary>
        bool KeepsBuilding(Vector2 aim)
        {
            var item = inventory.Held;
            return item != null && item.kind == ItemKind.Placeable && item.onGrid && CanPlace(item, Snap(item, aim));
        }

        static bool OverUI() => EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

        /// <summary>Điểm trên bản đồ nằm dưới một điểm của màn hình.</summary>
        public Vector2 AimPoint(Vector2 screen) => view.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -view.transform.position.z));

        // ------------------------------------------------- chuột trái

        /// <summary>Đánh, chặt hoặc hái về phía một điểm. Còn đang nghỉ tay thì bỏ qua.</summary>
        public void SwingAt(Vector2 aim)
        {
            if (Time.time < readyAt) return;
            var direction = (aim - Body).normalized;
            if (direction == Vector2.zero) direction = Vector2.down;
            readyAt = Time.time + cooldown;
            ShowSwing(direction); // vung tay ngay, không chờ máy chủ trả lời
            SwingRpc(direction);
        }

        void ShowSwing(Vector2 direction)
        {
            sprite.FaceTo(direction);
            held.Swing(direction);
            var weapon = inventory.Held;
            bool sword = weapon != null && weapon.tool == ToolType.None && weapon.damage >= 15;
            GameAudio.Play(sword ? Sfx.Slash : Sfx.Swing, transform.position, IsOwner ? 1f : .6f);
        }

        [Rpc(SendTo.NotOwner, InvokePermission = RpcInvokePermission.Server)]
        void ShowSwingRpc(Vector2 direction) => ShowSwing(direction);

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void SwingRpc(Vector2 direction)
        {
            // Nới một chút vì tin gửi qua mạng tới không đều, nhưng không cho đánh nhanh hơn luật.
            if (!stats.Alive || Time.time < serverReadyAt) return;
            serverReadyAt = Time.time + cooldown * .8f;
            direction.Normalize();
            ShowSwingRpc(direction);
            player.Crafting.Stop("bận ra đòn");

            var weapon = inventory.Held;
            int damage = inventory.Held != null ? inventory.Held.damage : bareHandDamage;
            string blocked = null;
            int gathered = 0;

            var filter = new ContactFilter2D { useTriggers = true };
            Physics2D.OverlapCircle(Body + direction * swingReach, swingRadius, filter, hits);
            struck.Clear();
            foreach (var hit in hits)
            {
                if (TryPick(hit, ref gathered) || TryStrike(hit, damage, direction, weapon)) continue;
                if (!hit.TryGetComponent(out ResourceNode node) || node.IsEmpty) continue;
                if (node.Underwater != player.Diving.IsUnder)
                {
                    if (node.Underwater) blocked = "Nó ở dưới đáy. Bấm phím cách để lặn xuống";
                    continue;
                }
                if (!node.CanHarvest(weapon))
                {
                    blocked = $"Cần {node.ToolName} để {(node.BestTool == ToolType.Axe ? "chặt" : "đào")}";
                    continue;
                }
                int amount = node.AmountFor(weapon);
                bool last = amount == node.Left;
                Room.Current.Take(node, amount);
                inventory.Receive(node.Drop, amount);
                if (last)
                    foreach (var extra in node.Extras) inventory.Receive(extra.item, extra.count);
                gathered += amount;
            }

            if (gathered > 0) inventory.AddScore(gathered);
            else if (blocked != null && struck.Count == 0) inventory.Say(blocked, Sfx.Fail);
        }

        /// <summary>Cây trong luống đã chín thì hái. Ai hái cũng được, nên vườn cần có rào.</summary>
        bool TryPick(Collider2D hit, ref int gathered)
        {
            if (!hit.TryGetComponent(out Plot plot) || !plot.IsRipe || WallBefore(plot.Structure.Center)) return false;
            var (item, count) = plot.Harvest();
            inventory.Receive(item, count, Sfx.Pick);
            gathered += count;
            return true;
        }

        /// <summary>Có tường hoặc cửa đóng chắn mất rồi. Bức tường đang định đánh thì không tính.</summary>
        bool WallBefore(Vector2 point, Structure except = null)
        {
            var wall = Structure.Between(transform.position, point, true);
            return wall != null && wall != except;
        }

        /// <summary>Đánh trúng thú, người khác hoặc công trình. Mỗi cú vung chỉ tính một lần cho mỗi mục tiêu.</summary>
        bool TryStrike(Collider2D hit, int damage, Vector2 direction, ItemData weapon)
        {
            IHittable target;
            var body = hit.attachedRigidbody;
            if (body == null)
            {
                if (!hit.TryGetComponent(out Structure structure)) return false; // công trình đứng yên nên không có Rigidbody2D
                if (WallBefore(structure.Center, structure)) return true;
                target = structure;
            }
            else
            {
                if (!hit.isTrigger || body.gameObject == gameObject || !body.TryGetComponent(out target)) return false;
                if (WallBefore(body.position)) return true;
            }
            if (target.CanBeHit && struck.Add(target))
            {
                target.TakeHit(damage, direction * pushStrength, player, $"bị {player.DisplayName} đánh");
                if (weapon != null && weapon.slowSeconds > 0) target.Slow(weapon.slowSeconds);
            }
            return true;
        }

        // ------------------------------------------------- chuột phải

        /// <summary>Dùng món đang cầm vào một điểm: ăn, đặt đồ, thêm củi, nướng, hoặc uống nước ở đó.</summary>
        public void UseAt(Vector2 aim)
        {
            if (Time.time < readyAt) return;
            readyAt = Time.time + .25f;
            UseRpc(aim);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void UseRpc(Vector2 aim)
        {
            if (!stats.Alive) return;
            var item = inventory.Held;

            if (InReach(aim) && TryDismantle(item, aim)) return;
            var fire = Campfire.Near(aim, 1.1f);
            if (fire != null && !IsForSelf(item) && InReach(fire.transform.position))
            {
                UseFire(fire, item);
                return;
            }

            if (item != null && item.kind == ItemKind.Placeable)
            {
                Place(item, aim);
                return;
            }

            if (InReach(aim) && TryGarden(item, aim)) return;

            if (InReach(aim) && ForestBuilder.Current.GroundAt(aim) <= Ground.Shallow)
            {
                if (item != null && item.refilled != null)
                {
                    inventory.Bag.Set(inventory.Selected, item.refilled, 1);
                    inventory.Say("Đã đổ đầy bình nước", Sfx.Splash);
                    return;
                }
                stats.Consume(0, waterPerDrink, 0);
                inventory.Say($"+{waterPerDrink} Nước", Sfx.Drink);
                return;
            }

            inventory.UseHeld();
        }

        /// <summary>Đồ ăn chín, bình nước, băng gạc, quần áo: ngồi sát lửa bấm vào đâu cũng là dùng cho mình.</summary>
        static bool IsForSelf(ItemData item) =>
            item != null && (item.kind == ItemKind.Medicine || item.kind == ItemKind.Wearable || (item.kind == ItemKind.Food && item.cooked == null));

        void UseFire(Campfire fire, ItemData item)
        {
            if (item != null && item.cooked != null)
            {
                if (!fire.Burning)
                {
                    inventory.Say("Lửa tắt rồi, thêm gỗ đã", Sfx.Fail);
                    return;
                }
                inventory.Bag.RemoveAt(inventory.Selected, 1);
                inventory.Receive(item.cooked, 1, Sfx.Cook);
                return;
            }

            // Không cầm gì cháy được thì lấy gỗ trong túi.
            var fuel = item != null && item.fuelSeconds > 0 ? item : wood;
            if (fire.IsFull) inventory.Say("Lửa đang đủ củi");
            else if (inventory.Bag.Remove(fuel, 1))
            {
                fire.AddFuel(fuel.fuelSeconds);
                inventory.Say($"Thêm củi, lửa còn {Mathf.CeilToInt(fire.Fuel)} giây", Sfx.Fuel);
            }
            else inventory.Say("Không còn gỗ để thêm vào lửa", Sfx.Fail);
        }

        /// <summary>Gieo hạt, hái cây đã chín, hoặc xem còn bao lâu nữa thì chín.</summary>
        bool TryGarden(ItemData item, Vector2 aim)
        {
            var plot = Plot.At(aim);
            if (plot == null) return false;
            if (plot.IsRipe)
            {
                var (crop, count) = plot.Harvest();
                inventory.Receive(crop, count, Sfx.Pick);
                inventory.AddScore(count);
                return true;
            }
            if (!plot.IsEmpty)
            {
                inventory.Say($"Còn {Mathf.CeilToInt(plot.SecondsLeft)} giây nữa thì chín");
                return true;
            }
            if (item == null || !plot.CanSow(item)) return false;
            plot.Sow(item);
            inventory.Bag.RemoveAt(inventory.Selected, 1);
            inventory.Say($"Đã gieo {item.displayName.ToLower()}", Sfx.StepGrass);
            return true;
        }

        /// <summary>Cầm rìu bấm chuột phải vào công trình của mình thì tháo ra.</summary>
        bool TryDismantle(ItemData item, Vector2 aim)
        {
            if (item == null || item.tool != ToolType.Axe) return false;
            foreach (var hit in Physics2D.OverlapPointAll(aim))
            {
                if (!hit.TryGetComponent(out Structure structure)) continue;
                if (structure.UsableBy(player)) structure.Dismantle(player);
                else inventory.Say("Cái này của người khác, phải phá mới được", Sfx.Fail);
                return true;
            }
            return false;
        }

        void Place(ItemData item, Vector2 aim)
        {
            var spot = Snap(item, aim);
            if (!CanPlace(item, spot))
            {
                inventory.Say("Không đặt được ở đây", Sfx.Fail);
                return;
            }
            if (Structure.CountFor(player) >= Structure.MaxPerTeam)
            {
                inventory.Say($"Tổ đội đã đặt đủ {Structure.MaxPerTeam} công trình", Sfx.Fail);
                return;
            }
            var placed = Instantiate(item.placedPrefab, spot, Quaternion.identity);
            placed.GetComponent<NetworkObject>().Spawn();
            placed.GetComponent<Structure>().Claim(OwnerClientId);
            if (placed.TryGetComponent(out SleepingBag bed)) bed.Claim(OwnerClientId);
            inventory.Bag.RemoveAt(inventory.Selected, 1);
            inventory.Say($"Đã đặt {item.displayName.ToLower()}", item.onWater ? Sfx.Splash : Sfx.Place);
        }

        void ShowGhost(Vector2 aim)
        {
            var item = inventory.Held;
            if (item == null || item.kind != ItemKind.Placeable) return;
            var spot = Snap(item, aim);
            ghost.enabled = true;
            ghost.transform.position = spot;
            ghost.sprite = item.placedPrefab.GetComponent<SpriteRenderer>().sprite;
            ghost.color = CanPlace(item, spot) ? new Color(1, 1, 1, .6f) : new Color(1, .35f, .3f, .5f);
        }

        /// <summary>Công trình nằm giữa ô đất. Tường và rương lấp kín ô, thứ khác thì chân ở phần dưới của ô.</summary>
        static Vector2 Snap(ItemData item, Vector2 point) => new Vector2(Mathf.Floor(point.x) + .5f, Mathf.Floor(point.y) + (item.onGrid ? 0 : .25f));

        bool CanPlace(ItemData item, Vector2 spot)
        {
            if (item.onWater)
                return InReach(spot) && ForestBuilder.Current.GroundAt(spot) <= Ground.Shallow && Boat.Near(spot, item.placeRadius) == null && player.Boat.Current == null;
            var ground = ForestBuilder.Current.GroundAt(spot + Vector2.up * .1f);
            if (!InReach(item.onGrid ? spot + Vector2.up * .5f : spot) || ground < Ground.Sand || ground == Ground.Lava) return false;
            var filter = new ContactFilter2D { useTriggers = item.onGrid };
            if (item.onGrid)
            {
                Physics2D.OverlapBox(spot + Vector2.up * .5f, Vector2.one * .86f, 0, filter, hits);
                return !hits.Exists(BlocksBuilding);
            }
            return Physics2D.OverlapCircle(spot + Vector2.up * .15f, item.placeRadius, filter, hits) == 0;
        }

        /// <summary>Vật cứng, công trình khác, hoặc cây cỏ còn hái được thì chiếm chỗ. Tán lá và vùng trúng đòn thì không.</summary>
        static bool BlocksBuilding(Collider2D other) =>
            !other.isTrigger || other.TryGetComponent<Structure>(out _) || (other.TryGetComponent(out ResourceNode node) && !node.IsEmpty);

        /// <summary>Máy chủ thấy người khác trễ một nhịp, nên cho với xa hơn nửa ô.</summary>
        bool InReach(Vector2 point) => Vector2.Distance(Body, point) <= (IsOwner ? useReach : useReach + .5f);

        // ------------------------------------------------- phím E

        const float NearReach = 1.9f;
        const float PickReach = 1.6f;

        /// <summary>Tìm thứ gần nhất dùng được bằng phím E: thuyền, đồ trên đất, cửa, rương, rồi tới bàn và lò.</summary>
        void UseNearby(bool pressed)
        {
            Prompt = "";
            if (player.Boat.Current != null)
            {
                Prompt = "E để xuống thuyền";
                if (pressed) player.Boat.Leave();
                return;
            }
            // Túi đầy thì đống đồ dưới chân không được giành phím E của cửa và rương.
            var loot = LootBag.Near(transform.position, PickReach, inventory.Bag);
            bool full = loot != null && !loot.FitsIn(inventory.Bag);
            float lootDistance = loot == null || full ? NearReach : Vector2.Distance(transform.position, loot.transform.position);

            var boat = player.Diving.IsUnder ? null : player.Boat.Nearby;
            if (boat != null && (loot == null || full || Vector2.Distance(transform.position, boat.transform.position) < lootDistance))
            {
                bool mine = boat.Structure.UsableBy(player);
                Prompt = !mine ? "Thuyền này của người khác" : "E để lên thuyền";
                if (pressed && mine) player.Boat.Board(boat);
                return;
            }
            Door door = null;
            Chest chest = null;
            float best = lootDistance;
            foreach (var other in Door.All)
                if (Closer(other.Structure, ref best)) door = other;
            foreach (var other in Chest.All)
                if (Closer(other.Structure, ref best)) chest = other;

            if (chest != null)
            {
                bool mine = chest.Structure.UsableBy(player);
                Prompt = !mine ? "Rương này của người khác" : player.Chest.Current == chest ? "E để đóng rương" : "E để mở rương";
                if (pressed && mine) player.Chest.Open(player.Chest.Current == chest ? null : chest);
            }
            else if (door != null)
            {
                bool mine = door.Structure.UsableBy(player);
                Prompt = !mine ? "Cửa này của người khác" : door.IsOpen ? "E để đóng cửa" : "E để mở cửa";
                if (pressed && mine) ToggleRpc(door);
            }
            else if (loot != null && !full)
            {
                Prompt = "E để nhặt " + NameOf(loot);
                if (pressed) PickUpBagRpc();
            }
            else if (Workbench.IsNear(transform.position) || Furnace.IsNear(transform.position))
            {
                if (pressed) WantsCrafting?.Invoke();
            }
            else if (full) Prompt = $"Túi đầy, không nhặt được {NameOf(loot)}";
            else if (player.Diving.CanDive && inventory.Held == null) Prompt = player.Diving.IsUnder ? "Phím cách để ngoi lên" : "Phím cách để lặn";
        }

        static string NameOf(LootBag loot) =>
            loot.PileItem == null ? "đồ" : (loot.PileCount > 1 ? loot.PileCount + " " : "") + loot.PileItem.displayName.ToLower();

        bool Closer(Structure structure, ref float best)
        {
            float distance = Vector2.Distance(Body, structure.Center);
            if (distance >= best) return false;
            best = distance;
            return true;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void ToggleRpc(NetworkBehaviourReference target)
        {
            if (stats.Alive && target.TryGet(out Door door, NetworkManager) && Vector2.Distance(Body, door.Structure.Center) <= NearReach + .6f) door.Toggle(player);
        }

        /// <summary>Mở hoặc đóng một cánh cửa ở gần.</summary>
        public void Use(Door door) => ToggleRpc(door);

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void PickUpBagRpc()
        {
            if (!stats.Alive) return;
            var loot = LootBag.Near(transform.position, PickReach + .3f, inventory.Bag); // máy chủ thấy người khác trễ một nhịp
            if (loot == null) return;
            var item = loot.PileItem;
            int taken = loot.TakeAll(inventory.Bag);
            if (taken == 0) inventory.Say("Túi đầy rồi", Sfx.Fail);
            else inventory.Say(item == null ? "Đã nhặt lại đồ" : $"+{taken} {item.displayName}", Sfx.Pickup);
        }
    }
}
