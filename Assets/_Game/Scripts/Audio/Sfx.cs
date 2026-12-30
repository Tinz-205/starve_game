namespace LucDiaMoi.Audio
{
    /// <summary>
    /// Tên của mọi tiếng động. Tiếng nào phát file nào thì xem trong _Game/Data/TiengDong.
    /// Thêm tiếng mới thì viết vào cuối danh sách, vì các file dữ liệu nhớ bằng số thứ tự.
    /// </summary>
    public enum Sfx : byte
    {
        None,
        // Tay chân của nhân vật
        Swing, Slash, Chop, TreeFall, Mine, RockBreak, Pick, Hit, Hurt, Die,
        // Đồ và công trình
        Eat, Drink, Pickup, Craft, Equip, Place, BuildHit, BuildBreak, DoorOpen, DoorClose, ChestOpen, ChestClose, Cook, Fuel,
        // Giao diện
        Click, Fail, Good, Danger, Chat,
        // Bước chân và nước
        StepGrass, StepSand, StepSnow, StepStone, Splash, Plunge, Paddle,
        // Thú
        Chicken, Boar, Wolf, Bite, Howl, Bear, Deer, Croc, Crab, Rustle, Scorpion, Hiss, Shark, Monster, AnimalDie,
        // Trùm
        Giant, Slam, RockLand, Flame
    }
}
