using LucDiaMoi.Network;
using LucDiaMoi.UI;
using UnityEngine;
using UnityEngine.UI;

namespace LucDiaMoi.EditorTools
{
    /// <summary>Phần dựng giao diện liên quan tới phòng chơi: màn hình bắt đầu, bảng Esc, tên người chơi.</summary>
    public static partial class SceneBuilder
    {
        static void CreateLobby(Transform canvas, GameObject playScreen, GameSession session)
        {
            var center = Vector2.one * .5f;
            var screen = NewUI<Image>("Màn hình bắt đầu", canvas, center, Vector2.zero, Vector2.zero);
            screen.color = new Color(.06f, .05f, .1f, .45f);
            screen.raycastTarget = true;
            Stretch(screen.rectTransform);

            var title = NewText("Tên game", screen.transform, center, new Vector2(0, 358), new Vector2(1200, 130), TextAnchor.MiddleCenter);
            title.text = "Lục địa mới";
            title.fontSize = TextSize * 4;

            var panel = NewUI<Image>("Bảng", screen.transform, center, new Vector2(0, 0), new Vector2(1160, 580));
            Slice(panel, "UI/panel", 3);
            var root = panel.transform;

            // Bên trái: tên và tạo phòng.
            var playerName = NewField(root, "Tên của bạn", "Người chơi", new Vector2(30, -20), 500, 16);
            CreateLookPicker(root, new Vector2(30, -128));
            var roomName = NewField(root, "Tên phòng", "Theo tên của bạn", new Vector2(30, -318), 340, 20);
            var maxPlayers = NewField(root, "Tối đa", "4", new Vector2(390, -318), 140, 2);
            maxPlayers.contentType = InputField.ContentType.IntegerNumber;
            maxPlayers.text = "4";
            var host = NewButton("Tạo phòng", root, Vector2.up, new Vector2(30, -446), new Vector2(500, 98)).gameObject.AddComponent<MenuButton>();

            // Bên phải: các phòng thấy trong mạng LAN.
            NewText("Chữ danh sách", root, Vector2.up, new Vector2(590, -26), new Vector2(540, 34), TextAnchor.MiddleLeft).text = "Phòng trong mạng LAN";
            var row = NewUI<Image>("Phòng", root, Vector2.up, new Vector2(590, -64), new Vector2(540, 68));
            Slice(row, "UI/button", 3);
            row.raycastTarget = true;
            var rowTitle = NewText("Tên", row.transform, Vector2.up, new Vector2(16, -2), new Vector2(510, 32), TextAnchor.MiddleLeft);
            var rowDetail = NewText("Chi tiết", row.transform, Vector2.up, new Vector2(16, -32), new Vector2(510, 32), TextAnchor.MiddleLeft);
            var roomRow = row.gameObject.AddComponent<RoomRow>();
            Assign(roomRow, ("title", rowTitle), ("detail", rowDetail));
            var empty = NewText("Đang tìm", root, Vector2.up, new Vector2(590, -210), new Vector2(540, 34), TextAnchor.MiddleCenter);

            var address = NewField(root, "Không thấy phòng? Nhập địa chỉ IP", "192.168.1.5", new Vector2(590, -446), 380, 15);
            var join = NewButton("Vào", root, Vector2.up, new Vector2(990, -484), new Vector2(140, 60)).gameObject.AddComponent<MenuButton>();

            var notice = NewText("Lời nhắn", screen.transform, center, new Vector2(0, -312), new Vector2(1400, 40), TextAnchor.MiddleCenter);
            var quit = NewButton("Thoát game", screen.transform, Vector2.right, new Vector2(-16, 16), new Vector2(240, 56)).gameObject.AddComponent<MenuButton>();

            CreateVolume(screen.transform, Vector2.zero, new Vector2(16, 16), true);

            Assign(canvas.gameObject.AddComponent<LobbyMenu>(),
                ("session", session), ("finder", session.GetComponent<RoomFinder>()),
                ("menuScreen", screen.gameObject), ("playScreen", playScreen),
                ("playerName", playerName), ("roomName", roomName), ("maxPlayers", maxPlayers), ("address", address),
                ("hostButton", host), ("joinButton", join), ("quitButton", quit),
                ("rowPrefab", roomRow), ("empty", empty), ("notice", notice));
        }

