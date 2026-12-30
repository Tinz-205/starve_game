using System;
using System.Collections.Generic;
using System.Linq;
using LucDiaMoi.Animals;
using LucDiaMoi.Audio;
using LucDiaMoi.Items;
using LucDiaMoi.Network;
using LucDiaMoi.World;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;
using Pose = LucDiaMoi.Animals.Pose;

namespace LucDiaMoi.EditorTools
{
    /// <summary>
    /// Phần dựng thú: số liệu từng loài, hoạt hình và Prefab.
    /// Mọi loài dùng chung một Animator (Animations/Thu), mỗi loài chỉ thay bộ hình bằng Animator Override Controller.
    /// </summary>
    public static partial class SceneBuilder
    {
        static Animal[] CreateAnimals(Items items)
        {
            var chicken = Species("GaRung", "Gà rừng", Temperament.Timid, a =>
            {
                a.health = 15; a.points = 5; a.walkSpeed = 1.2f; a.runSpeed = 4.4f; a.senseRadius = 3f; a.roamRadius = 6f;
                a.amount = 24; a.returnSeconds = 120;
            }, (items.Meat, 1, 1));

            var boar = Species("LonRung", "Lợn rừng", Temperament.Defensive, a =>
            {
                a.health = 60; a.damage = 12; a.points = 20; a.killText = "bị lợn rừng húc";
                a.walkSpeed = 1.4f; a.runSpeed = 5.2f;
                a.reach = 3.6f; a.windupSeconds = .55f; a.lungeSpeed = 11f; a.lungeSeconds = .4f; a.recoverSeconds = 1.6f;
                a.amount = 16; a.returnSeconds = 180;
            }, (items.Meat, 2, 2), (items.Hide, 1, 2));

            var wolf = Species("SoiXam", "Sói xám", Temperament.PackHunter, a =>
            {
                a.health = 50; a.damage = 15; a.points = 25; a.killText = "bị sói xám cắn"; a.fearsFire = true;
                a.walkSpeed = 1.8f; a.runSpeed = 6.2f; a.senseRadius = 14f; a.giveUpDistance = 26f; a.roamRadius = 12f;
                a.reach = 2.3f; a.windupSeconds = .4f; a.lungeSpeed = 12f; a.lungeSeconds = .26f; a.recoverSeconds = 1.6f;
                a.amount = 5; a.returnSeconds = 240;
            }, (items.Meat, 1, 1), (items.Hide, 1, 2));

            var bear = Species("GauNau", "Gấu nâu", Temperament.Territorial, a =>
            {
                a.health = 120; a.damage = 22; a.points = 60; a.killText = "bị gấu nâu vồ"; a.heavy = true;
                a.walkSpeed = 1.1f; a.runSpeed = 4.7f; a.senseRadius = 6.5f; a.giveUpDistance = 16f; a.roamRadius = 4f;
                a.reach = 2f; a.windupSeconds = .5f; a.lungeSpeed = 7f; a.lungeSeconds = .22f; a.hitRadius = 1.6f; a.recoverSeconds = 1.3f;
                a.amount = 5; a.returnSeconds = 480;
            }, (items.Meat, 4, 5), (items.Hide, 3, 4));

            var croc = Species("CaSau", "Cá sấu", Temperament.Ambusher, a =>
            {
                a.health = 100; a.damage = 20; a.points = 50; a.killText = "bị cá sấu táp"; a.heavy = true;
                a.walkSpeed = .9f; a.runSpeed = 3.8f; a.senseRadius = 5.5f; a.giveUpDistance = 11f; a.roamRadius = 14f;
                a.lowestGround = Ground.Deep; a.highestGround = Ground.Shallow;
                a.reach = 2.7f; a.windupSeconds = .45f; a.lungeSpeed = 10f; a.lungeSeconds = .26f; a.hitRadius = 1.2f; a.recoverSeconds = 1.8f;
                a.amount = 2; a.returnSeconds = 420;
            }, (items.Meat, 2, 3), (items.Hide, 2, 3));

            var deer = Species("TuanLoc", "Tuần lộc", Temperament.Defensive, a =>
            {
                a.health = 70; a.damage = 10; a.points = 25; a.killText = "bị tuần lộc húc";
                a.zone = Zone.Snow; a.lowestGround = Ground.Snow; a.highestGround = Ground.DeepSnow; a.groupSize = 4;
                a.walkSpeed = 1.3f; a.runSpeed = 5.4f; a.roamRadius = 10f;
                a.reach = 3f; a.windupSeconds = .5f; a.lungeSpeed = 10f; a.lungeSeconds = .32f; a.recoverSeconds = 1.8f;
                a.amount = 6; a.returnSeconds = 300;
            }, (items.Meat, 2, 3), (items.Hide, 2, 3));

            var iceBear = Species("GauTuyet", "Gấu tuyết", Temperament.Territorial, a =>
            {
                a.health = 180; a.damage = 28; a.points = 90; a.killText = "bị gấu tuyết vồ"; a.heavy = true;
                a.zone = Zone.Snow; a.lowestGround = Ground.Snow; a.highestGround = Ground.DeepSnow;
                a.walkSpeed = 1.1f; a.runSpeed = 4.7f; a.senseRadius = 7f; a.giveUpDistance = 17f; a.roamRadius = 5f;
                a.reach = 2f; a.windupSeconds = .5f; a.lungeSpeed = 7f; a.lungeSeconds = .24f; a.hitRadius = 1.6f; a.recoverSeconds = 1.4f;
                a.amount = 7; a.returnSeconds = 480;
            }, (items.Meat, 5, 7), (items.Hide, 4, 5));

            var crab = Species("CuaDa", "Cua đá", Temperament.Defensive, a =>
            {
                a.health = 40; a.damage = 8; a.points = 15; a.killText = "bị cua đá kẹp";
                a.zone = Zone.Sea; a.offShore = -4f; a.lowestGround = Ground.Shallow; a.highestGround = Ground.Sand;
                a.walkSpeed = 1.1f; a.runSpeed = 3.2f; a.roamRadius = 5f;
                a.reach = 1.6f; a.windupSeconds = .45f; a.lungeSpeed = 6f; a.lungeSeconds = .2f; a.recoverSeconds = 1.4f;
                a.amount = 22; a.returnSeconds = 180;
            }, (items.Crab, 1, 2));

            var shark = Species("CaMap", "Cá mập", Temperament.SeaHunter, a =>
            {
                a.health = 140; a.damage = 25; a.points = 70; a.killText = "bị cá mập cắn"; a.heavy = true;
                a.warning = "Cá mập! Mau lên thuyền hoặc bơi vào chỗ nông.";
                a.zone = Zone.Sea; a.offShore = 16f; a.lowestGround = Ground.Deep; a.highestGround = Ground.Deep;
                a.walkSpeed = 2f; a.runSpeed = 5f; a.senseRadius = 11f; a.giveUpDistance = 20f; a.roamRadius = 16f;
                a.reach = 2.6f; a.windupSeconds = .5f; a.lungeSpeed = 10f; a.lungeSeconds = .3f; a.hitRadius = 1.3f; a.recoverSeconds = 2f;
                a.amount = 16; a.returnSeconds = 300;
            }, (items.Meat, 3, 4));

            var monster = Species("ThuyQuai", "Thủy quái", Temperament.SeaHunter, a =>
            {
                a.health = 300; a.damage = 35; a.points = 200; a.killText = "bị thủy quái kéo xuống biển"; a.heavy = true;
                a.warning = "Mặt nước cuộn lên, thủy quái tới! Chèo đi ngay.";
                a.zone = Zone.Sea; a.offShore = 60f; a.lowestGround = Ground.Deep; a.highestGround = Ground.Deep;
                a.walkSpeed = 1.2f; a.runSpeed = 4.4f; a.senseRadius = 13f; a.giveUpDistance = 24f; a.roamRadius = 14f;
                a.reach = 3.2f; a.windupSeconds = .8f; a.lungeSpeed = 6f; a.lungeSeconds = .3f; a.hitRadius = 2.4f; a.recoverSeconds = 1.8f;
                a.amount = 4; a.returnSeconds = 900;
            }, (items.Pearl, 3, 4));

            var fish = Species("CaNho", "Cá", Temperament.Timid, a =>
            {
                a.health = 6; a.points = 3; a.groupSize = 3;
                a.zone = Zone.Sea; a.offShore = 4f; a.lowestGround = Ground.Deep; a.highestGround = Ground.Shallow;
                a.walkSpeed = 1f; a.runSpeed = 3.4f; a.senseRadius = 2f; a.roamRadius = 8f;
                a.amount = 26; a.returnSeconds = 120;
            }, (items.Fish, 1, 1));

            var lizard = Species("ThanLanCat", "Thằn lằn cát", Temperament.Timid, a =>
            {
                a.health = 25; a.points = 10; a.burrows = true;
                a.zone = Zone.Desert; a.lowestGround = Ground.Dune; a.highestGround = Ground.Dune;
                a.walkSpeed = 1.4f; a.runSpeed = 5.4f; a.senseRadius = 3.4f; a.roamRadius = 8f;
                a.amount = 14; a.returnSeconds = 150;
            }, (items.Meat, 1, 2));

            var scorpion = Species("BoCapLon", "Bọ cạp lớn", Temperament.Burrower, a =>
            {
                a.health = 90; a.damage = 18; a.points = 50; a.killText = "bị bọ cạp chích"; a.heavy = true;
                a.burrows = true; a.poisonSeconds = 8f; a.warning = "Cát dưới chân sột soạt, bọ cạp trồi lên!";
                a.zone = Zone.Desert; a.lowestGround = Ground.Dune; a.highestGround = Ground.Dune;
                a.walkSpeed = 1.6f; a.runSpeed = 4.4f; a.senseRadius = 3.4f; a.giveUpDistance = 13f; a.roamRadius = 1f;
                a.reach = 2.4f; a.windupSeconds = .5f; a.lungeSpeed = 8f; a.lungeSeconds = .22f; a.hitRadius = 1.4f; a.recoverSeconds = 1.5f;
                a.amount = 16; a.returnSeconds = 360;
            }, (items.ScorpionShell, 1, 2));

            var salamander = Species("KyNhongLua", "Kỳ nhông lửa", Temperament.Territorial, a =>
            {
                a.health = 110; a.damage = 22; a.points = 80; a.killText = "bị kỳ nhông lửa thiêu"; a.heavy = true; a.burnSeconds = 4f;
                a.zone = Zone.Lava; a.lowestGround = Ground.Ash; a.highestGround = Ground.Lava;
                a.walkSpeed = 1.4f; a.runSpeed = 4.8f; a.senseRadius = 9f; a.giveUpDistance = 20f; a.roamRadius = 7f;
                a.reach = 2.5f; a.windupSeconds = .5f; a.lungeSpeed = 9f; a.lungeSeconds = .24f; a.hitRadius = 1.4f; a.recoverSeconds = 1.4f;
                a.amount = 14; a.returnSeconds = 420;
            }, (items.FireScale, 1, 2), (items.Meat, 1, 2));

            var giant = Species("KhongLo", "Khổng lồ nham thạch", Temperament.Territorial, a =>
            {
                a.health = 800; a.damage = 40; a.points = 500; a.killText = "bị khổng lồ nham thạch đập"; a.heavy = true; a.boss = true;
                a.warning = "Mặt đất rung chuyển, Khổng lồ nham thạch đã thức giấc!";
                a.zone = Zone.Lava; a.lowestGround = Ground.Ash; a.highestGround = Ground.Ash;
                a.walkSpeed = 1.2f; a.runSpeed = 3.4f; a.senseRadius = 11f; a.giveUpDistance = 19f; a.roamRadius = 2f;
                a.reach = 2.6f; a.windupSeconds = .85f; a.lungeSpeed = 0; a.lungeSeconds = .2f; a.hitRadius = 3f; a.recoverSeconds = 1.3f;
                a.amount = 1; a.returnSeconds = 1200;
            }, (items.FireStone, 12, 16));

            Voice(chicken, Sfx.Chicken, Sfx.None);
            Voice(boar, Sfx.Boar, Sfx.Bite);
            Voice(wolf, Sfx.Wolf, Sfx.Bite);
            Voice(bear, Sfx.Bear, Sfx.Bite);
            Voice(croc, Sfx.Croc, Sfx.Bite);
            Voice(deer, Sfx.Deer, Sfx.Bite);
            Voice(iceBear, Sfx.Bear, Sfx.Bite);
            Voice(crab, Sfx.Crab, Sfx.Bite);
            Voice(shark, Sfx.Shark, Sfx.Bite);
            Voice(monster, Sfx.Monster, Sfx.Bite);
            Voice(scorpion, Sfx.Scorpion, Sfx.Bite);
            Voice(salamander, Sfx.Hiss, Sfx.Flame);
            Voice(giant, Sfx.Giant, Sfx.None);

            return new[]
            {
                AnimalPrefab(chicken, "chicken", .3f, new Vector2(.9f, .9f), 2f),
                AnimalPrefab(boar, "boar", .5f, new Vector2(2f, 1.2f), 3f),
                AnimalPrefab(wolf, "wolf", .42f, new Vector2(2f, 1.3f), 3f),
                AnimalPrefab(bear, "bear", .65f, new Vector2(2.8f, 1.9f), 4f),
                AnimalPrefab(croc, "croc", .5f, new Vector2(3f, .9f), 5f),
                AnimalPrefab(deer, "deer", .5f, new Vector2(2.2f, 1.8f), 3f),
                AnimalPrefab(iceBear, "icebear", .65f, new Vector2(2.8f, 1.9f), 4f),
                AnimalPrefab(crab, "crab", .4f, new Vector2(1.5f, .9f), 2f),
                AnimalPrefab(shark, "shark", .5f, new Vector2(2.6f, 1f), 0),
                AnimalPrefab(monster, "monster", .8f, new Vector2(3.4f, 2.6f), 0),
                AnimalPrefab(fish, "fish", .25f, new Vector2(1f, .7f), 0),
                AnimalPrefab(lizard, "lizard", .3f, new Vector2(1.6f, .8f), 0),
                AnimalPrefab(scorpion, "scorpion", .55f, new Vector2(3f, 1.7f), 0),
                AnimalPrefab(salamander, "salamander", .55f, new Vector2(3.2f, 1.6f), 0),
                AnimalPrefab(giant, "giant", 1.1f, new Vector2(4.4f, 5f), 0)
            };
        }

