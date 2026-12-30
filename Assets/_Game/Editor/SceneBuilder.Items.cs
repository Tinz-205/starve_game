using System;
using System.Collections.Generic;
using System.Linq;
using LucDiaMoi.Items;
using UnityEditor;
using UnityEngine;

namespace LucDiaMoi.EditorTools
{
    /// <summary>
    /// Phần tạo đồ và công thức. Chỉ tạo file còn thiếu, nên số liệu bạn đã chỉnh trong Data không bao giờ bị ghi đè.
    /// </summary>
    public static partial class SceneBuilder
    {
        sealed class Items
        {
            public ItemData Wood, Stone, Fiber, Berry, Mushroom, MushroomCooked, Axe, Pickaxe, Spear, Torch, Campfire;
            public ItemData Meat, MeatCooked, Hide, SwordStone, Bandage, FurCoat, SleepingBag, Workbench;
            public ItemData Clay, IronOre, IronIngot, Furnace, WallWood, WallStone, DoorWood, DoorStone, Fence, Chest, Plot, SwordIron, ArmorIron;
            public ItemData PickaxeIron, PickaxeGold, PickaxeIce, GoldOre, GoldIngot, IceCrystal, SwordIce, Boat, Raft, DiveSuit, Pearl;
            public ItemData Fish, FishCooked, Crab, CrabCooked;
            public ItemData CactusFlesh, Azure, FireStone, ScorpionShell, FireScale, HardCoal, PickaxeAzure, SwordAzure, SwordFire, Hat, HeatCoat, ArmorFire, Backpack, Soup;
            /// <summary>Bình nước còn 0, 1, 2 và 3 lần uống.</summary>
            public ItemData[] Bottles;
        }

