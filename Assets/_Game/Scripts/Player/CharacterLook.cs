using UnityEngine;

namespace LucDiaMoi.Player
{
    /// <summary>
    /// Dáng vẻ người chơi tự chọn: màu da, kiểu tóc, màu tóc, màu áo. Mỗi thứ là một số thứ tự.
    /// Chỉ để đẹp, mọi nhân vật mạnh như nhau. Khi gửi qua mạng thì gộp thành một số.
    /// </summary>
    public struct CharacterLook
    {
        public int Skin, Hair, HairColor, Shirt;

        public static readonly string[] HairNames = { "Xù", "Dài", "Đuôi ngựa", "Ngắn", "Búi cao" };

        /// <summary>Kiểu tóc ngắn không ló ra dưới vành mũ.</summary>
        public const int ShortHair = 3;

        const string SaveKey = "DangVe";

        // Mỗi màu có hai sắc: sáng và tối. Màu đầu tiên là màu trong hình gốc.
        public static readonly Color32[][] Skins =
        {
            Pair(0xF0C199, 0xD29574), Pair(0xFFDCBC, 0xECB090), Pair(0xD8A070, 0xB47A50), Pair(0xA8704A, 0x865438), Pair(0x74493A, 0x58342A)
        };
        public static readonly Color32[][] HairColors =
        {
            Pair(0x80504A, 0x5B3A3F), Pair(0x4A4458, 0x2C2834), Pair(0xE8C066, 0xB27C3A), Pair(0xCF6C3C, 0x96402C), Pair(0xCCD2E0, 0x868CA6), Pair(0x5CA4AA, 0x34687A)
        };
        public static readonly Color32[][] Shirts =
        {
            Pair(0x3C5A78, 0x2B4058), Pair(0xA8434A, 0x7C2F3D), Pair(0x4F7D4C, 0x375A3E), Pair(0x6E5092, 0x4E386C), Pair(0x3F7F80, 0x2C5C62), Pair(0xC76A86, 0x9A4A6C)
        };

        static Color32[] Pair(int light, int dark) => new[] { Rgb(light), Rgb(dark) };
        static Color32 Rgb(int hex) => new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);

        public int Pack() => Skin | Hair << 4 | HairColor << 8 | Shirt << 12;

        /// <summary>Số nhận từ máy khác có thể sai, nên luôn đưa về trong khoảng cho phép.</summary>
        public static CharacterLook Unpack(int packed) => new CharacterLook
        {
            Skin = (packed & 15) % Skins.Length,
            Hair = (packed >> 4 & 15) % HairNames.Length,
            HairColor = (packed >> 8 & 15) % HairColors.Length,
            Shirt = (packed >> 12 & 15) % Shirts.Length
        };

        /// <summary>Dáng vẻ đã chọn trên máy này. Lần đầu mở game thì chọn ngẫu nhiên.</summary>
        public static CharacterLook Mine
        {
            get
            {
                if (!PlayerPrefs.HasKey(SaveKey)) Mine = Any();
                return Unpack(PlayerPrefs.GetInt(SaveKey));
            }
            set => PlayerPrefs.SetInt(SaveKey, value.Pack());
        }

        public static CharacterLook Any() => new CharacterLook
        {
            Skin = Random.Range(0, Skins.Length), Hair = Random.Range(0, HairNames.Length),
            HairColor = Random.Range(0, HairColors.Length), Shirt = Random.Range(0, Shirts.Length)
        };
    }
}
