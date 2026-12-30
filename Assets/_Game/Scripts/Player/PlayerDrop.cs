using LucDiaMoi.Audio;
using LucDiaMoi.Building;
using LucDiaMoi.Items;
using LucDiaMoi.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LucDiaMoi.Player
{
    /// <summary>
    /// Bỏ đồ trong túi xuống đất. Kéo một ô ra khỏi bảng thì bỏ cả ô (xem SlotView).
    /// Q bỏ một món đang cầm, Shift + Q bỏ hết. Ai đi ngang cũng nhặt được bằng E.
    /// </summary>
    public sealed class PlayerDrop : NetworkBehaviour
    {
        [SerializeField] GamePlayer player;
        [SerializeField] LootBag bagPrefab;
        [Tooltip("Đồ rơi cách chân xa nhất chừng này ô.")]
        [SerializeField] float throwReach = 1.2f;
        [Tooltip("Cùng món nằm gần nhau chừng này ô thì dồn thành một đống.")]
        [SerializeField] float mergeRadius = .8f;

        void Update()
        {
            if (!IsSpawned || !IsOwner || !player.Stats.Alive || Mouse.current == null) return;
            var keyboard = GameKeys.Board;
            if (keyboard != null && keyboard.qKey.wasPressedThisFrame && player.Inventory.Held != null)
                Drop(player.Inventory.Selected, keyboard.shiftKey.isPressed, Mouse.current.position.ReadValue());
        }

        /// <summary>Bỏ đồ ở một ô về phía một điểm trên màn hình.</summary>
        public void Drop(int slot, bool wholeStack, Vector2 screenPoint) => DropRpc((byte)slot, wholeStack, player.Actions.AimPoint(screenPoint));

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        void DropRpc(byte index, bool wholeStack, Vector2 aim)
        {
            var bag = player.Inventory.Bag;
            if (!player.Stats.Alive || index >= bag.Size || bag[index].IsEmpty) return;
            if (index == Inventory.BackSlot && bag.PackInUse)
            {
                player.Inventory.Say("Lấy hết đồ trong balo ra đã", Sfx.Fail);
                return;
            }

            var item = bag[index].Item;
            int count = wholeStack ? bag[index].Count : 1;
            var spot = LandingSpot(aim);
            var pile = LootBag.PileOf(item, spot, mergeRadius);
            if (pile == null)
            {
                pile = Instantiate(bagPrefab, spot, Quaternion.identity);
                pile.NetworkObject.Spawn();
            }
            pile.AddToPile(item, count);
            bag.RemoveAt(index, count);
            player.Inventory.Say($"Đã bỏ {(count > 1 ? count + " " : "")}{item.displayName.ToLower()}", Sfx.Place);
        }

        /// <summary>Rơi về phía con trỏ. Đứng trên bờ thì không để đồ văng xuống nước. Dung nham hoặc vật cứng chắn thì rơi ngay dưới chân.</summary>
        Vector2 LandingSpot(Vector2 aim)
        {
            Vector2 feet = transform.position;
            var spot = feet + Vector2.ClampMagnitude(aim - feet, throwReach);
            var ground = ForestBuilder.Current.GroundAt(spot);
            bool intoWater = ground < Ground.Sand && ForestBuilder.Current.GroundAt(feet) >= Ground.Sand;
            if (intoWater || ground == Ground.Lava || Structure.Between(feet, spot, true) != null) return feet;
            foreach (var hit in Physics2D.OverlapCircleAll(spot, .2f))
                if (!hit.isTrigger && hit.attachedRigidbody == null) return feet;
            return spot;
        }
    }
}