        static Items CreateItems()
        {
            var items = new Items
            {
                Wood = Item("wood", "Gỗ", ItemKind.Material, i => i.fuelSeconds = 20),
                Stone = Item("stone", "Đá", ItemKind.Material),
                Fiber = Item("fiber", "Sợi cỏ", ItemKind.Material),
                Berry = Item("berry", "Quả mọng", ItemKind.Food, i => { i.food = 8; i.water = 3; }),
                MushroomCooked = Item("mushroom_cooked", "Nấm nướng", ItemKind.Food, i => i.food = 15),
                Axe = Item("axe", "Rìu đá", ItemKind.Tool, i => { i.tool = ToolType.Axe; i.damage = 6; }),
                Pickaxe = Item("pickaxe", "Cuốc đá", ItemKind.Tool, i => { i.tool = ToolType.Pickaxe; i.damage = 6; }),
                Spear = Item("spear", "Giáo gỗ", ItemKind.Tool, i => i.damage = 10),
                Torch = Item("torch", "Đuốc", ItemKind.Tool, i => { i.lightRadius = 5.5f; i.warmthPerSecond = .25f; }),
                Campfire = Item("campfire", "Lửa trại", ItemKind.Placeable, i => i.maxStack = 10),
                MeatCooked = Item("meat_cooked", "Thịt nướng", ItemKind.Food, i => i.food = 35),
                Hide = Item("hide", "Da thú", ItemKind.Material),
                SwordStone = Item("sword_stone", "Kiếm đá", ItemKind.Tool, i => i.damage = 15),
                Bandage = Item("bandage", "Băng gạc", ItemKind.Medicine, i => { i.maxStack = 20; i.healOverTime = 30; }),
                FurCoat = Item("fur_coat", "Áo lông", ItemKind.Wearable, i => { i.maxStack = 1; i.armor = .1f; i.coldProtection = .8f; i.outfit = Outfit("AoLong", "fur_"); }),
                SleepingBag = Item("sleeping_bag", "Túi ngủ", ItemKind.Placeable, i => { i.maxStack = 1; i.placeRadius = .8f; }),
                Workbench = Item("workbench", "Bàn chế tạo", ItemKind.Placeable, i => { i.maxStack = 5; i.placeRadius = 1.05f; }),
                Clay = Item("clay", "Đất sét", ItemKind.Material),
                IronOre = Item("iron_ore", "Quặng sắt", ItemKind.Material),
                IronIngot = Item("iron_ingot", "Thỏi sắt", ItemKind.Material),
                Furnace = Item("furnace", "Lò nung", ItemKind.Placeable, i => { i.maxStack = 5; i.placeRadius = .9f; }),
                WallWood = Block("wall_wood", "Tường gỗ", 99),
                WallStone = Block("wall_stone", "Tường đá", 99),
                DoorWood = Block("door_wood", "Cửa gỗ", 10),
                DoorStone = Block("door_stone", "Cửa đá", 10),
                Fence = Block("fence", "Hàng rào gai", 99),
                Chest = Block("chest", "Rương", 5),
                Plot = Block("plot", "Luống đất", 20),
                SwordIron = Item("sword_iron", "Kiếm sắt", ItemKind.Tool, i => i.damage = 22),
                ArmorIron = Item("armor_iron", "Giáp sắt", ItemKind.Wearable, i => { i.maxStack = 1; i.armor = .25f; i.coldProtection = .2f; i.outfit = Outfit("GiapSat", "iron_"); }),
                PickaxeIron = Pickaxe("pickaxe_iron", "Cuốc sắt", 2, 8),
                PickaxeGold = Pickaxe("pickaxe_gold", "Cuốc vàng", 3, 9),
                PickaxeIce = Pickaxe("pickaxe_ice", "Cuốc băng lam", 4, 12),
                GoldOre = Item("gold_ore", "Quặng vàng", ItemKind.Material),
                GoldIngot = Item("gold_ingot", "Thỏi vàng", ItemKind.Material),
                IceCrystal = Item("ice_crystal", "Băng lam", ItemKind.Material),
                SwordIce = Item("sword_ice", "Kiếm băng lam", ItemKind.Tool, i => { i.damage = 28; i.slowSeconds = 2.5f; }),
                Boat = Item("boat", "Thuyền gỗ", ItemKind.Placeable, i => { i.maxStack = 1; i.onWater = true; i.placeRadius = 1.6f; }),
                Raft = Item("raft", "Bè gỗ", ItemKind.Placeable, i => { i.maxStack = 1; i.onWater = true; i.placeRadius = 1.4f; }),
                DiveSuit = Item("dive_suit", "Đồ lặn", ItemKind.Wearable, i => { i.maxStack = 1; i.armor = .1f; i.coldProtection = .2f; i.breathSaving = .5f; i.outfit = Outfit("DoLan", "dive_"); }),
                Pearl = Item("pearl", "Ngọc trai", ItemKind.Material),
                FishCooked = Item("fish_cooked", "Cá nướng", ItemKind.Food, i => i.food = 30),
                CrabCooked = Item("crab_cooked", "Cua nướng", ItemKind.Food, i => i.food = 25),
                CactusFlesh = Item("cactus_flesh", "Ruột xương rồng", ItemKind.Food, i => { i.food = 5; i.water = 20; }),
                Azure = Item("azure", "Lam thạch", ItemKind.Material),
                FireStone = Item("fire_stone", "Hỏa thạch", ItemKind.Material),
                ScorpionShell = Item("scorpion_shell", "Vỏ bọ cạp", ItemKind.Material),
                FireScale = Item("fire_scale", "Vảy lửa", ItemKind.Material),
                HardCoal = Item("hard_coal", "Than bền", ItemKind.Material, i => { i.maxStack = 20; i.fuelSeconds = 600; }),
                PickaxeAzure = Pickaxe("pickaxe_azure", "Cuốc lam thạch", 5, 14),
                SwordAzure = Item("sword_azure", "Kiếm lam thạch", ItemKind.Tool, i => i.damage = 32),
                SwordFire = Item("sword_fire", "Kiếm hỏa thạch", ItemKind.Tool, i => i.damage = 35),
                Hat = Item("hat", "Mũ rộng vành", ItemKind.Wearable, i => { i.maxStack = 1; i.sunProtection = .867f; i.outfit = Outfit("MuRongVanh", "hat_"); }),
                HeatCoat = Item("heat_coat", "Áo chịu nhiệt", ItemKind.Wearable, i => { i.maxStack = 1; i.armor = .2f; i.heatProtection = .9f; i.coldProtection = .2f; i.outfit = Outfit("AoChiuNhiet", "heat_"); }),
                ArmorFire = Item("armor_fire", "Giáp hỏa thạch", ItemKind.Wearable, i => { i.maxStack = 1; i.armor = .4f; i.heatProtection = .9f; i.coldProtection = .2f; i.outfit = Outfit("GiapHoaThach", "fire_"); }),
                Backpack = Item("backpack", "Balo", ItemKind.Wearable, i => { i.maxStack = 1; i.extraSlots = 8; })
            };
            items.Meat = Item("meat", "Thịt sống", ItemKind.Food, i => { i.food = 10; i.health = -10; i.cooked = items.MeatCooked; });
            items.Mushroom = Item("mushroom", "Nấm sống", ItemKind.Food, i => { i.food = 5; i.health = -5; i.cooked = items.MushroomCooked; });
            items.Fish = Item("fish", "Cá sống", ItemKind.Food, i => { i.food = 8; i.health = -5; i.cooked = items.FishCooked; });
            items.Crab = Item("crab_meat", "Thịt cua", ItemKind.Food, i => { i.food = 8; i.health = -5; i.cooked = items.CrabCooked; });
            items.Bottles = CreateBottles();
            items.Soup = Item("soup", "Canh rừng", ItemKind.Food, i => { i.maxStack = 1; i.food = 45; i.water = 25; i.leftover = items.Bottles[0]; });
            ShowLook(items.Hat.outfit, true);
            return items;
        }

