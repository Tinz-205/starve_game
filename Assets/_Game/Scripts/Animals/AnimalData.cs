using System;
using LucDiaMoi.Audio;
using LucDiaMoi.Items;
using LucDiaMoi.World;
using UnityEngine;

namespace LucDiaMoi.Animals
{
    /// <summary>Tính nết quyết định khi nào con thú chạy và khi nào nó đánh.</summary>
    public enum Temperament
    {
        [Tooltip("Thấy người là chạy.")] Timid,
        [Tooltip("Hiền, bị đánh mới đánh lại.")] Defensive,
        [Tooltip("Đi theo đàn, săn người vào ban đêm.")] PackHunter,
        [Tooltip("Đuổi ai lại gần hang, đi xa quá thì quay về.")] Territorial,
        [Tooltip("Nằm chờ dưới nước, táp người ở mép hồ.")] Ambusher,
        [Tooltip("Săn người đang bơi hoặc đi thuyền ở nước sâu.")] SeaHunter,
        [Tooltip("Vùi mình dưới cát, ai lại gần thì trồi lên đánh.")] Burrower
    }

    /// <summary>
    /// Số liệu của một loài thú. Mỗi loài là một file trong _Game/Data/Animals.
    /// Muốn sói yếu hơn hay gà chạy nhanh hơn thì sửa ở đây, không cần sửa code.
    /// </summary>
    [CreateAssetMenu(menuName = "Lục địa mới/Loài thú", fileName = "ThuMoi")]
    public sealed class AnimalData : ScriptableObject
    {
        [Serializable]
        public struct Loot
        {
            public ItemData item;
            [Min(0)] public int min;
            [Min(1)] public int max;
        }

        public string displayName;
        public Temperament temperament;
        [Min(1)] public int health = 20;
        public Loot[] loot;
        [Tooltip("Điểm cho người hạ được.")]
        public int points = 10;
        [Tooltip("Hiện ở màn hình chết, sau chữ \"Bạn chết vì\".")]
        public string killText = "bị thú tấn công";
        [Tooltip("Báo cho người bị nó nhắm tới. Để trống nếu không báo.")]
        public string warning = "";

        [Header("Tiếng kêu")]
        [Tooltip("Kêu khi sắp đánh, hoặc thỉnh thoảng lúc rảnh nếu là thú hiền.")]
        public Sfx voice;
        [Tooltip("Tiếng của cú đánh.")]
        public Sfx attackSound;

        [Header("Di chuyển, tính bằng ô mỗi giây. Người chơi đi 5 ô mỗi giây.")]
        public float walkSpeed = 1.5f;
        public float runSpeed = 5f;
        [Tooltip("Nền thấp nhất và cao nhất mà nó chịu đi.")]
        public Ground lowestGround = Ground.Shallow;
        public Ground highestGround = Ground.Grass;
        [Tooltip("Lúc rảnh, nó loanh quanh trong bán kính này.")]
        public float roamRadius = 9f;

        [Header("Để ý và đuổi, tính bằng ô")]
        [Tooltip("Lại gần chừng này thì nó để ý tới bạn.")]
        public float senseRadius = 6f;
        [Tooltip("Xa hơn chừng này thì nó thôi đuổi. Con giữ lãnh thổ thì tính từ hang của nó.")]
        public float giveUpDistance = 20f;
        [Tooltip("Không dám lại gần lửa trại đang cháy.")]
        public bool fearsFire;

        [Header("Đòn đánh")]
        public int damage;
        [Tooltip("Cách mục tiêu chừng này thì bắt đầu lấy đà.")]
        public float reach = 2f;
        [Tooltip("Thời gian lấy đà, là lúc người chơi kịp né.")]
        public float windupSeconds = .4f;
        public float lungeSpeed = 9f;
        public float lungeSeconds = .25f;
        [Tooltip("Ai ở trong bán kính này lúc nó lao tới thì trúng đòn.")]
        public float hitRadius = 1f;
        public float recoverSeconds = 1.5f;
        [Tooltip("Trúng đòn thì bị độc thêm chừng này giây.")]
        public float poisonSeconds;
        [Tooltip("Trúng đòn thì bị bỏng thêm chừng này giây.")]
        public float burnSeconds;
        [Tooltip("Con to thì không bị khựng lại khi trúng đòn.")]
        public bool heavy;
        [Tooltip("Vùi mình xuống cát được. Đang ở dưới cát thì không ai đánh trúng.")]
        public bool burrows;
        [Tooltip("Trùm: có thanh máu lớn trên màn hình, ngủ ở hang giữa vùng dung nham, ai góp sức đánh cũng được chia đồ.")]
        public bool boss;

        [Header("Nơi sống và số lượng")]
        public Zone zone;
        [Tooltip("Với loài ở biển: cách bờ đất liền ít nhất chừng này ô.")]
        public float offShore;
        [Tooltip("Mỗi đàn có mấy con. Sói thì đếm theo từng đêm, xem Wildlife.")]
        [Min(1)] public int groupSize = 1;
        [Tooltip("Số con, hoặc số đàn nếu mỗi đàn có nhiều con. Với cá sấu là số con mỗi hồ.")]
        public int amount = 10;
        [Tooltip("Bị hạ xong thì bao nhiêu giây sau có con mới.")]
        public float returnSeconds = 180f;
    }
}
