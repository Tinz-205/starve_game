using System.Collections.Generic;
using System.Linq;
using LucDiaMoi.Items;
using LucDiaMoi.World;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace LucDiaMoi.EditorTools
{
    /// <summary>Phần dựng nền đất và mọi thứ hái lượm được trên cả năm vùng.</summary>
    public static partial class SceneBuilder
    {
        static void CreateForest(Items items)
        {
            var root = new GameObject("Bản đồ");
            var grid = root.AddComponent<Grid>();
            grid.cellSize = Vector3.one;

            var half = new Vector3(-.5f, -.5f, 0);
            var deep = NewTilemap("Nước sâu", root.transform, half, -40);
            var shallow = NewTilemap("Nước nông", root.transform, half, -39);
            var sand = NewTilemap("Cát", root.transform, half, -38);
            var grass = NewTilemap("Cỏ", root.transform, half, -37);

            var snow = NewTilemap("Tuyết", root.transform, half, -36);
            var drift = NewTilemap("Tuyết dày", root.transform, half, -35);

            var dune = NewTilemap("Cồn cát", root.transform, half, -34);
            var ash = NewTilemap("Đất tro", root.transform, half, -33);
            var lava = NewTilemap("Dung nham", root.transform, half, -32);
            lava.GetComponent<TilemapRenderer>().sharedMaterial = UnlitMaterial(); // tự phát sáng, đêm tối vẫn thấy rõ

            var border = new GameObject("Mép bản đồ").AddComponent<EdgeCollider2D>();
            border.transform.SetParent(root.transform, false);

            var builder = root.AddComponent<ForestBuilder>();
            Assign(builder,
                ("deepMap", deep), ("shallowMap", shallow), ("sandMap", sand), ("grassMap", grass), ("snowMap", snow), ("driftMap", drift),
                ("duneMap", dune), ("ashMap", ash), ("lavaMap", lava),
                ("mapBorder", border));
            AssignArray(builder, "deepTiles", new[] { MakeTile("deep_0"), MakeTile("deep_1") });
            AssignArray(builder, "shallowTiles", MaskTiles("shallow"));
            AssignArray(builder, "sandTiles", MaskTiles("sand"));
            AssignArray(builder, "grassTiles", MaskTiles("grass"));
            AssignArray(builder, "fullGrassTiles", new[] { 0, 1, 3, 2, 4, 5 }.Select(i => MakeTile("grass_full_" + i)).ToArray());
            AssignArray(builder, "snowTiles", MaskTiles("snow"));
            AssignArray(builder, "fullSnowTiles", new[] { 0, 1, 2, 3 }.Select(i => MakeTile("snow_full_" + i)).ToArray());
            AssignArray(builder, "driftTiles", MaskTiles("drift"));
            AssignArray(builder, "fullDriftTiles", new[] { 0, 1, 2 }.Select(i => MakeTile("drift_full_" + i)).ToArray());

            AssignArray(builder, "duneTiles", MaskTiles("dune"));
            AssignArray(builder, "fullDuneTiles", new[] { 2, 0, 1, 3 }.Select(i => MakeTile("dune_full_" + i)).ToArray());
            AssignArray(builder, "ashTiles", MaskTiles("ash"));
            AssignArray(builder, "fullAshTiles", new[] { 0, 2, 1, 3 }.Select(i => MakeTile("ash_full_" + i)).ToArray());
            AssignArray(builder, "lavaTiles", MaskTiles("lava"));
            AssignArray(builder, "fullLavaTiles", Enumerable.Range(0, 9).Select(LavaTile).ToArray());

            AssignProps(builder, new Dictionary<PropKind, GameObject[]>
            {
                [PropKind.TreeRound] = new[] { TreePrefab("tree_round_a", 1.5f, items.Wood), TreePrefab("tree_round_b", 1.5f, items.Wood) },
                [PropKind.TreeAmber] = new[] { TreePrefab("tree_amber", 1.5f, items.Wood) },
                [PropKind.TreeTall] = new[] { TreePrefab("tree_tall", 1.05f, items.Wood) },
                [PropKind.Bush] = new[] { PropPrefab("bush", items.Fiber, 2, 180, new Vector2(.8f, .4f), .2f, "bush") },
                [PropKind.BerryBush] = new[] { PropPrefab("bush_berry", items.Berry, 3, 180, new Vector2(.8f, .4f), .2f, "bush") },
                [PropKind.RockBig] = new[] { RockPrefab("rock_big", items.Stone, 16, new Vector2(3.1f, 1f), .35f) },
                [PropKind.RockSmall] = new[] { RockPrefab("rock_small", items.Stone, 8, new Vector2(1.4f, .7f), .25f) },
                [PropKind.Pebbles] = new[] { PropPrefab("pebbles", items.Stone, 2, 480) },
                [PropKind.Branch] = new[] { PropPrefab("branch", items.Wood, 2, 300) },
                [PropKind.Mushroom] = new[] { PropPrefab("mushroom", items.Mushroom, 1, 180) },
                [PropKind.Fern] = new[] { PropPrefab("fern", items.Fiber, 2, 180) },
                [PropKind.IronRock] = new[] { RockPrefab("rock_iron", items.IronOre, 8, new Vector2(1.5f, .8f), .3f, 900) },
                [PropKind.Clay] = new[] { PropPrefab("clay", items.Clay, 3, 300) },
                [PropKind.SnowPine] = new[] { TreePrefab("tree_snow_a", 1.05f, items.Wood), TreePrefab("tree_snow_b", 1.05f, items.Wood) },
                [PropKind.SnowTree] = new[] { TreePrefab("tree_bare", 1.3f, items.Wood) },
                [PropKind.SnowRock] = new[] { RockPrefab("rock_snow", items.Stone, 14, new Vector2(2.2f, .9f), .3f) },
                [PropKind.GoldRock] = new[] { RockPrefab("rock_gold", items.GoldOre, 6, new Vector2(1.5f, .8f), .3f, 900, 2) },
                [PropKind.IceRock] = new[] { RockPrefab("rock_ice", items.IceCrystal, 6, new Vector2(1.6f, .8f), .3f, 900, 3) },
                [PropKind.Palm] = new[] { TreePrefab("palm_a", 1.2f, items.Wood, 1.7f), TreePrefab("palm_b", 1.2f, items.Wood, 1.7f) },
                [PropKind.Treasure] = new[] { TreasurePrefab(items) },
                [PropKind.Clam] = new[] { SeabedPrefab("clam", items.Pearl, 1, 900, "clam_shut") },
                [PropKind.Kelp] = new[] { SeabedPrefab("kelp", items.Fiber, 3, 300) },
                [PropKind.Coral] = new[] { CoralPrefab("coral_a"), CoralPrefab("coral_b"), CoralPrefab("coral_c") },
                [PropKind.Cactus] = new[] { CactusPrefab("cactus_a", items), CactusPrefab("cactus_b", items) },
                [PropKind.DesertRock] = new[] { RockPrefab("rock_desert", items.Stone, 16, new Vector2(2.7f, 1.1f), .35f) },
                [PropKind.DryBush] = new[] { PropPrefab("dry_bush", items.Fiber, 2, 240) },
                [PropKind.Bones] = new[] { ScenicPrefab("bones") },
                [PropKind.AzureRock] = new[] { RockPrefab("rock_azure", items.Azure, 6, new Vector2(1.8f, .8f), .3f, 900, 4) },
                [PropKind.BasaltRock] = new[] { RockPrefab("rock_basalt", items.Stone, 16, new Vector2(2.7f, 1f), .35f) },
                [PropKind.CharTree] = new[] { TreePrefab("tree_char", 1.3f, items.Wood) },
                [PropKind.FireRock] = new[] { RockPrefab("rock_fire", items.FireStone, 6, new Vector2(1.7f, .8f), .3f, 900, 5) },
                [PropKind.Vent] = new[] { VentPrefab() },
                [PropKind.LavaGlow] = new[] { LavaGlowPrefab() },
            });
        }

        /// <summary>Rương kho báu trên đảo: mở một lần là có vàng, sắt, ngọc trai và băng gạc.</summary>
        static GameObject TreasurePrefab(Items items)
        {
            var go = NewProp("treasure", new Vector2(1.3f, .7f), .35f, out _);
            var node = AddNode(go, items.GoldIngot, 3, 3, 1800);
            Assign(node, ("emptySprite", LoadSprite("Props/treasure_open")));
            var so = new SerializedObject(node);
            var extras = Property(so, "extras");
            var gifts = new[] { (items.Pearl, 1), (items.IronIngot, 4), (items.Bandage, 2) };
            extras.arraySize = gifts.Length;
            for (int i = 0; i < gifts.Length; i++)
            {
                extras.GetArrayElementAtIndex(i).FindPropertyRelative("item").objectReferenceValue = gifts[i].Item1;
                extras.GetArrayElementAtIndex(i).FindPropertyRelative("count").intValue = gifts[i].Item2;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            return SavePrefab(go, "treasure");
        }

        /// <summary>Vật dưới đáy biển: nhìn từ trên thuyền thì mờ mờ, phải lặn mới lấy được.</summary>
        static GameObject SeabedPrefab(string name, ItemData drop, int amount, float regrow, string emptySprite = null)
        {
            var go = PropPrefab(name, drop, amount, regrow, null, 0, emptySprite);
            go = (GameObject)PrefabUtility.InstantiatePrefab(go);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            var body = go.GetComponent<SpriteRenderer>();
            body.color = new Color(.62f, .86f, .95f, .62f);
            body.sortingOrder = -20; // nằm dưới mọi thứ đang nổi
            go.GetComponent<CircleCollider2D>().radius = .6f;
            AssignValues(go.GetComponent<ResourceNode>(), ("underwater", true));
            return SavePrefab(go, name);
        }

        /// <summary>San hô ở bãi nông chỉ để ngắm.</summary>
        static GameObject CoralPrefab(string name)
        {
            var go = NewProp(name, null, 0, out var body);
            body.sortingOrder = -20;
            body.color = new Color(.85f, .95f, 1f, .9f);
            return SavePrefab(go, name);
        }

        /// <summary>Xương rồng: đánh lấy ruột ăn đỡ khát, còn nguyên thì cho bóng râm.</summary>
        static GameObject CactusPrefab(string name, Items items)
        {
            var go = NewProp(name, new Vector2(.9f, .45f), .16f, out _);
            var node = AddNode(go, items.CactusFlesh, 4, 1, 300);
            AssignValues(node, ("castsShade", true));
            Assign(node, ("emptySprite", LoadSprite("Props/cactus_cut")));
            return SavePrefab(go, name);
        }

        /// <summary>Vật chỉ để ngắm, đi xuyên qua được.</summary>
        static GameObject ScenicPrefab(string name)
        {
            var go = NewProp(name, null, 0, out var body);
            body.sortingOrder = -10; // nằm sát đất, luôn ở dưới chân mọi người
            return SavePrefab(go, name);
        }

        /// <summary>Khe đất phun khói.</summary>
        static GameObject VentPrefab()
        {
            var go = NewProp("vent", new Vector2(1.1f, .5f), .2f, out _);
            var smoke = new GameObject("Khói").AddComponent<ParticleSystem>();
            smoke.transform.SetParent(go.transform, false);
            smoke.transform.localPosition = new Vector3(0, .6f);
            var main = smoke.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.6f);
            main.startSpeed = 0;
            main.startSize = new ParticleSystem.MinMaxCurve(2 / 16f, 5 / 16f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(.62f, .58f, .64f, .5f), new Color(.4f, .36f, .42f, .45f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 30;
            var emission = smoke.emission;
            emission.rateOverTime = 7;
            var shape = smoke.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = .16f;
            var drift = smoke.velocityOverLifetime;
            drift.enabled = true;
            drift.space = ParticleSystemSimulationSpace.World;
            drift.x = new ParticleSystem.MinMaxCurve(.05f, .35f);
            drift.y = new ParticleSystem.MinMaxCurve(.7f, 1.3f);
            drift.z = new ParticleSystem.MinMaxCurve(0, 0);
            var fade = smoke.colorOverLifetime;
            fade.enabled = true;
            fade.color = FadeOut();
            PixelParticles(smoke.gameObject, 3);
            return SavePrefab(go, "vent");
        }

        static GameObject LavaGlowPrefab()
        {
            var go = new GameObject("Ánh dung nham");
            Assign(go.AddComponent<LavaGlow>(), ("glow", NewLight("Đèn", go.transform, Vector3.zero, 6.5f, new Color(1f, .45f, .16f))));
            return SavePrefab(go, "anh_dung_nham");
        }

        /// <summary>Một trong chín ô của hoa văn dung nham, mỗi ô có bốn khung hình.</summary>
        static TileBase LavaTile(int part)
        {
            string path = $"{TileFolder}/dung_nham_{part}.asset";
            var tile = AssetDatabase.LoadAssetAtPath<FlowingTile>(path);
            bool isNew = tile == null;
            if (isNew) tile = ScriptableObject.CreateInstance<FlowingTile>();
            tile.frames = Enumerable.Range(0, 4).Select(i => LoadSprite($"Terrain/lava_full_{part}_{i}")).ToArray();
            tile.sprite = tile.frames[0];
            tile.colliderType = Tile.ColliderType.None;
            if (isNew) AssetDatabase.CreateAsset(tile, path); else EditorUtility.SetDirty(tile);
            return tile;
        }

        static Tilemap NewTilemap(string name, Transform parent, Vector3 position, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            var map = go.AddComponent<Tilemap>();
            go.AddComponent<TilemapRenderer>().sortingOrder = order;
            return map;
        }

        static TileBase[] MaskTiles(string name) =>
            Enumerable.Range(0, 16).Select(m => m == 0 ? null : MakeTile($"{name}_{m:00}")).ToArray();

        static TileBase MakeTile(string name) => SaveTile(name, LoadSprite("Terrain/" + name));

        static TileBase SaveTile(string name, Sprite sprite)
        {
            string path = $"{TileFolder}/{name}.asset";
            var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
            bool isNew = tile == null;
            if (isNew) tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = sprite;
            tile.colliderType = Tile.ColliderType.None;
            if (isNew) AssetDatabase.CreateAsset(tile, path); else EditorUtility.SetDirty(tile);
            return tile;
        }

        static GameObject TreePrefab(string name, float canopyHalfWidth, ItemData wood, float canopyY = 1.9f)
        {
            var go = NewProp(name, new Vector2(1.05f, .5f), .18f, out var renderer);

            var canopy = new GameObject("Tán lá");
            canopy.transform.SetParent(go.transform, false);
            var area = canopy.AddComponent<BoxCollider2D>();
            area.isTrigger = true;
            area.offset = new Vector2(0, canopyY);
            area.size = new Vector2(canopyHalfWidth * 2f, 2.6f);
            Assign(canopy.AddComponent<CanopyFade>(), ("tree", renderer));

            var node = AddNode(go, wood, 12, 1, 300);
            AssignValues(node, ("bestTool", ToolType.Axe), ("castsShade", true));
            Assign(node, ("emptySprite", LoadSprite("Props/tree_stump")), ("hideWhenEmpty", canopy));
            return SavePrefab(go, name);
        }

        /// <summary>
        /// Vật hái một cái là hết. Không truyền kích thước va chạm thì người chơi đi xuyên qua được.
        /// Không truyền hình lúc hết thì vật biến mất tới khi mọc lại.
        /// </summary>
        static GameObject PropPrefab(string name, ItemData drop, int amount, float regrow,
            Vector2? size = null, float centerY = 0, string emptySprite = null)
        {
            var go = NewProp(name, size, centerY, out _);
            if (!size.HasValue)
            {
                var touch = go.AddComponent<CircleCollider2D>(); // chỉ để biết đã đánh trúng, không cản đường
                touch.isTrigger = true;
                touch.radius = .4f;
                touch.offset = new Vector2(0, .3f);
            }
            var node = AddNode(go, drop, amount, amount, regrow);
            if (emptySprite != null) Assign(node, ("emptySprite", LoadSprite("Props/" + emptySprite)));
            return SavePrefab(go, name);
        }

        static GameObject RockPrefab(string name, ItemData stone, int amount, Vector2 size, float centerY, float regrow = 480, int tier = 1)
        {
            var go = NewProp(name, size, centerY, out _);
            var node = AddNode(go, stone, amount, 2, regrow);
            AssignValues(node, ("bestTool", ToolType.Pickaxe), ("toolRequired", true), ("toolTier", tier), ("castsShade", size.x > 2f));
            return SavePrefab(go, name);
        }

        static ResourceNode AddNode(GameObject go, ItemData drop, int total, int perHit, float regrow)
        {
            var node = go.AddComponent<ResourceNode>();
            Assign(node, ("drop", drop));
            AssignValues(node, ("total", total), ("perHit", perHit), ("regrowSeconds", regrow));
            return node;
        }

        static GameObject NewProp(string name, Vector2? size, float centerY, out SpriteRenderer renderer)
        {
            renderer = NewSprite(name, null, LoadSprite("Props/" + name), 0);
            var go = renderer.gameObject;
            if (size.HasValue)
            {
                var collider = go.AddComponent<CapsuleCollider2D>();
                collider.direction = CapsuleDirection2D.Horizontal;
                collider.size = size.Value;
                collider.offset = new Vector2(0, centerY);
            }
            return go;
        }

        static GameObject SavePrefab(GameObject go, string name)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{PrefabFolder}/{name}.prefab");
            Object.DestroyImmediate(go);
            // Vật dùng chung qua mạng cần một mã nhận dạng. Mã này chỉ có sau khi file Prefab đã tồn tại, nên nhập lại rồi lưu lần nữa.
            if (prefab.TryGetComponent<NetworkObject>(out _))
            {
                AssetDatabase.ImportAsset(AssetDatabase.GetAssetPath(prefab), ImportAssetOptions.ForceUpdate);
                PrefabUtility.SavePrefabAsset(prefab);
            }
            return prefab;
        }
    }
}