        static ItemData Pickaxe(string file, string name, int tier, int damage) =>
            Item(file, name, ItemKind.Tool, i => { i.tool = ToolType.Pickaxe; i.toolTier = tier; i.damage = damage; });

        /// <summary>Bình nước là bốn món nối nhau: uống thì tụt một nấc, đổ nước thì thành bình đầy.</summary>
        static ItemData[] CreateBottles()
        {
            var bottles = new ItemData[4];
            var names = new[] { "Bình rỗng", "Bình nước gần cạn", "Bình nước vơi", "Bình nước đầy" };
            for (int n = 0; n < bottles.Length; n++)
            {
                int left = n;
                bottles[n] = Item("bottle_" + n, names[n], n == 0 ? ItemKind.Material : ItemKind.Food, i =>
                {
                    i.maxStack = 1;
                    if (left == 0) return;
                    i.water = 20;
                    i.leftover = bottles[left - 1];
                });
            }
            for (int n = 0; n < 3; n++)
            {
                if (bottles[n].refilled != null) continue;
                bottles[n].refilled = bottles[3];
                EditorUtility.SetDirty(bottles[n]);
            }
            return bottles;
        }

        /// <summary>Món đặt xuống thì lấp kín một ô đất.</summary>
        static ItemData Block(string file, string name, int stack) =>
            Item(file, name, ItemKind.Placeable, i => { i.maxStack = stack; i.onGrid = true; });

        /// <summary>Trọn bộ hình nhân vật. Tên file có tiền tố thì là bộ đồ mặc thêm, ví dụ fur_down_idle_0.</summary>
        static OutfitData Outfit(string file, string prefix) => LoadOrCreate<OutfitData>($"{OutfitFolder}/{file}.asset", outfit =>
        {
            outfit.idleDown = Frames(prefix + "down_idle", 2);
            outfit.idleUp = Frames(prefix + "up_idle", 2);
            outfit.idleSide = Frames(prefix + "side_idle", 2);
            outfit.walkDown = Frames(prefix + "down_walk", 4);
            outfit.walkUp = Frames(prefix + "up_walk", 4);
            outfit.walkSide = Frames(prefix + "side_walk", 4);
        });

