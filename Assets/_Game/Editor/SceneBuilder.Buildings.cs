using System.Linq;
using LucDiaMoi.Building;
using LucDiaMoi.Items;
using LucDiaMoi.Network;
using LucDiaMoi.World;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;

namespace LucDiaMoi.EditorTools
{
    /// <summary>Phần dựng công trình: những thứ người chơi đặt xuống đất.</summary>
    public static partial class SceneBuilder
    {
        /// <summary>Gắn Prefab vào từng món đặt được. Prefab luôn được tạo lại, còn số liệu của món thì giữ nguyên.</summary>
        static void CreateBuildings(Items items, GameData data)
        {
            SetPlaced(items.Campfire, CampfirePrefab(items.Campfire));
            SetPlaced(items.Workbench, WorkbenchPrefab(items.Workbench));
            SetPlaced(items.SleepingBag, SleepingBagPrefab(items.SleepingBag));
            SetPlaced(items.Furnace, FurnacePrefab(items.Furnace));
            SetPlaced(items.WallWood, WallPrefab("wall_wood", items.WallWood, 200));
            SetPlaced(items.WallStone, WallPrefab("wall_stone", items.WallStone, 500));
            SetPlaced(items.DoorWood, DoorPrefab("door_wood", items.DoorWood, 200));
            SetPlaced(items.DoorStone, DoorPrefab("door_stone", items.DoorStone, 500));
            SetPlaced(items.Fence, FencePrefab(items.Fence));
            SetPlaced(items.Chest, ChestPrefab(items.Chest, data));
            SetPlaced(items.Plot, PlotPrefab(items));
            SetPlaced(items.Boat, BoatPrefab(items.Boat, "boat", "boat_side", "boat_front", 200, 6.5f, .8f, 5));
            SetPlaced(items.Raft, BoatPrefab(items.Raft, "raft", "raft", "raft", 60, 4f, .65f, 0));
        }

        /// <summary>Thuyền và bè. Va chạm chỉ để biết đã đánh trúng, người bơi vẫn đi xuyên qua được.</summary>
        static GameObject BoatPrefab(ItemData item, string name, string side, string front, int health, float speed, float seat, float hidden)
        {
            var body = NewSprite(name, null, LoadSprite("Building/" + side), 0);
            var go = body.gameObject;
            go.layer = Structure.Layer;
            var area = go.AddComponent<BoxCollider2D>();
            area.isTrigger = true;
            area.size = new Vector2(2.6f, 1.1f);
            area.offset = new Vector2(0, .5f);
            var structure = MakeStructure(go, item, health);
            AssignValues(structure, ("animalShare", 1f));
            var boat = go.AddComponent<Boat>();
            Assign(boat, ("structure", structure), ("body", body), ("sideSprite", LoadSprite("Building/" + side)), ("frontSprite", LoadSprite("Building/" + front)));
            AssignValues(boat, ("speed", speed), ("seatHeight", seat), ("hiddenPixels", hidden));
            return SavePrefab(go, name);
        }

        static void SetPlaced(ItemData item, GameObject prefab)
        {
            if (item.placedPrefab != null) return; // bạn đã đổi sang Prefab khác thì giữ nguyên
            item.placedPrefab = prefab;
            EditorUtility.SetDirty(item);
        }

        /// <summary>Biến một vật thành công trình: ai ở gần cũng thấy, có độ bền và có chủ.</summary>
        static Structure MakeStructure(GameObject go, ItemData item, int health, bool tall = false)
        {
            go.AddComponent<NetworkObject>();
            go.AddComponent<NearbyOnly>();
            var body = go.GetComponent<SpriteRenderer>();
            var bar = NewHealthBar(go.transform, (body.sprite.rect.height - body.sprite.pivot.y) / 16f + .15f, out var left);
            foreach (var part in bar.GetComponentsInChildren<SpriteRenderer>()) part.sortingOrder += 5; // nổi trên mọi thứ đứng gần
            var structure = go.AddComponent<Structure>();
            Assign(structure, ("item", item), ("body", body), ("healthBar", bar), ("healthLeft", left));
            AssignValues(structure, ("maxHealth", health), ("tall", tall));
            return structure;
        }

        /// <summary>Công trình chiếm đúng một ô đất. Điểm neo của hình nằm ở mép dưới của ô.</summary>
        static GameObject NewBlock(string sprite, Vector2 size, out BoxCollider2D solid)
        {
            var go = NewSprite(sprite, null, LoadSprite("Building/" + sprite), 0).gameObject;
            go.layer = Structure.Layer;
            solid = go.AddComponent<BoxCollider2D>();
            solid.size = size;
            solid.offset = new Vector2(0, .5f);
            return go;
        }

        static GameObject WallPrefab(string name, ItemData item, int health)
        {
            var go = NewBlock(name, Vector2.one, out _);
            MakeStructure(go, item, health, true);
            return SavePrefab(go, name);
        }

