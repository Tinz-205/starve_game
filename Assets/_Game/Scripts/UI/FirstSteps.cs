using LucDiaMoi.Audio;
using LucDiaMoi.Items;
using LucDiaMoi.Player;
using LucDiaMoi.World;
using UnityEngine;
using UnityEngine.UI;

namespace LucDiaMoi.UI
{
    /// <summary>
    /// Chỉ việc cho người mới, mỗi lúc một bước: đi, nhặt đồ, chế rìu, chặt cây, nhóm lửa, uống nước.
    /// Làm xong bước nào thì sang bước sau. Xong hết thì không hiện lại trên máy này nữa.
    /// </summary>
    public sealed class FirstSteps : MonoBehaviour
    {
        const string DoneKey = "XongHuongDan";

        enum Step { Walk, Gather, CraftAxe, Chop, Campfire, Drink, Farewell }

        [SerializeField] GameObject panel;
        [SerializeField] Text line;
        [SerializeField] RecipeData axe;
        [SerializeField] RecipeData campfire;
        [Tooltip("Lâu hơn chừng này giây thì thôi, vì người chơi đã tự xoay xở được.")]
        [SerializeField] float giveUpSeconds = 720f;

        Step step;
        Vector2 start;
        float startedAt, leaveAt, lastWater, nextLook;

        void OnEnable()
        {
            bool done = PlayerPrefs.GetInt(DoneKey) == 1;
            panel.SetActive(!done);
            enabled = !done;
            step = Step.Walk;
            startedAt = Time.time;
            start = GamePlayer.Local.transform.position;
            lastWater = PlayerStats.Max;
            leaveAt = 0;
        }

        void Update()
        {
            var player = GamePlayer.Local;
            if (player == null || Time.time < nextLook) return;
            nextLook = Time.time + .2f;
            if (Time.time > startedAt + giveUpSeconds)
            {
                Finish();
                return;
            }
            while (IsDone(player))
            {
                step++;
                GameAudio.Play(Sfx.Good);
            }
            lastWater = player.Stats.Water;
            line.text = Describe(player.Inventory.Bag);
            if (step != Step.Farewell) return;
            if (leaveAt == 0) leaveAt = Time.time + 12f;
            else if (Time.time > leaveAt) Finish();
        }

        bool IsDone(GamePlayer player)
        {
            var bag = player.Inventory.Bag;
            bool hasAxe = bag.CountOf(axe.result) > 0;
            bool fireNear = Campfire.BurningNear(player.transform.position, 6f) != null;
            switch (step)
            {
                case Step.Walk: return Vector2.Distance(start, player.transform.position) > 4f;
                case Step.Gather: return hasAxe || bag.CanCraft(axe);
                case Step.CraftAxe: return hasAxe;
                case Step.Chop: return fireNear || bag.CanCraft(campfire) || bag.CountOf(campfire.result) > 0;
                case Step.Campfire: return fireNear;
                case Step.Drink: return player.Stats.Water > lastWater + 5f;
                default: return false;
            }
        }

        string Describe(Inventory bag) => step switch
        {
            Step.Walk => "Đi lại bằng các phím W A S D",
            Step.Gather => "Giữ chuột trái vào cành khô, sỏi và bụi cỏ để nhặt: " + Need(axe, bag),
            Step.CraftAxe => "Bấm Tab, rồi bấm vào Rìu đá để chế",
            Step.Chop => "Bấm số để cầm rìu, giữ chuột trái vào cây. Đủ để nhóm lửa: " + Need(campfire, bag),
            Step.Campfire => "Chế Lửa trại, cầm lên rồi bấm chuột phải để đặt xuống đất",
            Step.Drink => "Khát thì ra hồ nước trên bản đồ, bấm chuột phải xuống nước để uống",
            _ => "Tối đến thì ở cạnh lửa. Bấm Esc để xem mọi phím. Chúc bạn sống sót!"
        };

        static string Need(RecipeData recipe, Inventory bag)
        {
            string text = "";
            foreach (var need in recipe.ingredients)
                text += (text.Length > 0 ? ", " : "") + $"{Mathf.Min(bag.CountOf(need.item), need.count)}/{need.count} {need.item.displayName.ToLower()}";
            return text;
        }

        void Finish()
        {
            PlayerPrefs.SetInt(DoneKey, 1);
            panel.SetActive(false);
            enabled = false;
        }
    }
}