        static RecipeData[] CreateRecipes(Items i) => new[]
        {
            Recipe("torch", i.Torch, (i.Wood, 2), (i.Fiber, 1)),
            Recipe("axe", i.Axe, (i.Wood, 6), (i.Stone, 4), (i.Fiber, 2)),
            Recipe("pickaxe", i.Pickaxe, (i.Wood, 6), (i.Stone, 4), (i.Fiber, 2)),
            Recipe("spear", i.Spear, (i.Wood, 8)),
            Recipe("campfire", i.Campfire, (i.Wood, 10), (i.Stone, 3)),
            Recipe("workbench", i.Workbench, (i.Wood, 20), (i.Stone, 10)),
            Recipe("bandage", i.Bandage, (i.Fiber, 4), (i.Hide, 1)),
            Recipe("wall_wood", i.WallWood, (i.Wood, 6)),
            Recipe("door_wood", i.DoorWood, (i.Wood, 10)),
            BenchRecipe("wall_stone", i.WallStone, (i.Stone, 10)),
            BenchRecipe("door_stone", i.DoorStone, (i.Stone, 14)),
            BenchRecipe("fence", i.Fence, (i.Wood, 8), (i.Fiber, 4)),
            BenchRecipe("bottle", i.Bottles[0], (i.Hide, 3), (i.Fiber, 2)),
            FireRecipe("soup", i.Soup, (i.Mushroom, 1), (i.Meat, 1), (i.Bottles[3], 1)),
            BenchRecipe("plot", i.Plot, (i.Wood, 6), (i.Clay, 4)),
            BenchRecipe("furnace", i.Furnace, (i.Stone, 30), (i.Clay, 10)),
            FurnaceRecipe("iron_ingot", i.IronIngot, (i.IronOre, 1), (i.Wood, 2)),
            BenchRecipe("chest", i.Chest, (i.Wood, 16), (i.IronIngot, 1)),
            BenchRecipe("sword_iron", i.SwordIron, (i.Wood, 4), (i.IronIngot, 6)),
            BenchRecipe("armor_iron", i.ArmorIron, (i.IronIngot, 10), (i.Hide, 4)),
            BenchRecipe("sword_stone", i.SwordStone, (i.Wood, 6), (i.Stone, 12)),
            BenchRecipe("fur_coat", i.FurCoat, (i.Hide, 8), (i.Fiber, 6)),
            BenchRecipe("sleeping_bag", i.SleepingBag, (i.Hide, 6), (i.Fiber, 10)),
            Recipe("raft", i.Raft, (i.Wood, 15), (i.Fiber, 4)),
            BenchRecipe("boat", i.Boat, (i.Wood, 40), (i.IronIngot, 6)),
            BenchRecipe("dive_suit", i.DiveSuit, (i.Hide, 4), (i.IronIngot, 6)),
            BenchRecipe("pickaxe_iron", i.PickaxeIron, (i.IronIngot, 5), (i.Wood, 10)),
            FurnaceRecipe("gold_ingot", i.GoldIngot, (i.GoldOre, 1), (i.Wood, 2)),
            BenchRecipe("pickaxe_gold", i.PickaxeGold, (i.GoldIngot, 5), (i.Wood, 10)),
            BenchRecipe("pickaxe_ice", i.PickaxeIce, (i.IceCrystal, 6), (i.IronIngot, 4), (i.Wood, 8)),
            BenchRecipe("sword_ice", i.SwordIce, (i.IceCrystal, 8), (i.IronIngot, 4)),
            BenchRecipe("backpack", i.Backpack, (i.Hide, 8), (i.Fiber, 10)),
            BenchRecipe("hat", i.Hat, (i.Fiber, 12), (i.Hide, 2)),
            BenchRecipe("pickaxe_azure", i.PickaxeAzure, (i.Azure, 6), (i.IronIngot, 4), (i.Wood, 8)),
            BenchRecipe("sword_azure", i.SwordAzure, (i.Azure, 8), (i.IronIngot, 4)),
            BenchRecipe("heat_coat", i.HeatCoat, (i.IceCrystal, 10), (i.ScorpionShell, 6), (i.Pearl, 3)),
            Recipe("hard_coal", i.HardCoal, (i.FireScale, 1), (i.Wood, 3)),
            ForgeRecipe("sword_fire", i.SwordFire, (i.FireStone, 6), (i.IronIngot, 4)),
            ForgeRecipe("armor_fire", i.ArmorFire, (i.FireStone, 12), (i.HeatCoat, 1))
        };

        /// <summary>Danh mục luôn được lập lại từ mọi file trong Data, nên món bạn tự thêm cũng có mặt.</summary>
        static GameData CreateGameData(RecipeData[] first)
        {
            var data = LoadOrCreate<GameData>(Root + "/Data/DanhMuc.asset", _ => { });
            data.items = LoadAll<ItemData>(ItemFolder);
            data.recipes = first.Concat(LoadAll<RecipeData>(RecipeFolder)).Distinct().ToArray();
            EditorUtility.SetDirty(data);
            return data;
        }

        static T[] LoadAll<T>(string folder) where T : ScriptableObject =>
            AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { folder })
                .Select(AssetDatabase.GUIDToAssetPath).OrderBy(path => path, StringComparer.Ordinal)
                .Select(AssetDatabase.LoadAssetAtPath<T>).ToArray();

        static ItemData Item(string file, string name, ItemKind kind, Action<ItemData> setup = null) =>
            LoadOrCreate<ItemData>($"{ItemFolder}/{file}.asset", item =>
            {
                item.displayName = name;
                item.icon = LoadSprite("Items/" + file);
                item.kind = kind;
                item.maxStack = kind == ItemKind.Tool ? 1 : 99;
                setup?.Invoke(item);
            });