        static AnimalData Species(string file, string name, Temperament temperament, Action<AnimalData> setup, params (ItemData item, int min, int max)[] loot) =>
            LoadOrCreate<AnimalData>($"{AnimalFolder}/{file}.asset", animal =>
            {
                animal.displayName = name;
                animal.temperament = temperament;
                animal.loot = loot.Select(l => new AnimalData.Loot { item = l.item, min = l.min, max = l.max }).ToArray();
                setup(animal);
            });

        /// <summary>Loài đã có file từ trước khi game có tiếng thì điền thêm tiếng kêu.</summary>
        static void Voice(AnimalData animal, Sfx voice, Sfx attack)
        {
            if (animal.voice != Sfx.None || animal.attackSound != Sfx.None) return;
            animal.voice = voice;
            animal.attackSound = attack;
            EditorUtility.SetDirty(animal);
        }

        /// <param name="waterWidth">Bề rộng phần bị nước che. Để 0 nếu hình đã vẽ sẵn mặt nước.</param>
        static Animal AnimalPrefab(AnimalData data, string art, float feetRadius, Vector2 bodySize, float waterWidth)
        {
            var go = new GameObject(data.displayName) { layer = AnimalLayer };
            go.AddComponent<NetworkObject>();
            go.AddComponent<NearbyOnly>();
            var position = go.AddComponent<NetworkTransform>(); // máy chủ điều khiển, máy khác chỉ nhận vị trí
            position.SyncPositionZ = false;
            position.SyncRotAngleX = position.SyncRotAngleY = position.SyncRotAngleZ = false;
            position.SyncScaleX = position.SyncScaleY = position.SyncScaleZ = false;
            position.PositionThreshold = .02f;
            position.PositionMaxInterpolationTime = .2f;

            var physics = go.AddComponent<Rigidbody2D>();
            physics.gravityScale = 0;
            physics.freezeRotation = true;
            physics.interpolation = RigidbodyInterpolation2D.Interpolate;

            var feet = go.AddComponent<CircleCollider2D>();
            feet.radius = feetRadius;
            feet.offset = new Vector2(0, feetRadius * .5f);
            feet.sharedMaterial = SlipperyMaterial();
            feet.excludeLayers = 1 << PlayerLayer;
            var target = go.AddComponent<CapsuleCollider2D>(); // vùng trúng đòn
            target.isTrigger = true;
            target.direction = CapsuleDirection2D.Horizontal;
            target.size = bodySize;
            target.offset = new Vector2(0, bodySize.y * .5f);

            var animal = go.AddComponent<Animal>();
            var motor = go.AddComponent<AnimalMotor>();
            var brain = go.AddComponent<AnimalBrain>();
            Assign(animal, ("data", data), ("brain", brain), ("motor", motor));
            Assign(motor, ("animal", animal), ("body", physics), ("feet", feet));
            Assign(brain, ("animal", animal), ("motor", motor));
            if (data.boss)
            {
                var special = go.AddComponent<GiantAttacks>();
                Assign(special, ("animal", animal), ("warning", DangerZonePrefab()));
                Assign(brain, ("special", special));
            }

            var visual = new GameObject("Hình");
            visual.transform.SetParent(go.transform, false);
            visual.AddComponent<SortingGroup>();
            var sinking = new GameObject("Phần chìm dưới nước").transform;
            sinking.SetParent(visual.transform, false);
            var figure = NewSprite("Thân", sinking, LoadSprite($"Animals/{art}_idle_0"), 0);
            figure.maskInteraction = SpriteMaskInteraction.VisibleOutsideMask;
            var animator = figure.gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = AnimatorFor(art);
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            var water = AddWaterLook(visual, sinking, null, waterWidth);
            float sink = waterWidth > 0 ? 3f : 0;
            AssignValues(water, ("shallowDepth", sink), ("deepDepth", sink));

            Assign(go.AddComponent<AnimalVoice>(), ("animal", animal));
            var bar = NewHealthBar(visual.transform, figure.sprite.rect.height / 16f + .1f, out var left);
            Assign(visual.AddComponent<AnimalLook>(),
                ("animal", animal), ("animator", animator), ("body", figure), ("healthBar", bar), ("healthLeft", left));
            return SavePrefab(go, "thu_" + art).GetComponent<Animal>();
        }