        static GameObject DoorPrefab(string name, ItemData item, int health)
        {
            var go = NewBlock(name + "_closed", Vector2.one, out var solid);
            var structure = MakeStructure(go, item, health, true);
            Assign(go.AddComponent<Door>(),
                ("structure", structure), ("body", go.GetComponent<SpriteRenderer>()), ("solid", solid),
                ("closedSprite", LoadSprite($"Building/{name}_closed")), ("openSprite", LoadSprite($"Building/{name}_open")));
            return SavePrefab(go, name);
        }

        static GameObject FencePrefab(ItemData item)
        {
            var go = NewBlock("fence", Vector2.one, out _);
            Assign(go.AddComponent<Thorns>(), ("structure", MakeStructure(go, item, 150)));
            return SavePrefab(go, "fence");
        }

        static GameObject ChestPrefab(ItemData item, GameData data)
        {
            var go = NewBlock("chest", new Vector2(.96f, .7f), out _);
            Assign(go.AddComponent<Chest>(), ("structure", MakeStructure(go, item, 150)), ("data", data), ("bagPrefab", LootBagPrefab(data)));
            return SavePrefab(go, "chest");
        }

        static GameObject PlotPrefab(Items items)
        {
            var go = NewBlock("plot", Vector2.one, out var area);
            area.isTrigger = true;                                 // bước qua được
            go.GetComponent<SpriteRenderer>().sortingOrder = -2;   // nằm sát đất
            var plant = NewSprite("Cây trồng", go.transform, LoadSprite("Building/crop_berry_0"), 0);
            plant.transform.localPosition = new Vector3(0, 3 / 16f);
            plant.enabled = false;

            var plot = go.AddComponent<Plot>();
            Assign(plot, ("structure", MakeStructure(go, items.Plot, 80)), ("plant", plant));
            var so = new SerializedObject(plot);
            var crops = Property(so, "crops");
            crops.arraySize = 2;
            FillCrop(crops.GetArrayElementAtIndex(0), items.Berry, "berry", 180, 5);
            FillCrop(crops.GetArrayElementAtIndex(1), items.Mushroom, "mushroom", 240, 4);
            so.ApplyModifiedPropertiesWithoutUndo();
            return SavePrefab(go, "plot");
        }

        static void FillCrop(SerializedProperty crop, ItemData item, string art, float seconds, int harvest)
        {
            crop.FindPropertyRelative("item").objectReferenceValue = item;
            crop.FindPropertyRelative("growSeconds").floatValue = seconds;
            crop.FindPropertyRelative("harvest").intValue = harvest;
            Fill(crop.FindPropertyRelative("stages"), Enumerable.Range(0, 3).Select(i => LoadSprite($"Building/crop_{art}_{i}")).ToArray());
        }

        static GameObject FurnacePrefab(ItemData item)
        {
            var go = NewSprite("furnace", null, LoadSprite("Building/furnace"), 0).gameObject;
            var solid = go.AddComponent<CapsuleCollider2D>();
            solid.direction = CapsuleDirection2D.Horizontal;
            solid.size = new Vector2(1.7f, .9f);
            solid.offset = new Vector2(0, .4f);
            MakeStructure(go, item, 250);
            go.AddComponent<Furnace>();
            NewLight("Ánh lò", go.transform, new Vector3(0, .5f), 2.6f, new Color(1f, .62f, .32f)).intensity = .6f;
            return SavePrefab(go, "furnace");
        }

        static GameObject CampfirePrefab(ItemData item)
        {
            var go = NewProp("campfire_0", new Vector2(1.3f, .7f), .3f, out var renderer);
            var glow = NewLight("Ánh lửa", go.transform, new Vector3(0, .6f), 7.5f, new Color(1f, .74f, .42f));
            MakeStructure(go, item, 80);
            var fire = go.AddComponent<Campfire>();
            Assign(fire, ("body", renderer), ("glow", glow), ("burntOut", LoadSprite("Props/campfire_out")));
            AssignArray(fire, "flames", Enumerable.Range(0, 4).Select(i => LoadSprite("Props/campfire_" + i)).ToArray());
            return SavePrefab(go, "campfire");
        }

        static GameObject WorkbenchPrefab(ItemData item)
        {
            var go = NewProp("workbench", new Vector2(2.1f, .8f), .35f, out _);
            MakeStructure(go, item, 150);
            go.AddComponent<Workbench>();
            return SavePrefab(go, "workbench");
        }

        static GameObject SleepingBagPrefab(ItemData item)
        {
            var go = NewProp("sleeping_bag", new Vector2(2.2f, .9f), .4f, out var renderer);
            go.GetComponent<Collider2D>().isTrigger = true; // bước qua được
            renderer.sortingOrder = -1;                     // nằm sát đất, người luôn đứng trên
            MakeStructure(go, item, 60);
            go.AddComponent<SleepingBag>();
            return SavePrefab(go, "sleeping_bag");
        }
    }
}
