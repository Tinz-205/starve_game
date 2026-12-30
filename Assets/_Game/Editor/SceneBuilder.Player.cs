using System.Linq;
using LucDiaMoi.Items;
using LucDiaMoi.Network;
using LucDiaMoi.Player;
using LucDiaMoi.World;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace LucDiaMoi.EditorTools
{
    /// <summary>Phần dựng nhân vật.</summary>
    public static partial class SceneBuilder
    {
        /// <summary>Nhân vật không nằm sẵn trong cảnh. Ai vào phòng thì máy chủ tạo cho người đó một bản từ Prefab này.</summary>
        static GameObject PlayerPrefab(Items items, GameData data)
        {
            var go = new GameObject("Người chơi") { tag = "Player", layer = PlayerLayer };
            go.AddComponent<NetworkObject>();
            go.AddComponent<NearbyOnly>();
            var position = go.AddComponent<NetworkTransform>();
            position.AuthorityMode = NetworkTransform.AuthorityModes.Owner; // máy của ai điều khiển nhân vật người đó
            position.SyncPositionZ = false;
            position.SyncRotAngleX = position.SyncRotAngleY = position.SyncRotAngleZ = false;
            position.SyncScaleX = position.SyncScaleY = position.SyncScaleZ = false;
            position.PositionThreshold = .01f;
            position.PositionMaxInterpolationTime = .2f; // người ở xa đi mượt hơn, đổi lại hiện trễ thêm khoảng 0,1 giây

            var body = go.AddComponent<Rigidbody2D>();
            body.gravityScale = 0;                 // nhìn từ trên xuống nên không có trọng lực
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            // Chỉ phần chân va chạm, để nhân vật đi được sát sau gốc cây.
            var feet = go.AddComponent<CapsuleCollider2D>();
            feet.direction = CapsuleDirection2D.Horizontal;
            feet.size = new Vector2(.6f, .36f);
            feet.offset = new Vector2(0, .18f);
            feet.sharedMaterial = SlipperyMaterial();
            feet.excludeLayers = 1 << AnimalLayer;

            // Vùng trúng đòn phủ cả người. Nằm ở vật con không có tag, để tán cây không tưởng nhầm là chân.
            var target = new GameObject("Vùng trúng đòn") { layer = PlayerLayer }.AddComponent<CapsuleCollider2D>();
            target.transform.SetParent(go.transform, false);
            target.isTrigger = true;
            target.size = new Vector2(.7f, 1.3f);
            target.offset = new Vector2(0, .65f);

            var movement = go.AddComponent<PlayerMovement>();

            // Bóng, thân và món đang cầm được xếp chung một nhóm, nên cây không chen vào giữa chúng.
            var visual = new GameObject("Hình");
            visual.transform.SetParent(go.transform, false);
            visual.AddComponent<SortingGroup>();
            var shadow = NewSprite("Bóng", visual.transform, LoadSprite("Player/shadow"), -2);
            shadow.transform.localPosition = new Vector3(0, .06f, 0);
            var person = new GameObject("Người").transform; // phần chìm xuống khi vào nước
            person.SetParent(visual.transform, false);
            var figure = NewSprite("Thân", person, LoadSprite("Player/down_idle_0"), 0);
            var tool = NewSprite("Món đang cầm", person, null, 1);
            figure.maskInteraction = tool.maskInteraction = SpriteMaskInteraction.VisibleOutsideMask;

            var sprite = figure.gameObject.AddComponent<PlayerSprite>();

            var water = AddWaterLook(visual, person, shadow.gameObject);
            var silhouette = NewSprite("Bóng khi lặn", visual.transform, LoadSprite("Player/diving_0"), 0);
            silhouette.enabled = false;

            var stats = go.AddComponent<PlayerStats>();
            var diving = go.AddComponent<PlayerDiving>();
            var boat = go.AddComponent<PlayerBoat>();
            Assign(stats, ("diving", diving));
            Assign(movement, ("boat", boat));
            Assign(diving, ("stats", stats), ("boat", boat), ("water", water), ("person", person.gameObject), ("silhouette", silhouette));
            AssignArray(diving, "silhouetteFrames", Frames("diving", 2));
            var inventory = go.AddComponent<PlayerInventory>();
            Assign(inventory, ("stats", stats), ("data", data));
            Assign(sprite, ("movement", movement), ("target", figure), ("inventory", inventory), ("everyday", Everyday()));
            var combat = go.AddComponent<PlayerCombat>();
            Assign(combat, ("stats", stats), ("inventory", inventory), ("movement", movement), ("body", figure), ("boat", boat));

            var glow = NewLight("Ánh sáng quanh người", go.transform, new Vector3(0, .6f), 2.2f, Color.white);
            var held = tool.gameObject.AddComponent<HeldItem>();
            var crafting = go.AddComponent<PlayerCrafting>();
            var craftingLook = NewCraftingLook(go, visual.transform, crafting, sprite, inventory);
            KeepNumbers(held, "toolSize", "itemSize", "bareRadius", "bareColor", "torchColor");
            Assign(held, ("crafting", craftingLook), ("inventory", inventory), ("sprite", sprite), ("body", tool), ("glow", glow));

            var ghost = NewSprite("Chỗ sắp đặt", go.transform, LoadSprite("Props/campfire_out"), 5);
            ghost.enabled = false;
            var player = go.AddComponent<GamePlayer>();
            var actions = go.AddComponent<PlayerActions>();
            Assign(actions,
                ("player", player), ("stats", stats), ("inventory", inventory), ("sprite", sprite), ("held", held), ("wood", items.Wood), ("ghost", ghost));
            var team = go.AddComponent<PlayerTeam>();
            var chest = go.AddComponent<PlayerChest>();
            Assign(team, ("player", player));
            Assign(boat, ("player", player), ("movement", movement), ("water", water));
            Assign(chest, ("player", player));
            var death = go.AddComponent<PlayerDeath>();
            Assign(death,
                ("stats", stats), ("inventory", inventory), ("movement", movement), ("feet", feet), ("visual", visual), ("bagPrefab", LoadPrefab("loot_bag").GetComponent<LootBag>()));
            Assign(go.AddComponent<DayNotices>(), ("stats", stats), ("inventory", inventory));
            Assign(go.AddComponent<ZoneNotices>(), ("stats", stats), ("inventory", inventory), ("boat", boat));
            Assign(NewColdBreath(person), ("stats", stats), ("sprite", sprite));

            var chat = go.AddComponent<PlayerChat>();
            Assign(chat, ("player", player));
            Assign(sprite, ("player", player), ("painter", Painter()));
            Assign(go.AddComponent<Footsteps>(), ("player", player), ("movement", movement));

            var drop = go.AddComponent<PlayerDrop>();
            Assign(drop, ("player", player), ("bagPrefab", LoadPrefab("loot_bag").GetComponent<LootBag>()));

            Assign(crafting, ("player", player), ("data", data));
            Assign(player, ("crafting", crafting), ("drop", drop), ("stats", stats), ("inventory", inventory), ("death", death), ("combat", combat),
                ("actions", actions), ("team", team), ("chest", chest), ("diving", diving), ("boat", boat), ("chat", chat));
            return SavePrefab(go, "NguoiChoi");
        }

        /// <summary>Dựng lại Prefab thì vẫn giữ các số đã chỉnh tay trong Prefab cũ. Hàm này chép chúng sang.</summary>
        static void KeepNumbers<T>(T fresh, params string[] fields) where T : Component
        {
            var saved = LoadPrefab("NguoiChoi");
            var old = saved != null ? saved.GetComponentInChildren<T>(true) : null;
            if (old == null) return;
            var from = new SerializedObject(old);
            var to = new SerializedObject(fresh);
            foreach (string field in fields) to.CopyFromSerializedProperty(from.FindProperty(field));
            to.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Hình món đang chế và thanh tiến độ trên đầu, cùng với vụn bay ra từ tay.</summary>
        static CraftingLook NewCraftingLook(GameObject go, Transform visual, PlayerCrafting crafting, PlayerSprite sprite, PlayerInventory inventory)
        {
            var badge = new GameObject("Món đang chế").transform;
            badge.SetParent(visual, false);
            var picture = NewSprite("Hình món", badge, null, 7);
            var back = NewSprite("Nền thanh", badge, LoadSprite("UI/white"), 7);
            back.color = new Color32(51, 40, 58, 255);
            back.transform.localScale = new Vector3(5, 1, 1); // hình trắng 4 x 4 pixel, thành 20 x 4
            var fill = NewSprite("Phần đã làm", badge, LoadSprite("UI/white"), 8);
            fill.color = new Color32(255, 214, 110, 255);
            fill.transform.localScale = new Vector3(4.5f, .5f, 1);
            badge.gameObject.SetActive(false);

            var dust = new GameObject("Vụn khi chế đồ");
            dust.transform.SetParent(visual, false);
            var chips = dust.AddComponent<ParticleSystem>();
            var main = chips.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.25f, .5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1f, 2.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(1 / 16f, 2 / 16f);
            main.gravityModifier = .5f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = false;
            var emission = chips.emission;
            emission.rateOverTime = 0; // chỉ bay ra khi CraftingLook gọi
            var shape = chips.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = .08f;
            PixelParticles(dust, 6);

            var look = go.AddComponent<CraftingLook>();
            Assign(look, ("crafting", crafting), ("sprite", sprite), ("inventory", inventory), ("chips", chips),
                ("badge", badge), ("picture", picture), ("barBack", back), ("barFill", fill),
                ("hammer", LoadSprite("Items/tool_hammer")), ("needle", LoadSprite("Items/tool_needle")), ("ladle", LoadSprite("Items/tool_ladle")));
            return look;
        }

        /// <summary>Bộ đồ ngày thường, cũng dùng để xem trước ở màn hình bắt đầu.</summary>
        static OutfitData Everyday() => ShowLook(Outfit("ThuongNgay", ""), false);

        /// <summary>Đánh dấu bộ đồ còn lộ áo thường ngày. File cũ chưa có dấu này thì điền thêm.</summary>
        static OutfitData ShowLook(OutfitData outfit, bool coversHead)
        {
            if (outfit.showsShirt) return outfit;
            outfit.showsShirt = true;
            outfit.coversHead = coversHead;
            EditorUtility.SetDirty(outfit);
            return outfit;
        }

        static LookPainter Painter()
        {
            var painter = LoadOrCreate<LookPainter>(Root + "/Data/KieuToc.asset", _ => { });
            foreach (var (field, side) in new[] { ("hairDown", "down"), ("hairUp", "up"), ("hairSide", "side") })
                AssignArray(painter, field, Enumerable.Range(1, CharacterLook.HairNames.Length - 1)
                    .Select(i => AssetDatabase.LoadAssetAtPath<Texture2D>($"{Art}/Player/Hair/hair_{i}_{side}.png")).ToArray());
            return painter;
        }

        /// <summary>Làn hơi trắng trước miệng, bay lên rồi tan.</summary>
        static ColdBreath NewColdBreath(Transform person)
        {
            var go = new GameObject("Hơi thở lạnh");
            go.transform.SetParent(person, false);
            go.transform.localPosition = new Vector3(0, .75f);
            var puff = go.AddComponent<ParticleSystem>();
            var main = puff.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.5f, .9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.15f, .4f);
            main.startSize = new ParticleSystem.MinMaxCurve(1 / 16f, 2 / 16f);
            main.startColor = new Color(1, 1, 1, .75f);
            main.gravityModifier = -.03f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = false;
            var emission = puff.emission;
            emission.rateOverTime = 0; // chỉ phả ra khi ColdBreath gọi
            var shape = puff.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = .12f;
            PixelParticles(go, 4);
            return go.AddComponent<ColdBreath>();
        }

        /// <summary>Hạt là những ô vuông trắng, chịu ánh sáng ngày đêm như mọi hình khác.</summary>
        static void PixelParticles(GameObject go, int order)
        {
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            var sample = new GameObject().AddComponent<SpriteRenderer>();
            renderer.sharedMaterial = sample.sharedMaterial;
            Object.DestroyImmediate(sample.gameObject);
            renderer.sortingOrder = order;
        }

        /// <summary>Dùng chung cho người và thú. Thú có bóng vẽ sẵn trong hình nên không cần truyền bóng.</summary>
        static WaterLook AddWaterLook(GameObject visual, Transform person, GameObject shadow, float width = 3f)
        {
            // Mặt nạ phủ từ mặt nước trở xuống, phần thân nằm trong đó sẽ không được vẽ.
            var mask = new GameObject("Dưới mặt nước").AddComponent<SpriteMask>();
            mask.transform.SetParent(visual.transform, false);
            mask.sprite = LoadSprite("UI/white");
            mask.transform.localScale = new Vector3(width * 4f, 8, 1); // hình 4 x 4 pixel, thành 3 x 2 ô
            mask.transform.localPosition = new Vector3(0, -1f, 0);
            mask.enabled = false;

            var ripple = NewSprite("Gợn nước", visual.transform, LoadSprite("Player/ripple_0"), 3);
            ripple.enabled = false;

            var look = visual.AddComponent<WaterLook>();
            Assign(look, ("sinking", person), ("shadow", shadow), ("mask", mask), ("ripple", ripple));
            AssignArray(look, "rippleFrames", Frames("ripple", 2));
            return look;
        }

        static LootBag LootBagPrefab(GameData data)
        {
            var bag = NewProp("loot_bag", null, 0, out _);
            bag.AddComponent<NetworkObject>();
            bag.AddComponent<NearbyOnly>();
            Assign(bag.AddComponent<LootBag>(), ("data", data), ("picture", bag.GetComponent<SpriteRenderer>()));
            return SavePrefab(bag, "loot_bag").GetComponent<LootBag>();
        }

        static PhysicsMaterial2D SlipperyMaterial()
        {
            const string path = PrefabFolder + "/KhongMaSat.physicsMaterial2D";
            var material = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(path);
            if (material != null) return material;
            material = new PhysicsMaterial2D { friction = 0, bounciness = 0 }; // trượt dọc theo cây thay vì bị dính
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        static Sprite[] Frames(string name, int count) =>
            Enumerable.Range(0, count).Select(i => LoadSprite($"Player/{name}_{i}")).ToArray();
    }
}