        /// <summary>Vòng đỏ báo trước chiêu của trùm.</summary>
        static DangerZone DangerZonePrefab()
        {
            var go = new GameObject("Vòng báo nguy");
            var unlit = UnlitMaterial();
            var small = LoadSprite("UI/danger_s");
            var rim = NewSprite("Viền", go.transform, small, -25);
            var fill = NewSprite("Phần đang lan ra", go.transform, small, -26);
            fill.color = new Color(1f, .24f, .1f, .55f);
            var boulder = NewSprite("Hòn đá", go.transform, LoadSprite("Animals/boulder"), 20);
            boulder.enabled = false;
            rim.sharedMaterial = fill.sharedMaterial = unlit;

            var sparks = new GameObject("Tia lửa").AddComponent<ParticleSystem>();
            sparks.transform.SetParent(go.transform, false);
            var main = sparks.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.35f, .8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 6f);
            main.startSize = new ParticleSystem.MinMaxCurve(2 / 16f, 5 / 16f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, .85f, .4f), new Color(1f, .35f, .12f));
            main.gravityModifier = .8f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = sparks.emission;
            emission.rateOverTime = 0;
            var shape = sparks.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = .8f;
            PixelParticles(sparks.gameObject, 21);
            sparks.GetComponent<ParticleSystemRenderer>().sharedMaterial = unlit;

