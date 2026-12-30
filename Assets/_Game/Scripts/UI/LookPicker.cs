using LucDiaMoi.Items;
using LucDiaMoi.Player;
using UnityEngine;
using UnityEngine.UI;

namespace LucDiaMoi.UI
{
    /// <summary>Phần tạo nhân vật ở màn hình bắt đầu: xem trước và đổi màu da, kiểu tóc, màu tóc, màu áo.</summary>
    public sealed class LookPicker : MonoBehaviour
    {
        [SerializeField] Image preview;
        [SerializeField] OutfitData outfit;
        [SerializeField] LookPainter painter;
        [Header("Bốn dòng: màu da, kiểu tóc, màu tóc, màu áo")]
        [SerializeField] MenuButton[] previous;
        [SerializeField] MenuButton[] next;
        [Tooltip("Ô màu. Dòng kiểu tóc thì hiện tên thay cho màu.")]
        [SerializeField] Image[] swatches;
        [SerializeField] Text hairName;

        CharacterLook look;

        void Awake()
        {
            look = CharacterLook.Mine;
            for (int i = 0; i < previous.Length; i++)
            {
                int row = i;
                previous[i].Clicked += () => Change(row, -1);
                next[i].Clicked += () => Change(row, 1);
            }
            ShowChoices();
        }

        void Change(int row, int step)
        {
            switch (row)
            {
                case 0: look.Skin = Turn(look.Skin, step, CharacterLook.Skins.Length); break;
                case 1: look.Hair = Turn(look.Hair, step, CharacterLook.HairNames.Length); break;
                case 2: look.HairColor = Turn(look.HairColor, step, CharacterLook.HairColors.Length); break;
                default: look.Shirt = Turn(look.Shirt, step, CharacterLook.Shirts.Length); break;
            }
            CharacterLook.Mine = look;
            ShowChoices();
        }

        static int Turn(int value, int step, int count) => (value + step + count) % count;

        void ShowChoices()
        {
            hairName.text = CharacterLook.HairNames[look.Hair];
            swatches[0].color = CharacterLook.Skins[look.Skin][0];
            swatches[1].color = Color.clear;
            swatches[2].color = CharacterLook.HairColors[look.HairColor][0];
            swatches[3].color = CharacterLook.Shirts[look.Shirt][0];
        }

        /// <summary>Nhân vật bước tại chỗ, cứ hai giây lại quay một phía để thấy đủ kiểu tóc.</summary>
        void Update()
        {
            int side = (int)(Time.unscaledTime / 2f) % 3;
            var facing = side switch { 0 => Facing.Down, 1 => Facing.Side, _ => Facing.Up };
            var frames = side switch { 0 => outfit.walkDown, 1 => outfit.walkSide, _ => outfit.walkUp };
            var still = side switch { 0 => outfit.idleDown, 1 => outfit.idleSide, _ => outfit.idleUp };
            preview.sprite = painter.Paint(frames[(int)(Time.unscaledTime * 6f) % frames.Length], still[0], facing, outfit, look);
        }
    }
}
