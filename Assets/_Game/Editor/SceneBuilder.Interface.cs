using System.Linq;
using LucDiaMoi.Building;
using LucDiaMoi.Items;
using LucDiaMoi.Network;
using LucDiaMoi.Player;
using LucDiaMoi.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace LucDiaMoi.EditorTools
{
    /// <summary>Phần dựng giao diện.</summary>
    public static partial class SceneBuilder
    {
        const int TextSize = 28; // phông chữ vẽ trên lưới 14 pixel, nên cỡ chữ là bội của 14 thì mới sắc nét
        const float SlotSize = 66;
        const float SlotStep = 72;

        static readonly Color32 Cream = new Color32(255, 243, 214, 255);

        /// <summary>Toàn bộ giao diện. Kích thước tính theo màn hình 1920 x 1080, InterfaceScale lo các màn hình khác.</summary>
        static void CreateInterface(GameSession session)
        {
            var events = new GameObject("Hệ thống bấm chuột", typeof(EventSystem));
            events.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();

            var canvas = new GameObject("Giao diện").AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = true;
            canvas.gameObject.AddComponent<GraphicRaycaster>();
            var scaler = canvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.referencePixelsPerUnit = 16;

            var play = NewGroup("Khi đang chơi", canvas.transform);
            CreateWeather(play);
            CreateHitFeedback(play);
            CreateNameTags(play);
            CreateMiniMap(play);
            CreateToasts(play);
            CreateBossBar(play);
            CreateRanking(play);
            CreateChat(play);
            CreateFirstSteps(play);
            CreateHud(play);
            CreateDeathScreen(play);
            CreatePauseMenu(play, session);
            play.gameObject.SetActive(false);

            CreateLobby(canvas.transform, play.gameObject, session);

            var meter = NewText("Bảng đo F3", canvas.transform, Vector2.up, new Vector2(24, -240), new Vector2(900, 70), TextAnchor.UpperLeft);
            Assign(canvas.gameObject.AddComponent<PerformanceView>(), ("label", meter));
        }

        /// <summary>Khung trống phủ kín màn hình, để bật tắt cả nhóm một lần.</summary>
        static Transform NewGroup(string name, Transform parent)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            Stretch(rect);
            return rect;
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = rect.anchoredPosition = Vector2.zero;
        }

        static void CreateHud(Transform canvas)
        {
            var hud = canvas.gameObject.AddComponent<Hud>();

            // Bốn thanh chỉ số, góc dưới bên trái.
            var bars = NewUI<Image>("Thanh chỉ số", canvas, Vector2.zero, new Vector2(24, 24), new Vector2(366, 208));
            Slice(bars, "UI/panel", 3);
            Assign(hud,
                ("health", NewBar(bars.transform, 0, "Máu", "health", new Color32(224, 74, 74, 255))),
                ("food", NewBar(bars.transform, 1, "No", "food", new Color32(230, 158, 62, 255))),
                ("water", NewBar(bars.transform, 2, "Nước", "water", new Color32(74, 160, 228, 255))),
                ("warmth", NewBar(bars.transform, 3, "Nhiệt", "heat", new Color32(236, 112, 56, 255))));

            // Hơi thở, ngay trên bốn thanh kia, chỉ hiện khi lặn.
            var lungs = NewUI<Image>("Thanh hơi thở", canvas, Vector2.zero, new Vector2(24, 240), new Vector2(366, 66));
            Slice(lungs, "UI/panel", 3);
            Assign(hud, ("breath", NewBar(lungs.transform, 0, "Hơi thở", "breath", new Color32(127, 212, 236, 255))), ("breathPanel", lungs.gameObject));
            lungs.gameObject.SetActive(false);

            // Đồng hồ và điểm, góc trên bên phải.
            var clock = NewUI<Image>("Đồng hồ", canvas, Vector2.one, new Vector2(-24, -24), new Vector2(330, 96));
            Slice(clock, "UI/panel", 3);
            var icon = NewUI<Image>("Mặt trời", clock.transform, new Vector2(0, .5f), new Vector2(18, 0), new Vector2(44, 44));
            icon.sprite = LoadSprite("UI/icon_sun");
            var title = NewText("Ngày", clock.transform, Vector2.up, new Vector2(78, -14), new Vector2(246, 34), TextAnchor.MiddleLeft);
            var detail = NewText("Thời gian và điểm", clock.transform, Vector2.up, new Vector2(78, -48), new Vector2(246, 34), TextAnchor.MiddleLeft);
            Assign(hud, ("clockIcon", icon), ("sun", LoadSprite("UI/icon_sun")), ("moon", LoadSprite("UI/icon_moon")),
                ("clockTitle", title), ("clockDetail", detail));

            // Tám ô đồ nhanh, giữa cạnh dưới.
            var bottom = new Vector2(.5f, 0);
            var quick = NewUI<Image>("Ô đồ nhanh", canvas, bottom, new Vector2(0, 24), new Vector2(SlotStep * 8 + 18, SlotSize + 24));
            Slice(quick, "UI/panel", 3);
            for (int i = 0; i < Inventory.QuickSlots; i++)
                NewSlot(quick.transform, i, new Vector2(12 + i * SlotStep, -12), true);
            var hint = NewText("Gợi ý", canvas, bottom, new Vector2(0, 120), new Vector2(900, 34), TextAnchor.MiddleCenter);

            var bag = CreateBagPanel(canvas);
            Assign(hud, ("hint", hint), ("bagPanel", bag));
            CreateChestPanel(canvas, bag.GetComponent<RectTransform>(), CreatePackPanel(canvas, bag.transform));
            CreateTeamList(canvas);
            Assign(canvas.parent.gameObject.AddComponent<InterfaceScale>(), ("bagPanel", bag.GetComponent<RectTransform>()));
        }

        static StatBar NewBar(Transform parent, int row, string name, string icon, Color color)
        {
            float y = -14 - row * 46;
            var picture = NewUI<Image>(name, parent, Vector2.up, new Vector2(16, y - 4), new Vector2(33, 33));
            picture.sprite = LoadSprite("UI/icon_" + icon);

            var back = NewUI<Image>("Khung", picture.transform, Vector2.up, new Vector2(45, -4), new Vector2(222, 24));
            Slice(back, "UI/bar", 3);
            var fill = NewUI<Image>("Phần còn lại", back.transform, new Vector2(0, .5f), new Vector2(6, 0), new Vector2(210, 12));
            fill.sprite = LoadSprite("UI/bar_fill");
            fill.color = color;
            var number = NewText("Số", picture.transform, Vector2.up, new Vector2(274, 1), new Vector2(54, 34), TextAnchor.MiddleRight);

            var bar = picture.gameObject.AddComponent<StatBar>();
            Assign(bar, ("fill", fill), ("icon", picture), ("number", number));
            return bar;
        }

        /// <summary>Bảng mở bằng phím Tab: ô chứa ở trên, công thức ở dưới.</summary>
        static GameObject CreateBagPanel(Transform canvas)
        {
            var panel = NewUI<Image>("Túi đồ", canvas, Vector2.one, new Vector2(-24, -132), new Vector2(480, 624));
            Slice(panel, "UI/panel", 3);
            panel.raycastTarget = true; // bấm vào bảng thì nhân vật không vung tay
            var root = panel.transform;

            NewText("Chữ túi đồ", root, Vector2.up, new Vector2(20, -12), new Vector2(200, 34), TextAnchor.MiddleLeft).text = "Túi đồ";
            NewText("Chữ bỏ đồ", root, Vector2.one, new Vector2(-20, -12), new Vector2(330, 34), TextAnchor.MiddleRight).text = "Kéo ra ngoài để bỏ xuống đất";
            for (int i = 0; i < Inventory.StorageSlots; i++)
                NewSlot(root, Inventory.QuickSlots + i, new Vector2(20 + i % 4 * SlotStep, -50 - i / 4 * SlotStep), false);

            NewText("Chữ chế đồ", root, Vector2.up, new Vector2(20, -200), new Vector2(440, 34), TextAnchor.MiddleLeft).text = "Chế đồ";
            CreateCraftingList(root);

            // Ô đồ đang mặc, bên phải các ô chứa.
            NewText("Chữ đang mặc", root, Vector2.up, new Vector2(320, -56), new Vector2(140, 34), TextAnchor.MiddleCenter).text = "Đang mặc";
            NewSlot(root, Inventory.WornSlot, new Vector2(320, -96), false, "UI/slot_coat");
            NewSlot(root, Inventory.BackSlot, new Vector2(320 + SlotStep, -96), false, "UI/slot_pack");
            return panel.gameObject;
        }

        /// <summary>Tám ô của balo, dính vào cạnh trái của bảng túi đồ. Chỉ hiện khi đang đeo balo.</summary>
        static RectTransform CreatePackPanel(Transform canvas, Transform bagPanel)
        {
            var panel = NewUI<Image>("Balo", bagPanel, Vector2.up, Vector2.zero, new Vector2(SlotStep * 4 + 34, 208));
            panel.rectTransform.pivot = Vector2.one;
            panel.rectTransform.anchoredPosition = new Vector2(-12, 0);
            Slice(panel, "UI/panel", 3);
            panel.raycastTarget = true;
            NewText("Chữ balo", panel.transform, Vector2.up, new Vector2(20, -12), new Vector2(280, 34), TextAnchor.MiddleLeft).text = "Balo";
            for (int i = 0; i < Inventory.PackSlots; i++)
                NewSlot(panel.transform, Inventory.QuickSlots + Inventory.StorageSlots + i, new Vector2(20 + i % 4 * SlotStep, -50 - i / 4 * SlotStep), false);
            panel.gameObject.SetActive(false);
            Assign(canvas.gameObject.AddComponent<PackView>(), ("panel", panel.gameObject));
            return panel.rectTransform;
        }

        /// <summary>Năm người nhiều điểm nhất, dưới đồng hồ. Mở túi đồ thì bảng túi che lên trên.</summary>
        static void CreateRanking(Transform canvas)
        {
            const int rows = 5;
            var panel = NewUI<Image>("Bảng xếp hạng", canvas, Vector2.one, new Vector2(-24, -132), new Vector2(330, 226));
            Slice(panel, "UI/panel", 3);
            NewText("Chữ xếp hạng", panel.transform, Vector2.up, new Vector2(18, -8), new Vector2(290, 34), TextAnchor.MiddleLeft).text = "Xếp hạng";
            var names = Enumerable.Range(0, rows).Select(i =>
                NewText("Tên " + (i + 1), panel.transform, Vector2.up, new Vector2(18, -44 - i * 34), new Vector2(220, 34), TextAnchor.MiddleLeft)).ToArray();
            var scores = Enumerable.Range(0, rows).Select(i =>
                NewText("Điểm " + (i + 1), panel.transform, Vector2.one, new Vector2(-18, -44 - i * 34), new Vector2(80, 34), TextAnchor.MiddleRight)).ToArray();
            panel.gameObject.SetActive(false);
            var view = canvas.gameObject.AddComponent<RankView>();
            Assign(view, ("panel", panel.rectTransform));
            AssignArray(view, "names", names);
            AssignArray(view, "scores", scores);
        }

        /// <summary>Khung trò chuyện, phía trên các thanh chỉ số.</summary>
        static void CreateChat(Transform canvas)
        {
            const int rows = 6;
            var back = NewUI<Image>("Nền trò chuyện", canvas, Vector2.zero, new Vector2(24, 316), new Vector2(620, 62 + rows * 34));
            back.color = new Color(.1f, .07f, .12f, .55f);
            var box = NewUI<Image>("Ô trò chuyện", canvas, Vector2.zero, new Vector2(30, 322), new Vector2(608, 48));
            Slice(box, "UI/slot", 3);
            box.raycastTarget = true;
            var field = FieldIn(box, "Nhập lời nhắn, Enter để gửi", PlayerChat.MaxLength);
            var lines = Enumerable.Range(0, rows).Select(i =>
                NewText("Dòng trò chuyện " + (i + 1), canvas, Vector2.zero, new Vector2(34, 372 + i * 34), new Vector2(1200, 34), TextAnchor.MiddleLeft)).ToArray();
            var view = canvas.gameObject.AddComponent<ChatView>();
            Assign(view, ("field", field), ("fieldBox", box.gameObject), ("backdrop", back.gameObject));
            AssignArray(view, "lines", lines);
        }

        /// <summary>Dòng chỉ việc cho người mới, giữa cạnh trên.</summary>
        static void CreateFirstSteps(Transform canvas)
        {
            var top = new Vector2(.5f, 1);
            var panel = NewUI<Image>("Hướng dẫn cho người mới", canvas, top, new Vector2(0, -24), new Vector2(1040, 58));
            Slice(panel, "UI/panel", 3);
            var line = NewText("Việc cần làm", panel.transform, Vector2.one * .5f, Vector2.zero, new Vector2(1010, 34), TextAnchor.MiddleCenter);
            Assign(canvas.gameObject.AddComponent<FirstSteps>(), ("panel", panel.gameObject), ("line", line),
                ("axe", LoadRecipe("axe")), ("campfire", LoadRecipe("campfire")));
        }

        static RecipeData LoadRecipe(string file) => AssetDatabase.LoadAssetAtPath<RecipeData>($"{RecipeFolder}/{file}.asset");

        /// <summary>Tên và máu của trùm, giữa cạnh trên màn hình.</summary>
        static void CreateBossBar(Transform canvas)
        {
            var top = new Vector2(.5f, 1);
            var panel = NewUI<Image>("Thanh máu trùm", canvas, top, new Vector2(0, -24), new Vector2(618, 90));
            Slice(panel, "UI/panel", 3);
            var title = NewText("Tên trùm", panel.transform, top, new Vector2(0, -10), new Vector2(570, 34), TextAnchor.MiddleCenter);
            var back = NewUI<Image>("Khung", panel.transform, top, new Vector2(0, -48), new Vector2(582, 27));
            Slice(back, "UI/bar", 3);
            var fill = NewUI<Image>("Phần còn lại", back.transform, new Vector2(0, .5f), new Vector2(6, 0), new Vector2(570, 15));
            fill.sprite = LoadSprite("UI/bar_fill");
            fill.color = new Color32(240, 100, 44, 255);
            panel.gameObject.SetActive(false);
            Assign(canvas.gameObject.AddComponent<BossView>(), ("panel", panel.gameObject), ("title", title), ("fill", fill));
        }

        /// <summary>Bảng rương, bên trái bảng túi đồ: 4 cột, 6 hàng.</summary>
        static void CreateChestPanel(Transform canvas, RectTransform bagPanel, RectTransform packPanel)
        {
            const int columns = 4;
            var panel = NewUI<Image>("Rương", canvas, Vector2.one, new Vector2(-516, -132), new Vector2(SlotStep * columns + 34, 560));
            Slice(panel, "UI/panel", 3);
            panel.raycastTarget = true;
            NewText("Chữ rương", panel.transform, Vector2.up, new Vector2(20, -12), new Vector2(280, 34), TextAnchor.MiddleLeft).text = "Rương";
            for (int i = 0; i < Chest.Slots; i++)
                NewSlot(panel.transform, i, new Vector2(20 + i % columns * SlotStep, -50 - i / columns * SlotStep), false, null, true);
            var help = NewText("Hướng dẫn", panel.transform, Vector2.zero, new Vector2(20, 14), new Vector2(290, 34), TextAnchor.MiddleLeft);
            help.text = "Bấm để lấy";
            var help2 = NewText("Hướng dẫn 2", panel.transform, Vector2.right, new Vector2(-20, 14), new Vector2(290, 34), TextAnchor.MiddleRight);
            help2.text = "Phải: cất";
            panel.gameObject.SetActive(false);
            Assign(canvas.gameObject.AddComponent<ChestView>(), ("panel", panel.rectTransform), ("bagPanel", bagPanel), ("packPanel", packPanel));
        }

        /// <summary>Tên và máu của hai đồng đội, góc trên bên trái.</summary>
        static void CreateTeamList(Transform canvas)
        {
            var rows = new Image[PlayerTeam.MaxSize - 1];
            var names = new Text[rows.Length];
            var healths = new StatBar[rows.Length];
            for (int i = 0; i < rows.Length; i++)
            {
                rows[i] = NewUI<Image>("Đồng đội " + (i + 1), canvas, Vector2.up, new Vector2(24, -24 - i * 104), new Vector2(366, 96));
                Slice(rows[i], "UI/panel", 3);
                names[i] = NewText("Tên", rows[i].transform, Vector2.up, new Vector2(18, -8), new Vector2(330, 34), TextAnchor.MiddleLeft);
                healths[i] = NewBar(rows[i].transform, 0, "Máu", "health", new Color32(224, 74, 74, 255));
                ((RectTransform)healths[i].transform).anchoredPosition = new Vector2(16, -48);
            }
            var view = canvas.gameObject.AddComponent<TeamView>();
            AssignArray(view, "rows", rows.Select(row => row.gameObject).ToArray());
            AssignArray(view, "names", names);
            AssignArray(view, "healths", healths);
        }

        /// <summary>Danh sách cuộn được: khung ngoài che phần thừa, nội dung bên trong dài bao nhiêu cũng được.</summary>
        static void CreateCraftingList(Transform root)
        {
            var frame = NewUI<Image>("Danh sách món", root, Vector2.up, new Vector2(20, -240), new Vector2(440, 366));
            frame.enabled = false; // chỉ làm khung chứa
            frame.gameObject.AddComponent<RectMask2D>();

            var stop = NewText("Chữ dừng", root, Vector2.one, new Vector2(-20, -200), new Vector2(300, 34), TextAnchor.MiddleRight);
            stop.text = "Chuột phải để dừng";
            stop.gameObject.SetActive(false);

            var content = (RectTransform)new GameObject("Nội dung", typeof(RectTransform)).transform;
            content.SetParent(frame.transform, false);
            content.anchorMin = content.pivot = Vector2.up;
            content.anchorMax = Vector2.one;
            content.sizeDelta = content.anchoredPosition = Vector2.zero;
            Assign(content.gameObject.AddComponent<CraftingView>(), ("rowPrefab", NewCraftRow(content)), ("stopHint", stop.gameObject));

            var track = NewUI<Image>("Thanh cuộn", frame.transform, Vector2.one, Vector2.zero, new Vector2(12, 366));
            Slice(track, "UI/bar", 3);
            track.raycastTarget = true;
            var handle = NewUI<Image>("Tay nắm", track.transform, Vector2.one * .5f, Vector2.zero, Vector2.zero);
            Slice(handle, "UI/button", 3);
            handle.raycastTarget = true;
            Stretch(handle.rectTransform);
            var bar = track.gameObject.AddComponent<Scrollbar>();
            bar.handleRect = handle.rectTransform;
            bar.targetGraphic = handle;
            bar.direction = Scrollbar.Direction.BottomToTop;
            bar.navigation = new Navigation { mode = Navigation.Mode.None };

            var scroll = frame.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = frame.rectTransform;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 37;
            scroll.verticalScrollbar = bar;
        }

        static CraftRow NewCraftRow(Transform parent)
        {
            var row = NewUI<Image>("Món", parent, Vector2.up, Vector2.zero, new Vector2(422, 70));
            Slice(row, "UI/button", 3);
            row.raycastTarget = true;
            var fill = NewUI<Image>("Đã làm được", row.transform, Vector2.zero, Vector2.zero, Vector2.zero);
            fill.color = new Color32(255, 214, 110, 110);
            Stretch(fill.rectTransform);
            fill.rectTransform.sizeDelta = new Vector2(0, -8); // chừa viền của dòng
            fill.gameObject.SetActive(false);
            var icon = NewUI<Image>("Hình món", row.transform, new Vector2(0, .5f), new Vector2(12, 0), new Vector2(48, 48));
            var title = NewText("Tên món", row.transform, Vector2.up, new Vector2(72, -3), new Vector2(344, 32), TextAnchor.MiddleLeft);
            var needs = NewText("Nguyên liệu", row.transform, Vector2.up, new Vector2(72, -33), new Vector2(344, 32), TextAnchor.MiddleLeft);
            var time = NewText("Thời gian", row.transform, Vector2.one, new Vector2(-10, -3), new Vector2(160, 32), TextAnchor.MiddleRight);

            var craft = row.gameObject.AddComponent<CraftRow>();
            Assign(craft, ("time", time), ("fill", fill.rectTransform), ("icon", icon), ("title", title), ("ingredients", needs), ("group", row.gameObject.AddComponent<CanvasGroup>()));
            return craft;
        }

        static void NewSlot(Transform parent, int index, Vector2 position, bool numbered, string emptyPicture = null, bool inChest = false)
        {
            var back = NewUI<Image>("Ô " + (index + 1), parent, Vector2.up, position, Vector2.one * SlotSize);
            Slice(back, "UI/slot", 3);
            back.raycastTarget = true;

            var highlight = NewUI<Image>("Đang chọn", back.transform, Vector2.one * .5f, Vector2.zero, Vector2.one * SlotSize);
            Slice(highlight, "UI/slot_selected", 3);
            highlight.gameObject.SetActive(false);

            Image placeholder = null;
            if (emptyPicture != null)
            {
                placeholder = NewUI<Image>("Hình gợi ý", back.transform, Vector2.one * .5f, Vector2.zero, Vector2.one * 48);
                placeholder.sprite = LoadSprite(emptyPicture);
            }

            var icon = NewUI<Image>("Hình", back.transform, Vector2.one * .5f, Vector2.zero, Vector2.one * 48);
            icon.enabled = false;
            icon.gameObject.AddComponent<Canvas>(); // để khi kéo, hình nổi lên trên mọi ô khác
            var count = NewText("Số lượng", back.transform, Vector2.right, new Vector2(-6, 0), new Vector2(60, 30), TextAnchor.LowerRight);
            if (numbered)
                NewText("Phím", back.transform, Vector2.up, new Vector2(7, 1), new Vector2(30, 30), TextAnchor.UpperLeft).text = (index + 1).ToString();

            var slot = back.gameObject.AddComponent<SlotView>();
            Assign(slot, ("icon", icon), ("iconLayer", icon.GetComponent<Canvas>()), ("count", count), ("highlight", highlight.gameObject),
                ("placeholder", placeholder != null ? placeholder.gameObject : null));
            AssignValues(slot, ("index", index), ("inChest", inChest));
        }

        static void CreateToasts(Transform canvas)
        {
            var bottom = new Vector2(.5f, 0);
            var lines = Enumerable.Range(0, 4).Select(i =>
                NewText("Thông báo " + (i + 1), canvas, bottom, new Vector2(0, 170 + i * 36), new Vector2(1000, 34), TextAnchor.MiddleCenter)).ToArray();
            var view = canvas.gameObject.AddComponent<ToastView>();
            AssignArray(view, "lines", lines);
        }

        static void CreateDeathScreen(Transform canvas)
        {
            var center = Vector2.one * .5f;
            var shade = NewUI<Image>("Màn hình chết", canvas, center, Vector2.zero, Vector2.zero);
            shade.color = new Color(.05f, .02f, .06f, .72f);
            shade.raycastTarget = true;
            Stretch(shade.rectTransform);

            var title = NewText("Tiêu đề", shade.transform, center, new Vector2(0, 150), new Vector2(900, 90), TextAnchor.MiddleCenter);
            title.text = "Bạn đã chết";
            title.fontSize = TextSize * 3;
            var detail = NewText("Chi tiết", shade.transform, center, new Vector2(0, 20), new Vector2(900, 130), TextAnchor.MiddleCenter);

            NewButton("Chơi lại", shade.transform, center, new Vector2(0, -110), new Vector2(240, 70)).gameObject.AddComponent<RespawnButton>();

            Assign(canvas.gameObject.AddComponent<DeathView>(), ("screen", shade.gameObject), ("detail", detail));
        }

        /// <summary>Màn trắng của bão tuyết, màu nước khi lặn và hơi nóng, nằm dưới mọi thứ khác của giao diện.</summary>
        static void CreateWeather(Transform canvas)
        {
            Image Veil(string name, string picture)
            {
                var veil = NewUI<Image>(name, canvas, Vector2.one * .5f, Vector2.zero, Vector2.zero);
                veil.sprite = LoadSprite("UI/" + picture);
                veil.enabled = false;
                Stretch(veil.rectTransform);
                return veil;
            }
            Assign(canvas.gameObject.AddComponent<WeatherView>(),
                ("stormVeil", Veil("Bão tuyết", "veil_snow")), ("waterVeil", Veil("Dưới nước", "veil_water")), ("snowfall", CreateSnowfall()),
                ("heatVeil", Veil("Hơi nóng", "veil_heat")), ("dust", CreateDust()), ("embers", CreateEmbers()),
                ("leaves", CreateLeaves()), ("fireflies", CreateFireflies()));
        }

        /// <summary>Viền đỏ khi trúng đòn và con số sát thương bay lên.</summary>
        static void CreateHitFeedback(Transform canvas)
        {
            var overlay = NewUI<Image>("Viền đỏ khi trúng đòn", canvas, Vector2.one * .5f, Vector2.zero, Vector2.zero);
            overlay.sprite = LoadSprite("UI/hurt");
            Stretch(overlay.rectTransform);
            Assign(canvas.gameObject.AddComponent<HurtView>(), ("overlay", overlay));

            var numbers = NewGroup("Số sát thương", canvas);
            var number = NewText("Số mẫu", numbers, Vector2.one * .5f, Vector2.zero, new Vector2(120, 40), TextAnchor.MiddleCenter);
            Assign(numbers.gameObject.AddComponent<HitNumbers>(), ("prefab", number));
        }

        static Text NewText(string name, Transform parent, Vector2 corner, Vector2 position, Vector2 size, TextAnchor align)
        {
            var text = NewUI<Text>(name, parent, corner, position, size);
            text.font = AssetDatabase.LoadAssetAtPath<Font>(Art + "/Font/LucDiaMoiPixel.ttf");
            text.fontSize = TextSize;
            text.color = Cream;
            text.alignment = align;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.text = "";
            var outline = text.gameObject.AddComponent<Outline>(); // viền tối để đọc được trên nền cỏ, tán cây
            outline.effectColor = new Color32(43, 27, 33, 255);
            outline.effectDistance = new Vector2(2, -2);
            return text;
        }

        /// <summary>Bản đồ nhỏ ở góc dưới bên phải.</summary>
        static void CreateMiniMap(Transform canvas)
        {
            var frame = NewUI<Image>("Bản đồ nhỏ", canvas, Vector2.right, new Vector2(-24, 24), new Vector2(220, 286));
            Slice(frame, "UI/minimap_frame", 3);

            var window = NewGroup("Khung cắt", frame.transform).gameObject;
            window.AddComponent<RectMask2D>();
            var area = (RectTransform)window.transform;
            area.anchorMin = area.anchorMax = Vector2.one * .5f;
            area.sizeDelta = new Vector2(190, 256);

            var picture = NewUI<RawImage>("Hình bản đồ", area, Vector2.zero, Vector2.zero, new Vector2(512, 512));

            var view = NewUI<Image>("Vùng đang nhìn", picture.transform, Vector2.zero, Vector2.zero, new Vector2(30, 17));
            Slice(view, "UI/minimap_view", 1);
            view.fillCenter = false;
            view.rectTransform.pivot = Vector2.one * .5f;

            var marker = NewUI<Image>("Chấm người chơi", picture.transform, Vector2.zero, Vector2.zero, new Vector2(14, 14));
            marker.sprite = LoadSprite("UI/minimap_player");
            marker.rectTransform.pivot = Vector2.one * .5f;

            var mates = Enumerable.Range(1, PlayerTeam.MaxSize - 1).Select(i =>
            {
                var dot = NewUI<Image>("Chấm đồng đội " + i, picture.transform, Vector2.zero, Vector2.zero, new Vector2(14, 14));
                dot.sprite = LoadSprite("UI/minimap_mate");
                dot.rectTransform.pivot = Vector2.one * .5f;
                dot.gameObject.SetActive(false);
                return dot.rectTransform;
            }).ToArray();
            marker.transform.SetAsLastSibling(); // chấm của mình luôn nằm trên

            var miniMap = frame.gameObject.AddComponent<MiniMap>();
            AssignArray(miniMap, "mateMarkers", mates);
            Assign(miniMap,
                ("window", area), ("picture", picture), ("marker", marker.rectTransform), ("viewFrame", view.rectTransform));
        }

        static T NewUI<T>(string name, Transform parent, Vector2 corner, Vector2 position, Vector2 size) where T : Graphic
        {
            var graphic = new GameObject(name).AddComponent<T>();
            graphic.raycastTarget = false;
            var rect = graphic.rectTransform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = corner;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return graphic;
        }

        static void Slice(Image image, string sprite, float scale)
        {
            image.sprite = LoadSprite(sprite);
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 1f / scale;
        }
    }
}
