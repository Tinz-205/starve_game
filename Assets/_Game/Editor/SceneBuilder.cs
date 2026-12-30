using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LucDiaMoi.Building;
using LucDiaMoi.CameraRig;
using LucDiaMoi.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace LucDiaMoi.EditorTools
{
    /// <summary>
    /// Dựng cảnh "Rừng": đồ, công thức, Tile, Prefab, nhân vật, camera, ánh sáng và giao diện.
    /// Tự chạy một lần khi cảnh chưa có. Muốn dựng lại, chọn menu Lục địa mới > Dựng lại cảnh Rừng.
    /// </summary>
    public static partial class SceneBuilder
    {
        const string Root = "Assets/_Game";
        const string Art = Root + "/Art";
        const string TileFolder = Root + "/Tiles";
        const string PrefabFolder = Root + "/Prefabs";
        const string ItemFolder = Root + "/Data/Items";
        const string RecipeFolder = Root + "/Data/Recipes";
        const string OutfitFolder = Root + "/Data/Outfits";
        const string AnimalFolder = Root + "/Data/Animals";
        const string AnimationFolder = Root + "/Animations";
        const string ScenePath = Root + "/Scenes/Rung.unity";

        [InitializeOnLoadMethod]
        static void RunOnce()
        {
            if (!File.Exists(ScenePath)) EditorApplication.update += BuildWhenReady;
        }

        /// <summary>Chờ Unity nhập hình và biên dịch xong rồi mới dựng cảnh.</summary>
        static void BuildWhenReady()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
            EditorApplication.update -= BuildWhenReady;
            if (File.Exists(ScenePath)) return;
            if (EditorSceneManager.GetActiveScene().isDirty)
            {
                Debug.LogWarning("Lục địa mới: cảnh đang mở chưa lưu nên chưa dựng cảnh Rừng. Lưu xong, chọn menu Lục địa mới > Dựng lại cảnh Rừng.");
                return;
            }
            Build();
        }

        [MenuItem("Lục địa mới/Mở cảnh Rừng", priority = 1)]
        static void OpenScene()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("Lục địa mới/Dựng lại cảnh Rừng", priority = 20)]
        static void Rebuild()
        {
            bool ok = !File.Exists(ScenePath) || EditorUtility.DisplayDialog("Dựng lại cảnh Rừng",
                "Cảnh Rừng, các Tile và Prefab sẽ được tạo lại, những gì bạn đã tự sửa trong đó sẽ mất. Các file trong Data (đồ, công thức, loài thú) và Animations được giữ nguyên.", "Dựng lại", "Hủy");
            if (ok && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Build();
        }

        static void Build()
        {
            foreach (var folder in new[] { TileFolder, PrefabFolder, ItemFolder, RecipeFolder, OutfitFolder, AnimalFolder, AnimationFolder, Root + "/Scenes" }) Directory.CreateDirectory(folder);
            AssetDatabase.Refresh();
            PixelArtImporter.FixMissed();
            SoundImporter.FixMissed();

            SortByFeet();
            NameLayers();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var items = CreateItems();
            var data = CreateGameData(CreateRecipes(items));
            CreateBuildings(items, data);
            CreateDayNight();
            CreateCamera();
            CreateForest(items);
            CreateAudio();
            CreateInterface(CreateSession(PlayerPrefab(items, data), CreateAnimals(items)));

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("Lục địa mới: đã dựng xong cảnh Rừng. Bấm Play để chơi.");
        }

        // ------------------------------------------------------------ đồ họa

        /// <summary>
        /// Bảo Renderer2D vẽ theo trục Y: vật nào có chân thấp hơn trên màn hình thì đứng trước.
        /// </summary>
        static void SortByFeet()
        {
            var pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (pipeline == null)
            {
                Debug.LogError("Lục địa mới: project chưa dùng URP. Hãy tạo project từ mẫu Universal 2D.");
                return;
            }

            bool found = false;
            foreach (var guid in AssetDatabase.FindAssets("t:Renderer2DData"))
            {
                var data = AssetDatabase.LoadAssetAtPath<ScriptableObject>(AssetDatabase.GUIDToAssetPath(guid));
                var so = new SerializedObject(data);
                var mode = so.FindProperty("m_TransparencySortMode");
                var axis = so.FindProperty("m_TransparencySortAxis");
                if (mode == null || axis == null) continue;
                mode.intValue = (int)TransparencySortMode.CustomAxis;
                axis.vector3Value = Vector3.up;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(data);
                found = true;
            }
            if (!found) Debug.LogError("Lục địa mới: không đặt được trục sắp xếp cho Renderer2D.");
        }

        /// <summary>
        /// Người chơi và thú nằm ở hai lớp va chạm riêng, để thú không đẩy người chơi đi.
        /// Cây, đá ở lớp mặc định, tường và rương ở lớp "Công trình", cả hai lớp đó cản mọi người và mọi thú.
        /// </summary>
        const int PlayerLayer = 8, AnimalLayer = 9;

        static void NameLayers()
        {
            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = settings.FindProperty("layers");
            layers.GetArrayElementAtIndex(PlayerLayer).stringValue = "Người chơi";
            layers.GetArrayElementAtIndex(AnimalLayer).stringValue = "Thú";
            layers.GetArrayElementAtIndex(Structure.Layer).stringValue = "Công trình";
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        static void CreateDayNight()
        {
            var sun = new GameObject("Ngày và đêm").AddComponent<Light2D>();
            sun.lightType = Light2D.LightType.Global;
            Assign(sun.gameObject.AddComponent<DayNight>(), ("sun", sun));
            new GameObject("Bão tuyết").AddComponent<SnowWeather>();
        }

        /// <summary>Bông tuyết sinh ra trong một khung rộng hơn màn hình rồi bay theo gió.</summary>
        static ParticleSystem CreateSnowfall()
        {
            var go = new GameObject("Tuyết rơi");
            var snow = go.AddComponent<ParticleSystem>();
            var main = snow.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2f, 3.2f);
            main.startSpeed = 0;
            main.startSize = new ParticleSystem.MinMaxCurve(1 / 16f, 2 / 16f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1, 1, 1, .95f), new Color(.86f, .9f, 1f, .8f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 1500;
            var emission = snow.emission;
            emission.rateOverTime = 0;
            var shape = snow.shape;
            shape.shapeType = ParticleSystemShapeType.Rectangle;
            shape.scale = new Vector3(56, 32, 1);
            var wind = snow.velocityOverLifetime;
            wind.enabled = true;
            wind.space = ParticleSystemSimulationSpace.World;
            wind.x = -.8f;
            wind.y = -2.2f;
            wind.z = 0;
            PixelParticles(go, 100);
            return snow;
        }

        /// <summary>Cát bay ngang màn hình ở sa mạc.</summary>
        static ParticleSystem CreateDust()
        {
            var dust = AirParticles("Cát bay", 1.6f, 2.8f, new Color(1f, .93f, .72f, .75f), new Color(.86f, .66f, .4f, .6f), 200);
            var wind = dust.velocityOverLifetime;
            wind.x = new ParticleSystem.MinMaxCurve(4.5f, 8f);
            wind.y = new ParticleSystem.MinMaxCurve(-.5f, .4f);
            PixelParticles(dust.gameObject, 100);
            return dust;
        }

        /// <summary>Tàn lửa bay lên ở vùng dung nham, tự sáng nên ban đêm rất rõ.</summary>
        static ParticleSystem CreateEmbers()
        {
            var embers = AirParticles("Tàn lửa", 2f, 3.6f, new Color(1f, .72f, .28f, 1f), new Color(1f, .36f, .14f, .9f), 160);
            var wind = embers.velocityOverLifetime;
            wind.x = new ParticleSystem.MinMaxCurve(-.5f, .9f);
            wind.y = new ParticleSystem.MinMaxCurve(.8f, 2f);
            PixelParticles(embers.gameObject, 100);
            embers.GetComponent<ParticleSystemRenderer>().sharedMaterial = UnlitMaterial();
            return embers;
        }

        /// <summary>Lá rơi chao qua chao lại trong rừng.</summary>
        static ParticleSystem CreateLeaves()
        {
            var leaves = AirParticles("Lá rơi", 5f, 8f, new Color(.62f, .74f, .3f, 1f), new Color(.88f, .62f, .26f, 1f), 60);
            var main = leaves.main;
            main.startSize = new ParticleSystem.MinMaxCurve(2 / 16f, 3 / 16f);
            var wind = leaves.velocityOverLifetime;
            wind.x = new ParticleSystem.MinMaxCurve(-.9f, .1f);
            wind.y = new ParticleSystem.MinMaxCurve(-1.3f, -.7f);
            Wander(leaves, .7f, .5f);
            PixelParticles(leaves.gameObject, 100);
            return leaves;
        }

        /// <summary>Đom đóm lập lòe trong rừng ban đêm, tự sáng.</summary>
        static ParticleSystem CreateFireflies()
        {
            var flies = AirParticles("Đom đóm", 3f, 6f, new Color(.86f, 1f, .42f, 1f), new Color(1f, .92f, .4f, .9f), 80);
            var wind = flies.velocityOverLifetime;
            wind.x = new ParticleSystem.MinMaxCurve(-.25f, .25f);
            wind.y = new ParticleSystem.MinMaxCurve(-.1f, .25f);
            var main = flies.main;
            main.startSize = 2 / 16f;
            Wander(flies, .55f, .8f);
            var blink = new Gradient();
            blink.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .15f), new GradientAlphaKey(.1f, .35f), new GradientAlphaKey(1, .5f),
                    new GradientAlphaKey(.1f, .68f), new GradientAlphaKey(1, .84f), new GradientAlphaKey(0, 1) });
            var fade = flies.colorOverLifetime;
            fade.color = new ParticleSystem.MinMaxGradient(blink);
            PixelParticles(flies.gameObject, 100);
            flies.GetComponent<ParticleSystemRenderer>().sharedMaterial = UnlitMaterial();
            return flies;
        }

        static void Wander(ParticleSystem particles, float strength, float frequency)
        {
            var noise = particles.noise;
            noise.enabled = true;
            noise.strength = strength;
            noise.frequency = frequency;
        }

        /// <summary>Hạt nhỏ sinh ra khắp màn hình, WeatherView chỉnh số lượng.</summary>
        static ParticleSystem AirParticles(string name, float shortest, float longest, Color one, Color two, int most)
        {
            var air = new GameObject(name).AddComponent<ParticleSystem>();
            var main = air.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(shortest, longest);
            main.startSpeed = 0;
            main.startSize = new ParticleSystem.MinMaxCurve(1 / 16f, 2 / 16f);
            main.startColor = new ParticleSystem.MinMaxGradient(one, two);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = most;
            var emission = air.emission;
            emission.rateOverTime = 0;
            var shape = air.shape;
            shape.shapeType = ParticleSystemShapeType.Rectangle;
            shape.scale = new Vector3(44, 26, 1);
            var wind = air.velocityOverLifetime;
            wind.enabled = true;
            wind.space = ParticleSystemSimulationSpace.World;
            wind.z = new ParticleSystem.MinMaxCurve(0, 0); // ba trục phải cùng một kiểu số
            var fade = air.colorOverLifetime;
            fade.enabled = true;
            fade.color = FadeOut();
            return air;
        }

        /// <summary>Hiện dần rồi tan dần.</summary>
        static ParticleSystem.MinMaxGradient FadeOut()
        {
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .15f), new GradientAlphaKey(1, .6f), new GradientAlphaKey(0, 1) });
            return new ParticleSystem.MinMaxGradient(gradient);
        }

        /// <summary>Chất liệu không chịu ánh sáng ngày đêm, cho lửa và dung nham.</summary>
        static Material UnlitMaterial()
        {
            const string path = PrefabFolder + "/TuPhatSang.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            material = new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default"));
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        /// <summary>Đèn tròn, mờ dần ra mép.</summary>
        static Light2D NewLight(string name, Transform parent, Vector3 position, float radius, Color color)
        {
            var light = new GameObject(name).AddComponent<Light2D>();
            light.transform.SetParent(parent, false);
            light.transform.localPosition = position;
            light.lightType = Light2D.LightType.Point;
            light.pointLightInnerRadius = 0;
            light.pointLightOuterRadius = radius;
            light.falloffIntensity = .5f;
            light.color = color;
            return light;
        }

        static void CreateCamera()
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            go.transform.position = new Vector3(0, 0, -10);
            var camera = go.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 270f / 16f / 2f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(24, 48, 46, 255);
            go.AddComponent<AudioListener>();

            go.AddComponent<CameraFollow>(); // cũng lo việc phóng hình theo số nguyên
        }

        // ------------------------------------------------------------ tiện ích

        static SpriteRenderer NewSprite(string name, Transform parent, Sprite sprite, int order)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            renderer.spriteSortPoint = SpriteSortPoint.Pivot; // so trước sau bằng chân, không phải giữa hình
            return renderer;
        }

        static Sprite LoadSprite(string name)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{Art}/{name}.png");
            if (sprite == null) throw new FileNotFoundException("Thiếu hình: " + name);
            return sprite;
        }

        /// <summary>Gán vào các ô [SerializeField], giống như kéo thả trong Inspector.</summary>
        static void Assign(Object component, params (string field, Object value)[] values)
        {
            var so = new SerializedObject(component);
            foreach (var (field, value) in values) Property(so, field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Gán số, bật tắt hoặc lựa chọn (enum).</summary>
        static void AssignValues(Object component, params (string field, object value)[] values)
        {
            var so = new SerializedObject(component);
            foreach (var (field, value) in values)
            {
                var property = Property(so, field);
                switch (value)
                {
                    case bool flag: property.boolValue = flag; break;
                    case float number: property.floatValue = number; break;
                    case Vector2 pair: property.vector2Value = pair; break;
                    default: property.intValue = Convert.ToInt32(value); break;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void AssignArray(Object component, string field, IReadOnlyList<Object> values)
        {
            var so = new SerializedObject(component);
            Fill(Property(so, field), values);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void AssignProps(ForestBuilder builder, Dictionary<PropKind, GameObject[]> table)
        {
            var so = new SerializedObject(builder);
            var list = Property(so, "props");
            list.arraySize = table.Count;
            int i = 0;
            foreach (var pair in table)
            {
                var item = list.GetArrayElementAtIndex(i++);
                item.FindPropertyRelative("kind").intValue = (int)pair.Key;
                Fill(item.FindPropertyRelative("prefabs"), pair.Value);
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void Fill(SerializedProperty array, IReadOnlyList<Object> values)
        {
            array.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        static SerializedProperty Property(SerializedObject so, string field) =>
            so.FindProperty(field) ?? throw new ArgumentException($"Không có ô '{field}' trong {so.targetObject.GetType().Name}");
    }
}