        /// <summary>Hình xem trước ở bên trái, bốn dòng lựa chọn ở bên phải.</summary>
        static void CreateLookPicker(Transform root, Vector2 position)
        {
            var frame = NewUI<Image>("Xem trước", root, Vector2.up, position, new Vector2(150, 176));
            Slice(frame, "UI/slot", 3);
            var preview = NewUI<Image>("Nhân vật", frame.transform, Vector2.one * .5f, new Vector2(0, 2), new Vector2(96, 144));

            var labels = new[] { "Màu da", "Kiểu tóc", "Màu tóc", "Màu áo" };
            var previous = new MenuButton[labels.Length];
            var next = new MenuButton[labels.Length];
            var swatches = new Image[labels.Length];
            Text hairName = null;
            for (int i = 0; i < labels.Length; i++)
            {
                var spot = position + new Vector2(168, -i * 45);
                NewText("Chữ " + labels[i], root, Vector2.up, spot + new Vector2(0, -4), new Vector2(110, 34), TextAnchor.MiddleLeft).text = labels[i];
                previous[i] = NewButton("<", root, Vector2.up, spot + new Vector2(112, 0), new Vector2(42, 42)).gameObject.AddComponent<MenuButton>();
                next[i] = NewButton(">", root, Vector2.up, spot + new Vector2(290, 0), new Vector2(42, 42)).gameObject.AddComponent<MenuButton>();
                swatches[i] = NewUI<Image>("Ô màu", root, Vector2.up, spot + new Vector2(162, -9), new Vector2(120, 24));
                swatches[i].sprite = LoadSprite("UI/white");
                if (i == 1) hairName = NewText("Tên kiểu tóc", root, Vector2.up, spot + new Vector2(156, -4), new Vector2(132, 34), TextAnchor.MiddleCenter);
            }
            var picker = frame.gameObject.AddComponent<LookPicker>();
            Assign(picker, ("preview", preview), ("outfit", Everyday()), ("painter", Painter()), ("hairName", hairName));
            AssignArray(picker, "previous", previous);
            AssignArray(picker, "next", next);
            AssignArray(picker, "swatches", swatches);
        }

        /// <summary>Hai thanh kéo âm lượng: nằm cạnh nhau ở màn hình bắt đầu, chồng lên nhau ở bảng Esc.</summary>
        static void CreateVolume(Transform parent, Vector2 corner, Vector2 position, bool inRow)
        {
            var box = NewUI<Image>("Âm lượng", parent, corner, position, inRow ? new Vector2(640, 56) : new Vector2(400, 84));
            if (inRow) Slice(box, "UI/panel", 3);
            else box.enabled = false;
            Slider Row(string label, Vector2 spot, float wide)
            {
                NewText("Chữ " + label, box.transform, Vector2.up, spot, new Vector2(wide, 34), TextAnchor.MiddleLeft).text = label;
                return NewSlider(box.transform, spot + new Vector2(wide, -5), 400 - wide - (inRow ? 176 : 0));
            }
            var music = Row("Nhạc", new Vector2(inRow ? 18 : 0, inRow ? -11 : 0), inRow ? 72 : 130);
            var effects = Row("Tiếng động", new Vector2(inRow ? 270 : 0, inRow ? -11 : -44), inRow ? 136 : 130);
            if (inRow) ((RectTransform)effects.transform).sizeDelta = new Vector2(196, 24);
            Assign(box.gameObject.AddComponent<VolumeView>(), ("music", music), ("effects", effects));
        }

        static Slider NewSlider(Transform parent, Vector2 position, float width)
        {
            var back = NewUI<Image>("Thanh kéo", parent, Vector2.up, position, new Vector2(width, 24));
            Slice(back, "UI/bar", 3);
            back.raycastTarget = true;
            var fillArea = (RectTransform)NewGroup("Khung phần đã chọn", back.transform);
            fillArea.offsetMin = new Vector2(6, 6);
            fillArea.offsetMax = new Vector2(-6, -6);
            var fill = NewUI<Image>("Phần đã chọn", fillArea, Vector2.zero, Vector2.zero, Vector2.zero);
            fill.sprite = LoadSprite("UI/bar_fill");
            fill.color = new Color32(230, 158, 62, 255);
            var handleArea = (RectTransform)NewGroup("Khung tay nắm", back.transform);
            handleArea.offsetMin = new Vector2(10, 0);
            handleArea.offsetMax = new Vector2(-10, 0);
            var handle = NewUI<Image>("Tay nắm", handleArea, Vector2.one * .5f, Vector2.zero, new Vector2(20, 10));
            Slice(handle, "UI/button", 3);
            handle.raycastTarget = true;

            var slider = back.gameObject.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.navigation = new Navigation { mode = Navigation.Mode.None };
            return slider;
        }

