using LucDiaMoi.Audio;
using LucDiaMoi.Items;
using LucDiaMoi.Player;
using LucDiaMoi.World;
using UnityEngine;
using UnityEngine.UI;

namespace LucDiaMoi.UI
{
    /// <summary>Thanh chỉ số, đồng hồ ngày đêm, điểm, gợi ý cho món đang cầm và bảng túi đồ (Tab).</summary>
    public sealed class Hud : MonoBehaviour
    {
        [Header("Thanh chỉ số")]
        [SerializeField] StatBar health;
        [SerializeField] StatBar food;
        [SerializeField] StatBar water;
        [SerializeField] StatBar warmth;
        [Tooltip("Chỉ hiện khi đang lặn hoặc chưa lấy lại đủ hơi.")]
        [SerializeField] StatBar breath;
        [SerializeField] GameObject breathPanel;

        [Header("Đồng hồ")]
        [SerializeField] Image clockIcon;
        [SerializeField] Sprite sun;
        [SerializeField] Sprite moon;
        [SerializeField] Text clockTitle;
        [SerializeField] Text clockDetail;

        [Header("Khác")]
        [SerializeField] Text hint;
        [SerializeField] GameObject bagPanel;

        PlayerStats stats;
        PlayerInventory inventory;
        PlayerActions actions;
        string itemHint = "";
        float nextCoolCheck;
        bool cooling;

        void Start() => bagPanel.SetActive(false);

        void OnEnable()
        {
            stats = GamePlayer.Local.Stats;
            inventory = GamePlayer.Local.Inventory;
            inventory.SelectionChanged += ShowHint;
            inventory.Bag.Changed += ShowHint;
            actions = GamePlayer.Local.Actions;
            actions.WantsCrafting += ToggleBag;
            ShowHint();
        }

        void ToggleBag()
        {
            GameAudio.Play(Sfx.Click);
            bagPanel.SetActive(!bagPanel.activeSelf);
        }

        void OnDisable()
        {
            actions.WantsCrafting -= ToggleBag;
            inventory.SelectionChanged -= ShowHint;
            inventory.Bag.Changed -= ShowHint;
        }

        void Update()
        {
            if (GamePlayer.Local == null) return; // vừa rời phòng, giao diện sẽ tắt ngay sau đó
            if (GameKeys.Board != null && GameKeys.Board.tabKey.wasPressedThisFrame) ToggleBag();
            string nearby = actions.Prompt;
            hint.text = nearby.Length > 0 ? nearby : Cooling() ? "Đang ở chỗ mát, Nhiệt giảm dần" : itemHint;

            health.Show(stats.Health, stats.Health < 20);
            food.Show(stats.Food, stats.Food < 20);
            water.Show(stats.Water, stats.Water < 20);
            warmth.Show(stats.Warmth, stats.Warmth < 20 || stats.Warmth > 80);
            bool outOfBreath = stats.Breath < PlayerStats.Max;
            if (breathPanel.activeSelf != outOfBreath) breathPanel.SetActive(outOfBreath);
            if (outOfBreath) breath.Show(stats.Breath, stats.Breath < 30);
            ShowClock();
        }

        /// <summary>Đang nóng mà đứng đúng chỗ mát thì báo cho người chơi biết là chỗ này có tác dụng.</summary>
        bool Cooling()
        {
            if (Time.time >= nextCoolCheck)
            {
                nextCoolCheck = Time.time + .3f;
                Vector2 spot = GamePlayer.Local.transform.position;
                var zone = ForestBuilder.Current.ZoneAt(spot);
                cooling = stats.Warmth > 52 && (zone == Zone.Lava || (zone == Zone.Desert && !DayNight.Current.IsNight))
                    && (ForestBuilder.Current.GroundAt(spot) <= Ground.Shallow || Shade.At(spot));
            }
            return cooling;
        }

        void ShowClock()
        {
            var time = DayNight.Current;
            clockIcon.sprite = time.IsNight ? moon : sun;
            string phase = time.Phase switch { DayPhase.Day => "Ban ngày", DayPhase.Dusk => "Hoàng hôn", _ => "Ban đêm" };
            clockTitle.text = $"Ngày {time.Day} · {phase}";
            int seconds = Mathf.CeilToInt(time.SecondsLeft);
            clockDetail.text = $"còn {seconds / 60}:{seconds % 60:00}   {inventory.Score} điểm";
        }

        void ShowHint()
        {
            var item = inventory.Held;
            itemHint = item == null ? "" : item.displayName + Use(item);
        }

        static string Use(ItemData item)
        {
            if (item.cooked != null) return " · chuột phải vào lửa để nướng";
            switch (item.kind)
            {
                case ItemKind.Material when item.fuelSeconds >= 60: return $" · chuột phải vào lửa để cháy thêm {item.fuelSeconds / 60:0} phút";
                case ItemKind.Material when item.refilled != null: return " · chuột phải vào nước để đổ đầy";
                case ItemKind.Food when item.food == 0 && item.water > 0: return " · chuột phải để uống";
                case ItemKind.Food: return " · chuột phải để ăn";
                case ItemKind.Placeable when item.onWater: return " · chuột phải vào nước để thả xuống";
                case ItemKind.Placeable: return " · chuột phải để đặt";
                case ItemKind.Medicine: return " · chuột phải để băng bó";
                case ItemKind.Wearable when item.extraSlots > 0: return " · chuột phải để đeo";
                case ItemKind.Wearable: return " · chuột phải để mặc";
                case ItemKind.Tool when item.tool != ToolType.None: return " · giữ chuột trái để " + (item.tool == ToolType.Axe ? "chặt cây, chuột phải để tháo công trình" : "đào đá");
                case ItemKind.Tool when item.damage >= 10: return $" · chuột trái để đánh, {item.damage} sát thương" + (item.slowSeconds > 0 ? ", làm chậm" : "");
                default: return "";
            }
        }
    }
}