        static RecipeData Recipe(string file, ItemData result, params (ItemData item, int count)[] needs) => NewRecipe(file, result, false, needs);
        /// <summary>Món phải làm cạnh bàn chế tạo.</summary>
        static RecipeData BenchRecipe(string file, ItemData result, params (ItemData item, int count)[] needs) => NewRecipe(file, result, true, needs);

        /// <summary>Món phải làm cạnh lò nung.</summary>
        static RecipeData FurnaceRecipe(string file, ItemData result, params (ItemData item, int count)[] needs)
        {
            var recipe = NewRecipe(file, result, false, needs);
            if (recipe.needsFurnace) return recipe;
            recipe.needsFurnace = true;
            EditorUtility.SetDirty(recipe);
            return recipe;
        }

        /// <summary>Món phải nấu cạnh lửa trại đang cháy.</summary>
        static RecipeData FireRecipe(string file, ItemData result, params (ItemData item, int count)[] needs)
        {
            var recipe = NewRecipe(file, result, false, needs);
            if (recipe.needsFire) return recipe;
            recipe.needsFire = true;
            EditorUtility.SetDirty(recipe);
            return recipe;
        }

        /// <summary>Đồ hỏa thạch phải làm ở chỗ có cả bàn lẫn lò.</summary>
        static RecipeData ForgeRecipe(string file, ItemData result, params (ItemData item, int count)[] needs)
        {
            var recipe = FurnaceRecipe(file, result, needs);
            if (recipe.needsBench) return recipe;
            recipe.needsBench = true;
            EditorUtility.SetDirty(recipe);
            return recipe;
        }

        /// <summary>Số giây để làm từng món. Muốn đổi thì sửa ô Craft Seconds trong _Game/Data/Recipes, số ở đây chỉ dùng khi ô đó đang để 0.</summary>
        static readonly Dictionary<string, float> CraftSeconds = new Dictionary<string, float>
        {
            ["torch"] = 2, ["axe"] = 3, ["pickaxe"] = 3, ["spear"] = 2.5f, ["campfire"] = 3, ["workbench"] = 5,
            ["bandage"] = 2, ["wall_wood"] = 1.5f, ["door_wood"] = 2.5f, ["wall_stone"] = 2, ["door_stone"] = 3.5f, ["fence"] = 2,
            ["bottle"] = 4, ["soup"] = 5, ["plot"] = 3, ["furnace"] = 7, ["iron_ingot"] = 3, ["chest"] = 4.5f,
            ["sword_iron"] = 7, ["armor_iron"] = 9, ["sword_stone"] = 4.5f, ["fur_coat"] = 7, ["sleeping_bag"] = 5.5f, ["raft"] = 5,
            ["boat"] = 10, ["dive_suit"] = 8, ["pickaxe_iron"] = 6, ["gold_ingot"] = 3.5f, ["pickaxe_gold"] = 7.5f, ["pickaxe_ice"] = 8.5f,
            ["sword_ice"] = 9, ["backpack"] = 6, ["hat"] = 4, ["pickaxe_azure"] = 10, ["sword_azure"] = 10.5f, ["heat_coat"] = 11,
            ["hard_coal"] = 2.5f, ["sword_fire"] = 12, ["armor_fire"] = 14,
        };

        /// <summary>Những món làm bằng da và vải thì khâu, không gõ búa.</summary>
        static readonly string[] Sewn = { "bandage", "bottle", "fur_coat", "sleeping_bag", "dive_suit", "backpack", "hat", "heat_coat" };

        static RecipeData NewRecipe(string file, ItemData result, bool needsBench, (ItemData item, int count)[] needs)
        {
            var recipe = RecipeFile(file, result, needsBench, needs);
            if (recipe.craftSeconds > 0) return recipe; // đã có số, có thể do chỉnh tay
            recipe.craftSeconds = CraftSeconds[file];
            recipe.style = file == "soup" ? CraftStyle.Cook : Sewn.Contains(file) ? CraftStyle.Sew : CraftStyle.Hammer;
            EditorUtility.SetDirty(recipe);
            return recipe;
        }

        static RecipeData RecipeFile(string file, ItemData result, bool needsBench, (ItemData item, int count)[] needs) =>
            LoadOrCreate<RecipeData>($"{RecipeFolder}/{file}.asset", recipe =>
            {
                recipe.result = result;
                recipe.needsBench = needsBench;
                recipe.ingredients = needs.Select(n => new RecipeData.Ingredient { item = n.item, count = n.count }).ToArray();
            });

        static T LoadOrCreate<T>(string path, Action<T> setup) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            setup(asset);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}