            var zone = go.AddComponent<DangerZone>();
            Assign(zone, ("rim", rim), ("fill", fill), ("boulder", boulder), ("sparks", sparks));
            AssignArray(zone, "rims", new[] { small, LoadSprite("UI/danger_l") });
            return SavePrefab(go, "vong_bao_nguy").GetComponent<DangerZone>();
        }

        /// <summary>Thanh máu nhỏ trên đầu: nền tối 22 x 4 pixel, phần máu 20 x 2 pixel bên trong.</summary>
        static GameObject NewHealthBar(Transform parent, float height, out Transform left)
        {
            const float pixel = 1f / 16f;
            var bar = new GameObject("Thanh máu");
            bar.transform.SetParent(parent, false);
            bar.transform.localPosition = new Vector3(0, Mathf.Round(height / pixel) * pixel);
            var back = NewSprite("Nền", bar.transform, LoadSprite("UI/white"), 5);
            back.color = new Color32(43, 27, 33, 255);
            back.transform.localScale = new Vector3(22 / 4f, 1, 1);

            // Vật cha nằm ở mép trái, nên khi co giãn thì thanh ngắn lại từ bên phải.
            left = new GameObject("Phần máu còn lại").transform;
            left.SetParent(bar.transform, false);
            left.localPosition = new Vector3(-10 * pixel, 0);
            left.localScale = new Vector3(20 / 4f, .5f, 1);
            var fill = NewSprite("Màu", left, LoadSprite("UI/white"), 6);
            fill.color = new Color32(224, 74, 74, 255);
            fill.transform.localPosition = new Vector3(2 * pixel, 0);
            bar.SetActive(false);
            return bar;
        }

        // ------------------------------------------------------------ hoạt hình

        static RuntimeAnimatorController AnimatorFor(string art)
        {
            var shared = SharedAnimator();
            string path = $"{AnimationFolder}/{art}.overrideController";
            var own = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(path);
            if (own != null) return own;

            own = new AnimatorOverrideController(shared);
            var pairs = new List<KeyValuePair<AnimationClip, AnimationClip>>();
            own.GetOverrides(pairs);
            own.ApplyOverrides(pairs.Select(pair => new KeyValuePair<AnimationClip, AnimationClip>(
                pair.Key, Clip(art, (Pose)Enum.Parse(typeof(Pose), pair.Key.name.Split('_')[1])))).ToList());
            AssetDatabase.CreateAsset(own, path);
            return own;
        }

        /// <summary>Animator chung: tham số Pose bằng mấy thì nhảy sang ô đó.</summary>
        static AnimatorController SharedAnimator()
        {
            string path = AnimationFolder + "/Thu.controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (controller != null) return controller;

            controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.AddParameter("Pose", AnimatorControllerParameterType.Int);
            controller.AddParameter(new AnimatorControllerParameter { name = "Pace", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
            var machine = controller.layers[0].stateMachine;
            foreach (Pose pose in Enum.GetValues(typeof(Pose)))
            {
                var state = machine.AddState(pose.ToString(), new Vector3(320, 70 * (int)pose));
                state.motion = Clip("wolf", pose);
                if (pose == Pose.Walk)
                {
                    state.speedParameterActive = true;
                    state.speedParameter = "Pace";
                }
                var jump = machine.AddAnyStateTransition(state);
                jump.AddCondition(AnimatorConditionMode.Equals, (int)pose, "Pose");
                jump.hasExitTime = false;
                jump.duration = 0; // hình pixel đổi ngay, không pha trộn
                jump.canTransitionToSelf = false;
            }
            EditorUtility.SetDirty(controller);
            return controller;
        }

        /// <summary>Đoạn hoạt hình của một dáng, làm từ các hình trong Art/Animals.</summary>
        static AnimationClip Clip(string art, Pose pose)
        {
            string path = $"{AnimationFolder}/{art}_{pose}.anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip != null) return clip;

            bool fights = HasSprite($"Animals/{art}_attack_0"), hides = HasSprite($"Animals/{art}_hide_0");
            var (names, speed) = pose switch
            {
                Pose.Walk => (new[] { "walk_0", "walk_1", "walk_2", "walk_3" }, 8f),
                Pose.Ready when fights => (new[] { "attack_0" }, 1f),
                Pose.Strike when fights => (new[] { "attack_1", "attack_1", "attack_1", "attack_2" }, 12f),
                Pose.Hide when hides => (new[] { "hide_0", "hide_1" }, 1.5f),
                Pose.Dead => (new[] { "idle_1" }, 1f),
                _ => (new[] { "idle_0", "idle_1" }, 1.6f)
            };

            clip = new AnimationClip { frameRate = 60 };
            var keys = Enumerable.Range(0, names.Length + 1).Select(i => new ObjectReferenceKeyframe
            {
                time = i / speed, value = LoadSprite($"Animals/{art}_{names[i % names.Length]}") // khung cuối lặp lại khung đầu để đủ thời gian
            }).ToArray();
            if (pose == Pose.Strike) keys[names.Length].value = keys[names.Length - 1].value;
            AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys);
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = pose != Pose.Strike;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            AssetDatabase.CreateAsset(clip, path);
            return clip;
        }

        static bool HasSprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{Art}/{name}.png") != null;
    }
}