        static void CreatePauseMenu(Transform canvas, GameSession session)
        {
            var center = Vector2.one * .5f;
            var panel = NewUI<Image>("Bảng Esc", canvas, center, Vector2.zero, new Vector2(1100, 540));
            Slice(panel, "UI/panel", 3);
            panel.raycastTarget = true;
            var root = panel.transform;

            // Bên trái: mọi phím của game.
            NewText("Chữ các phím", root, Vector2.up, new Vector2(34, -24), new Vector2(500, 34), TextAnchor.MiddleLeft).text = "Các phím";
            var keys = new[]
            {
                ("W A S D", "đi lại"), ("Chuột trái", "đánh, chặt, đào, hái"), ("Chuột phải", "ăn, uống, mặc, đặt đồ"),
                ("1 đến 8", "chọn ô đồ, hoặc lăn chuột"), ("Tab", "túi đồ và chế đồ"), ("E", "nhặt, cửa, rương, thuyền"), ("Q", "bỏ món đang cầm, Shift + Q bỏ hết"),
                ("F", "mời người đứng gần vào tổ đội"), ("Phím cách", "lặn xuống, ngoi lên"), ("M", "bản đồ lớn"),
                ("Enter", "trò chuyện với cả phòng"), ("F3", "xem game chạy nhanh hay chậm")
            };
            for (int i = 0; i < keys.Length; i++)
            {
                var key = NewText("Phím " + (i + 1), root, Vector2.up, new Vector2(34, -72 - i * 36), new Vector2(150, 34), TextAnchor.MiddleLeft);
                key.text = keys[i].Item1;
                key.color = new Color32(242, 200, 121, 255);
                NewText("Việc " + (i + 1), root, Vector2.up, new Vector2(184, -72 - i * 36), new Vector2(400, 34), TextAnchor.MiddleLeft).text = keys[i].Item2;
            }

            // Bên phải: phòng đang chơi, âm lượng và các nút.
            const float right = 650, wide = 400;
            var title = NewText("Tên phòng", root, Vector2.up, new Vector2(right, -24), new Vector2(wide, 34), TextAnchor.MiddleCenter);
            var detail = NewText("Chi tiết", root, Vector2.up, new Vector2(right, -66), new Vector2(wide, 100), TextAnchor.UpperCenter);
            detail.horizontalOverflow = HorizontalWrapMode.Wrap;
            CreateVolume(root, Vector2.up, new Vector2(right, -206), false);
            var resume = NewButton("Chơi tiếp", root, Vector2.up, new Vector2(right + 40, -306), new Vector2(320, 62)).gameObject.AddComponent<MenuButton>();
            var leaveTeam = NewButton("Rời tổ đội", root, Vector2.up, new Vector2(right + 40, -378), new Vector2(320, 62)).gameObject.AddComponent<MenuButton>();
            var leave = NewButton("Rời phòng", root, Vector2.up, new Vector2(right + 40, -450), new Vector2(320, 62)).gameObject.AddComponent<MenuButton>();
            Assign(canvas.gameObject.AddComponent<PauseMenu>(),
                ("session", session), ("panel", panel.gameObject), ("title", title), ("detail", detail),
                ("resumeButton", resume), ("leaveTeamButton", leaveTeam), ("leaveButton", leave));
        }

        static void CreateNameTags(Transform canvas)
        {
            var group = NewGroup("Tên người chơi", canvas);
            var label = NewText("Tên", group, Vector2.one * .5f, Vector2.zero, new Vector2(300, 34), TextAnchor.MiddleCenter);
            Assign(group.gameObject.AddComponent<NameTags>(), ("tagPrefab", label));
        }

        static Image NewButton(string label, Transform parent, Vector2 corner, Vector2 position, Vector2 size)
        {
            var button = NewUI<Image>("Nút " + label, parent, corner, position, size);
            Slice(button, "UI/button", 3);
            button.raycastTarget = true;
            NewText("Chữ", button.transform, Vector2.one * .5f, Vector2.zero, size, TextAnchor.MiddleCenter).text = label;
            return button;
        }

        /// <summary>Một dòng chữ và ô nhập ngay bên dưới.</summary>
        static InputField NewField(Transform parent, string label, string hint, Vector2 position, float width, int limit)
        {
            NewText("Chữ " + label, parent, Vector2.up, position, new Vector2(width, 34), TextAnchor.MiddleLeft).text = label;

            var back = NewUI<Image>("Ô " + label, parent, Vector2.up, position + new Vector2(0, -38), new Vector2(width, 60));
            Slice(back, "UI/slot", 3);
            back.raycastTarget = true;
            return FieldIn(back, hint, limit);
        }

        /// <summary>Biến một khung có sẵn thành ô nhập chữ.</summary>
        static InputField FieldIn(Image back, string hint, int limit)
        {
            float width = back.rectTransform.sizeDelta.x;
            var text = NewText("Chữ đã nhập", back.transform, new Vector2(0, .5f), new Vector2(16, 0), new Vector2(width - 32, 36), TextAnchor.MiddleLeft);
            text.supportRichText = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            var placeholder = NewText("Gợi ý", back.transform, new Vector2(0, .5f), new Vector2(16, 0), new Vector2(width - 32, 36), TextAnchor.MiddleLeft);
            placeholder.text = hint;
            placeholder.color = new Color(1f, .95f, .84f, .45f);

            var field = back.gameObject.AddComponent<InputField>();
            field.textComponent = text;
            field.placeholder = placeholder;
            field.targetGraphic = back;
            field.characterLimit = limit;
            field.customCaretColor = true;
            field.caretColor = Cream;
            field.caretWidth = 2;
            field.navigation = new Navigation { mode = Navigation.Mode.None };
            return field;
        }
    }
}
