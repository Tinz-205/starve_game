using System;
using System.Collections.Generic;

namespace LucDiaMoi.World
{
    /// <summary>
    /// Loại nền của một ô. Từ nước sâu tới tuyết dày thì số càng lớn càng "cao" so với mặt nước.
    /// Ba loại sau cùng chỉ có ở bờ bên phải: cồn cát, đất tro, và dung nham đang chảy.
    /// </summary>
    public enum Ground : byte { Deep = 0, Shallow = 1, Sand = 2, Grass = 3, Snow = 4, DeepSnow = 5, Dune = 6, Ash = 7, Lava = 8 }

    /// <summary>Vùng đất. Vùng quyết định trời lạnh cỡ nào và loài thú nào sống ở đó.</summary>
    public enum Zone : byte { Forest, Snow, Sea, Desert, Lava }

    public enum PropKind : byte
    {
        TreeRound, TreeAmber, TreeTall, Bush, BerryBush, RockBig, RockSmall, Pebbles, Branch, Mushroom, Fern, IronRock, Clay,
        SnowPine, SnowTree, SnowRock, GoldRock, IceRock, Palm, Treasure, Clam, Kelp, Coral,
        Cactus, DesertRock, DryBush, Bones, AzureRock, BasaltRock, CharTree, FireRock, Vent, LavaGlow
    }

    /// <summary>Một vật đặt trên bản đồ, tính theo ô.</summary>
    public readonly struct PropSpot
    {
        public readonly PropKind Kind;
        public readonly int X, Y;
        /// <summary>Số ngẫu nhiên riêng của ô, dùng để chọn hình hoặc lật hình.</summary>
        public readonly uint Roll;

        public PropSpot(PropKind kind, int x, int y, uint roll) { Kind = kind; X = x; Y = y; Roll = roll; }
    }

    /// <summary>
    /// Dữ liệu của cả bản đồ, sinh ra từ một mã số (seed): rừng ở dưới bên trái, tuyết ngay trên rừng, biển ở giữa.
    /// Bờ bên kia của biển là sa mạc ở dưới và dung nham ở trên, cách nhau một eo biển.
    /// Lớp này không đụng tới Unity: cùng một seed luôn cho cùng một bản đồ.
    /// Nhờ vậy khi chơi LAN, máy chủ chỉ cần gửi seed thay vì gửi hàng nghìn cái cây.
    /// </summary>
    public sealed class ForestMap
    {
        public const int BorderMargin = 30;   // điểm xuất hiện cách mép vùng ít nhất 30 ô
        public const int SpawnSpacing = 20;   // và cách nhau ít nhất 20 ô
        public const int SpawnSupplyRadius = 25; // trong tầm này phải có quả mọng, đá vụn và cành cây
        public const int SpawnWaterRadius = 30;  // hồ ít nên nước có thể xa hơn một chút, khoảng 6 giây đi bộ

        public const int LandWidth = 190;     // rừng và tuyết rộng chừng này ô, tính cả bờ cát
        public const int ForestHeight = 256;  // từ đây trở lên là vùng tuyết
        public const int BlendHeight = 10;    // ranh giới rừng và tuyết pha trộn trong chừng này ô

        public const int SeaMiddle = 262;     // bên trái cột này tính theo bờ trái, bên phải tính theo bờ phải
        public const int FarShore = 350;      // bờ phải bắt đầu quanh cột này
        public const int DesertHeight = 200;  // sa mạc cao tới đây
        public const int LavaBottom = 312;    // từ đây trở lên là vùng dung nham
        public const float LairRadius = 13f;  // khoảng đất trống nơi trùm ngủ

        const int LakeCount = 4;
        const int IslandCount = 10;
        const int IslandEast = 330;           // mười đảo giữa biển nằm trước cột này

        public readonly int Width, Height, Seed;
        public readonly List<PropSpot> Props = new List<PropSpot>();
        public readonly List<(int x, int y)> SpawnPoints = new List<(int x, int y)>();
        public IReadOnlyList<(float x, float y, float radius)> Lakes { get; private set; }
        public IReadOnlyList<(float x, float y, float radius)> Islands { get; private set; }

        /// <summary>Giữa hang của Khổng lồ nham thạch.</summary>
        public (float x, float y) Lair => (452.5f, 448.5f);

        readonly Ground[] ground;
        readonly float[] coast;     // bờ biển nằm ở cột nào, theo từng hàng
        readonly float[] snowLine;  // tuyết bắt đầu từ hàng nào, theo từng cột
        readonly float[] farShore;  // bờ phải nằm ở cột nào, theo từng hàng
        readonly float[] strait;    // mép trên của sa mạc hoặc mép dưới của dung nham lệch bao nhiêu, theo từng cột
        readonly bool[] occupied;

        public ForestMap(int width, int height, int seed)
        {
            Width = width; Height = height; Seed = seed;
            ground = new Ground[width * height];
            occupied = new bool[width * height];
            coast = new float[height];
            snowLine = new float[width];
            farShore = new float[height];
            strait = new float[width];

            BuildGround();
            FindSpawnPoints();
            ScatterProps();
            SupplySpawnPoints();
            PlaceIron();
            PlaceClay();
            PlaceGold();
            PlaceIce();
            ScatterOnFarShore();
            PlaceCrystals(PropKind.AzureRock, Ground.Dune, 131, .0016f);
            PlaceCrystals(PropKind.FireRock, Ground.Ash, 135, .0022f);
            FurnishIslands();
            FurnishSeabed();
            LightUpLava();
        }

        public bool Inside(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;

        /// <summary>Nền tại một ô. Ngoài bản đồ thì lấy ô sát mép, để hình ở mép không bị hở.</summary>
        public Ground At(int x, int y)
        {
            x = Math.Clamp(x, 0, Width - 1);
            y = Math.Clamp(y, 0, Height - 1);
            return ground[y * Width + x];
        }

        /// <summary>Ô này thuộc vùng nào. Đảo nhỏ và nước ngoài khơi đều tính là biển.</summary>
        public Zone ZoneAt(int x, int y)
        {
            if (OffShore(x, y) > 4f) return Zone.Sea;
            if (x > SeaMiddle) return y < Height / 2 ? Zone.Desert : Zone.Lava;
            return y >= snowLine[Math.Clamp(x, 0, Width - 1)] ? Zone.Snow : Zone.Forest;
        }

        /// <summary>Cách bờ đất liền gần nhất bao nhiêu ô về phía biển. Số âm là đang ở trong đất liền.</summary>
        public float OffShore(int x, int y)
        {
            y = Math.Clamp(y, 0, Height - 1);
            return x <= SeaMiddle ? x - coast[y] : -FarLand(Math.Min(x, Width - 1), y);
        }

        /// <summary>Bờ phải: còn bao nhiêu ô nữa thì tới mép nước. Góc nhìn ra eo biển được bo tròn.</summary>
        float FarLand(int x, int y)
        {
            const float round = 26f;
            float fromSea = x - farShore[y];
            float fromStrait = y < Height / 2 ? DesertHeight + strait[x] - y : y - LavaBottom - strait[x];
            if (fromSea >= round || fromStrait >= round) return Math.Min(fromSea, fromStrait);
            float a = round - fromSea, b = round - fromStrait;
            return round - (float)Math.Sqrt(a * a + b * b);
        }

        // ---------------------------------------------------------------- nền

        void BuildGround()
        {
            var lakes = PlaceLakes();
            Lakes = lakes;
            var islands = PlaceIslands();
            Islands = islands;

            // Bờ biển phía đông và ranh giới tuyết: đường cong mềm cộng thêm nhiễu.
            for (int y = 0; y < Height; y++)
                coast[y] = LandWidth - 15 + 7f * (Noise(0, y / 31f, 1) - .5f) * 2f + 2.5f * (Noise(9, y / 7f, 2) - .5f) * 2f;
            for (int x = 0; x < Width; x++)
                snowLine[x] = ForestHeight + 7f * (Noise(x / 27f, 3, 5) - .5f) * 2f;
            for (int y = 0; y < Height; y++)
                farShore[y] = FarShore + 9f * (Noise(0, y / 29f, 61) - .5f) * 2f + 3f * (Noise(9, y / 7f, 62) - .5f) * 2f;
            for (int x = 0; x < Width; x++)
                strait[x] = 8f * (Noise(x / 25f, 3, 63) - .5f) * 2f + 3f * (Noise(x / 7f, 9, 64) - .5f) * 2f;

            for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                float level = -OffShore(x, y); // còn bao nhiêu ô nữa thì tới mép nước
                float fromLake = 99f;

                foreach (var lake in lakes)
                {
                    float dx = x + .5f - lake.x, dy = (y + .5f - lake.y) * 1.25f;
                    float reach = lake.radius + 8f;
                    if (Math.Abs(dx) > reach || Math.Abs(dy) > reach) continue;
                    // Nhiễu lớn tạo vịnh và mũi đất, nhiễu nhỏ làm bờ bớt phẳng.
                    float wobble = (Noise(x / 11f, y / 11f, 4) - .5f) * 9f + (Noise(x / 4.5f, y / 4.5f, 3) - .5f) * 2.6f;
                    fromLake = Math.Min(fromLake, (float)Math.Sqrt(dx * dx + dy * dy) - lake.radius + wobble);
                }
                level = Math.Min(level, fromLake);

                if (level < (x > SeaMiddle ? -8f : -20f)) level = Math.Max(level, SeaLevel(x, y, islands));

                ground[y * Width + x] = level > 0 ? Land(x, y, level, fromLake)
                                      : level > -1.7f ? Ground.Sand
                                      : level > -3.6f ? Ground.Shallow
                                      : Ground.Deep;
            }
        }

        /// <summary>Ngoài khơi: đảo nhỏ và những bãi san hô nông.</summary>
        float SeaLevel(int x, int y, List<(float x, float y, float radius)> islands)
        {
            float level = Noise(x / 13f, y / 13f, 51) > .83f ? -2.5f : -9f;
            foreach (var island in islands)
            {
                float dx = x + .5f - island.x, dy = (y + .5f - island.y) * 1.2f;
                if (Math.Abs(dx) > island.radius + 9f || Math.Abs(dy) > island.radius + 9f) continue;
                float wobble = (Noise(x / 6f, y / 6f, 52) - .5f) * 5f;
                level = Math.Max(level, island.radius - (float)Math.Sqrt(dx * dx + dy * dy) + wobble);
            }
            return level;
        }

        /// <summary>Đất liền là cỏ hay tuyết. Quanh ranh giới, từng mảng cỏ và tuyết xen nhau, càng lên cao càng nhiều tuyết.</summary>
        Ground Land(int x, int y, float level, float fromLake)
        {
            if (OffShore(x, y) > 4f) return Ground.Grass; // đảo
            if (x > SeaMiddle) return y < Height / 2 ? Desert(x, y, fromLake) : Volcano(x, y, level);
            float share = (y - snowLine[x]) / BlendHeight + .5f;
            float patch = .5f + (Noise(x / 3.4f, y / 2.6f, 53) - .5f) * 2.4f;
            if (share <= 0 || (share < 1f && share < patch)) return Ground.Grass;
            bool deep = level > 2.5f && y > snowLine[x] + 12f && Noise(x / 9f, y / 9f, 54) > .62f;
            return deep ? Ground.DeepSnow : Ground.Snow;
        }

        /// <summary>Cồn cát, chỉ quanh ốc đảo mới có cỏ.</summary>
        Ground Desert(int x, int y, float fromLake) =>
            fromLake < 3.5f + Noise(x / 4f, y / 4f, 65) * 3f ? Ground.Grass : Ground.Dune;

        /// <summary>Đất tro với những vũng dung nham. Quanh hang của trùm là một vòng dung nham có vài lối vào.</summary>
        Ground Volcano(int x, int y, float level)
        {
            float dx = x + .5f - Lair.x, dy = y + .5f - Lair.y, fromLair = (float)Math.Sqrt(dx * dx + dy * dy);
            if (fromLair < LairRadius) return Ground.Ash;
            if (fromLair < LairRadius + 3.5f + Noise(x / 4f, y / 4f, 66) * 2f)
                return Math.Abs(dx) < 3f || Math.Abs(dy) < 3f ? Ground.Ash : Ground.Lava; // bốn lối vào
            if (fromLair < LairRadius + 9f || level < 5f || x > Width - 6 || y > Height - 6) return Ground.Ash;
            return Noise(x / 10f, y / 8f, 67) + (Noise(x / 3.5f, y / 3.5f, 68) - .5f) * .16f > .73f ? Ground.Lava : Ground.Ash;
        }

        List<(float x, float y, float radius)> PlaceIslands()
        {
            // Rải so le ba cột từ dưới lên, cách bờ đủ xa để phải có thuyền mới tới được.
            var list = new List<(float, float, float)>();
            float step = (float)Height / IslandCount, near = LandWidth + 28f, far = IslandEast - 22f;
            for (int i = 0; i < IslandCount; i++)
            {
                float x = near + (far - near) * (i * 2 % 3) / 2f + (Unit(i, 0, 55) - .5f) * 14f;
                float y = (i + .5f) * step + (Unit(i, 0, 56) - .5f) * 16f;
                list.Add((x, y, 6.5f + Unit(i, 0, 57) * 4f));
            }
            // Ba đảo trong eo biển giữa sa mạc và dung nham.
            for (int i = IslandCount; i < IslandCount + 3; i++)
                list.Add((388f + (i - IslandCount) * 45f, Height / 2f + (Unit(i, 0, 56) - .5f) * 24f, 7f + Unit(i, 0, 57) * 3f));
            return list;
        }

        List<(float x, float y, float radius)> PlaceLakes()
        {
            // Xếp so le trái, phải từ dưới lên trên, nên hồ nào cũng cách các hồ còn lại xa gần như nhau.
            var list = new List<(float, float, float)>();
            float land = LandWidth - 15f, step = (float)ForestHeight / LakeCount;
            for (int i = 0; i < LakeCount; i++)
            {
                float x = land * (i % 2 == 0 ? .25f : .75f) + (Unit(i, 0, 11) - .5f) * 10f;
                float y = (i + .5f) * step + (Unit(i, 0, 12) - .5f) * 10f;
                list.Add((x, y, 11.5f + Unit(i, 0, 13) * 7.5f));
            }
            // Hai ốc đảo giữa sa mạc.
            list.Add((402f, 62f, 10f));
            list.Add((466f, 138f, 11f));
            return list;
        }

        // ------------------------------------------------- điểm xuất hiện

        void FindSpawnPoints()
        {
            for (int y = BorderMargin; y < ForestHeight - BorderMargin; y += 3)
            for (int x = BorderMargin; x < LandWidth - BorderMargin; x += 3)
            {
                if (!OpenGrass(x, y, 3) || !WaterWithin(x, y, SpawnWaterRadius)) continue;
                bool farEnough = true;
                foreach (var s in SpawnPoints)
                {
                    int dx = s.x - x, dy = s.y - y;
                    if (dx * dx + dy * dy < SpawnSpacing * SpawnSpacing) { farEnough = false; break; }
                }
                if (farEnough) SpawnPoints.Add((x, y));
            }
        }

        bool OpenGrass(int cx, int cy, int radius)
        {
            for (int y = cy - radius; y <= cy + radius; y++)
            for (int x = cx - radius; x <= cx + radius; x++)
                if (!Inside(x, y) || At(x, y) != Ground.Grass) return false;
            return true;
        }

        bool WaterWithin(int cx, int cy, int radius)
        {
            for (int y = cy - radius; y <= cy + radius; y++)
            for (int x = cx - radius; x <= cx + radius; x++)
            {
                int dx = x - cx, dy = y - cy;
                if (dx * dx + dy * dy <= radius * radius && Inside(x, y) && At(x, y) == Ground.Shallow) return true;
            }
            return false;
        }

        // ------------------------------------------------- cây, đá, bụi

        void ScatterProps()
        {
            foreach (var s in SpawnPoints) Reserve(s.x, s.y, 2); // chừa chỗ trống quanh điểm xuất hiện

            for (int y = 1; y < Height - 1; y++)
            for (int x = 1; x < LandWidth; x++)
            {
                if (At(x, y) < Ground.Grass || occupied[y * Width + x]) continue;

                float grove = Noise(x / 13f, y / 13f, 21);           // chỗ rậm, chỗ thưa
                bool edge = x < 5 || y < 5 || y > Height - 6;        // mép bản đồ mọc dày như bức tường cây
                if (At(x, y) >= Ground.Snow)
                {
                    ScatterOnSnow(x, y, grove, edge);
                    continue;
                }
                float tree = edge ? .55f : .012f + .16f * Math.Max(0f, grove - .42f);
                float roll = Unit(x, y, 22);

                if (roll < tree && Free(x, y, 1)) { Place(PickTree(x, y), x, y, 1); continue; }

                float r = Unit(x, y, 23);
                if      (r < .0052f) { if (Free(x, y, 2)) Place(PropKind.RockBig, x, y, 2); }
                else if (r < .0115f) { if (Free(x, y, 1)) Place(PropKind.RockSmall, x, y, 1); }
                else if (r < .0158f) Place(PropKind.BerryBush, x, y, 0);
                else if (r < .0218f) Place(PropKind.Bush, x, y, 0);
                else if (r < .0278f) Place(PropKind.Pebbles, x, y, 0);
                else if (r < .0343f) Place(PropKind.Branch, x, y, 0);
                else if (r < .0378f && grove > .5f) Place(PropKind.Mushroom, x, y, 0);
                else if (r < .0573f) Place(PropKind.Fern, x, y, 0);
            }
        }

        /// <summary>Vùng tuyết trống trải hơn rừng: thông thành từng cụm, đá phủ tuyết, ít thứ ăn được.</summary>
        void ScatterOnSnow(int x, int y, float grove, bool edge)
        {
            float tree = edge ? .5f : .006f + .15f * Math.Max(0f, grove - .5f);
            if (Unit(x, y, 22) < tree && Free(x, y, 1))
            {
                Place(Unit(x, y, 24) < .8f ? PropKind.SnowPine : PropKind.SnowTree, x, y, 1);
                return;
            }
            float r = Unit(x, y, 23);
            if      (r < .006f) { if (Free(x, y, 2)) Place(PropKind.SnowRock, x, y, 2); }
            else if (r < .008f) Place(PropKind.Branch, x, y, 0);
            else if (r < .0095f) Place(PropKind.BerryBush, x, y, 0);
        }

        /// <summary>Sa mạc trống và nắng, đá và xương rồng cho chút bóng râm. Đất tro chỉ có đá đen, cây cháy và khe phun khói.</summary>
        void ScatterOnFarShore()
        {
            Reserve((int)Lair.x, (int)Lair.y, (int)LairRadius + 5);
            for (int y = 1; y < Height - 1; y++)
            for (int x = SeaMiddle; x < Width - 1; x++)
            {
                var here = At(x, y);
                if ((here != Ground.Dune && here != Ground.Ash && here != Ground.Grass) || occupied[y * Width + x] || OffShore(x, y) > 0) continue;
                bool edge = x > Width - 6 || y < 5 || y > Height - 6;
                float r = Unit(x, y, 71);
                if (here == Ground.Grass)
                {
                    if      (r < .06f) { if (Free(x, y, 1)) Place(PropKind.Palm, x, y, 1); }
                    else if (r < .11f) Place(PropKind.Fern, x, y, 0);
                    else if (r < .13f) Place(PropKind.BerryBush, x, y, 0);
                }
                else if (here == Ground.Dune)
                {
                    if      (r < (edge ? .3f : .0045f)) { if (Free(x, y, 2)) Place(PropKind.DesertRock, x, y, 2); }
                    else if (r > .994f) { if (Free(x, y, 1)) Place(PropKind.Cactus, x, y, 1); }
                    else if (r > .985f) Place(PropKind.DryBush, x, y, 0);
                    else if (r > .9838f) Place(PropKind.Bones, x, y, 1);
                    else if (r > .9822f) { if (Free(x, y, 1)) Place(PropKind.GoldRock, x, y, 1); }
                }
                else
                {
                    if      (r < (edge ? .3f : .0065f)) { if (Free(x, y, 2)) Place(PropKind.BasaltRock, x, y, 2); }
                    else if (r > .992f) { if (Free(x, y, 1)) Place(PropKind.CharTree, x, y, 1); }
                    else if (r > .989f) { if (Free(x, y, 1)) Place(PropKind.Vent, x, y, 1); }
                    else if (r > .9874f) { if (Free(x, y, 1)) Place(PropKind.GoldRock, x, y, 1); }
                }
            }
        }

        /// <summary>Lam thạch ở sa mạc và hỏa thạch ở vùng dung nham mọc thành cụm, càng xa bờ biển càng nhiều.</summary>
        void PlaceCrystals(PropKind kind, Ground on, int salt, float rate)
        {
            for (int y = 8; y < Height - 8; y++)
            for (int x = FarShore + 15; x < Width - 8; x++)
            {
                if (At(x, y) != on || Unit(x, y, salt) > rate * (x - FarShore) / (Width - FarShore)) continue;
                int wanted = 2 + (int)(Unit(x, y, salt + 1) * 2.9f);
                for (int t = 0; t < 40 && wanted > 0; t++)
                {
                    int px = x + (int)((Unit(x, t, salt + 2) - .5f) * 9f), py = y + (int)((Unit(y, t, salt + 3) - .5f) * 9f);
                    if (!Inside(px, py) || At(px, py) != on || !Free(px, py, 1)) continue;
                    Place(kind, px, py, 1);
                    wanted--;
                }
            }
        }

        /// <summary>Rải đèn đỏ trên các vũng dung nham, cách nhau ít nhất 7 ô để máy không phải vẽ quá nhiều đèn.</summary>
        void LightUpLava()
        {
            var lit = new List<(int x, int y)>();
            for (int y = LavaBottom; y < Height; y++)
            for (int x = FarShore; x < Width; x++)
            {
                if (At(x, y) != Ground.Lava || At(x - 1, y) != Ground.Lava || At(x + 1, y) != Ground.Lava || At(x, y - 1) != Ground.Lava || At(x, y + 1) != Ground.Lava) continue;
                if (lit.Exists(other => (other.x - x) * (other.x - x) + (other.y - y) * (other.y - y) < 49)) continue;
                lit.Add((x, y));
                Props.Add(new PropSpot(PropKind.LavaGlow, x, y, 0));
            }
        }

        PropKind PickTree(int x, int y)
        {
            // Mỗi khoảnh rừng nghiêng về một loại cây.
            float zone = Noise(x / 24f, y / 24f, 31) + (Unit(x, y, 32) - .5f) * .35f;
            return zone > .60f ? PropKind.TreeTall : zone < .30f ? PropKind.TreeAmber : PropKind.TreeRound;
        }

        /// <summary>Đảm bảo gần mỗi điểm xuất hiện có quả mọng, đá vụn và cành cây.</summary>
        void SupplySpawnPoints()
        {
            for (int i = 0; i < SpawnPoints.Count; i++)
            {
                var s = SpawnPoints[i];
                foreach (var kind in new[] { PropKind.BerryBush, PropKind.Pebbles, PropKind.Branch })
                {
                    if (PropWithin(kind, s.x, s.y, SpawnSupplyRadius)) continue;
                    for (int t = 0; t < 200; t++)
                    {
                        int x = s.x + (int)((Unit(i, t, 41 + (int)kind) - .5f) * 24f);
                        int y = s.y + (int)((Unit(i, t, 61 + (int)kind) - .5f) * 24f);
                        if (!Inside(x, y) || At(x, y) != Ground.Grass || occupied[y * Width + x]) continue;
                        Place(kind, x, y, 0);
                        break;
                    }
                }
            }
        }

        /// <summary>Đá có quặng sắt mọc quanh những cụm đá lớn, cách xa điểm xuất hiện. Gấu cũng hay ở những chỗ đó.</summary>
        void PlaceIron()
        {
            int existing = Props.Count;
            for (int i = 0; i < existing; i++)
            {
                var rock = Props[i];
                if (rock.Kind != PropKind.RockBig || Unit(rock.X, rock.Y, 81) > .75f || SpawnWithin(rock.X, rock.Y, 12)) continue;
                int wanted = 1 + (int)(Unit(rock.X, rock.Y, 82) * 2.4f);
                for (int t = 0; t < 40 && wanted > 0; t++)
                {
                    int x = rock.X + (int)((Unit(i, t, 83) - .5f) * 14f), y = rock.Y + (int)((Unit(i, t, 84) - .5f) * 14f);
                    if (!Inside(x, y) || !Free(x, y, 1)) continue;
                    Place(PropKind.IronRock, x, y, 1);
                    wanted--;
                }
            }
        }

        /// <summary>Đất sét nằm trên bãi cát quanh hồ và dọc bờ biển, chỉ có ở vùng rừng.</summary>
        void PlaceClay()
        {
            for (int y = 2; y < ForestHeight; y++)
            for (int x = 2; x < LandWidth; x++)
            {
                if (At(x, y) != Ground.Sand || occupied[y * Width + x] || Unit(x, y, 91) > .12f) continue;
                Place(PropKind.Clay, x, y, 1);
            }
        }

        /// <summary>Quặng vàng rải rác khắp các vùng đất liền: trong rừng rất ít và xa điểm xuất hiện, trên tuyết nhiều hơn.</summary>
        void PlaceGold()
        {
            for (int y = 8; y < Height - 8; y++)
            for (int x = 8; x < LandWidth; x++)
            {
                bool snow = At(x, y) >= Ground.Snow;
                if (Unit(x, y, 101) > (snow ? .0016f : .002f) || !Free(x, y, 1) || SpawnWithin(x, y, 18)) continue;
                Place(PropKind.GoldRock, x, y, 1);
            }
        }

        /// <summary>Băng lam mọc thành cụm sâu trong vùng tuyết, càng lên phía bắc càng nhiều.</summary>
        void PlaceIce()
        {
            for (int y = ForestHeight + 40; y < Height - 8; y++)
            for (int x = 8; x < LandWidth; x++)
            {
                float north = (y - ForestHeight) / (float)(Height - ForestHeight);
                if (Unit(x, y, 102) > .0009f * north) continue;
                int wanted = 2 + (int)(Unit(x, y, 103) * 2.9f);
                for (int t = 0; t < 40 && wanted > 0; t++)
                {
                    int px = x + (int)((Unit(x, t, 104) - .5f) * 9f), py = y + (int)((Unit(y, t, 105) - .5f) * 9f);
                    if (!Inside(px, py) || At(px, py) < Ground.Snow || !Free(px, py, 1)) continue;
                    Place(PropKind.IceRock, px, py, 1);
                    wanted--;
                }
            }
        }

        /// <summary>Mỗi đảo có một rương kho báu ở giữa, vài cây dừa, đá và có thể có một khối quặng vàng.</summary>
        void FurnishIslands()
        {
            for (int i = 0; i < Islands.Count; i++)
            {
                var island = Islands[i];
                Place(PropKind.Treasure, (int)island.x, (int)island.y, 1);
                PlaceAround(PropKind.Palm, island, i, 111, 4);
                PlaceAround(PropKind.RockSmall, island, i, 113, 1);
                PlaceAround(PropKind.Fern, island, i, 115, 3);
                if (i % 2 == 0) PlaceAround(PropKind.GoldRock, island, i, 117, 1);
            }
        }

        void PlaceAround(PropKind kind, (float x, float y, float radius) island, int index, int salt, int wanted)
        {
            for (int t = 0; t < 60 && wanted > 0; t++)
            {
                int x = (int)(island.x + (Unit(index, t, salt) - .5f) * 2f * island.radius);
                int y = (int)(island.y + (Unit(index, t, salt + 1) - .5f) * 2f * island.radius);
                if (!Inside(x, y) || !Free(x, y, 1)) continue;
                Place(kind, x, y, 1);
                wanted--;
            }
        }

        /// <summary>Đáy biển có trai ngọc và rong. San hô mọc ở bãi nông ngoài khơi.</summary>
        void FurnishSeabed()
        {
            for (int y = 3; y < Height - 3; y++)
            for (int x = LandWidth; x < Width - 3; x++)
            {
                if (OffShore(x, y) < 12f || occupied[y * Width + x]) continue;
                float roll = Unit(x, y, 121), patch = Noise(x / 10f, y / 10f, 122);
                switch (At(x, y))
                {
                    case Ground.Deep when roll < .0035f: Place(PropKind.Clam, x, y, 1); break;
                    case Ground.Deep when roll > 1f - .09f * Math.Max(0f, patch - .5f): Place(PropKind.Kelp, x, y, 1); break;
                    case Ground.Shallow when roll < .07f: Place(PropKind.Coral, x, y, 1); break;
                }
            }
        }

        bool SpawnWithin(int cx, int cy, int radius)
        {
            foreach (var s in SpawnPoints)
            {
                int dx = s.x - cx, dy = s.y - cy;
                if (dx * dx + dy * dy <= radius * radius) return true;
            }
            return false;
        }

        public bool PropWithin(PropKind kind, int cx, int cy, int radius)
        {
            foreach (var p in Props)
            {
                int dx = p.X - cx, dy = p.Y - cy;
                if (p.Kind == kind && dx * dx + dy * dy <= radius * radius) return true;
            }
            return false;
        }

        bool Free(int cx, int cy, int radius)
        {
            for (int y = cy - radius; y <= cy + radius; y++)
            for (int x = cx - radius; x <= cx + radius; x++)
                if (Inside(x, y) && (occupied[y * Width + x] || At(x, y) < Ground.Grass || At(x, y) == Ground.Lava)) return false;
            return true;
        }

        void Reserve(int cx, int cy, int radius)
        {
            for (int y = cy - radius; y <= cy + radius; y++)
            for (int x = cx - radius; x <= cx + radius; x++)
                if (Inside(x, y)) occupied[y * Width + x] = true;
        }

        void Place(PropKind kind, int x, int y, int radius)
        {
            Props.Add(new PropSpot(kind, x, y, Hash(x, y, 77)));
            Reserve(x, y, radius);
        }

        // ------------------------------------------------- số ngẫu nhiên theo seed

        uint Hash(int x, int y, int salt)
        {
            unchecked
            {
                uint h = (uint)Seed * 0x9E3779B1u ^ (uint)x * 0x85EBCA77u ^ (uint)y * 0xC2B2AE3Du ^ (uint)salt * 0x27D4EB2Fu;
                h ^= h >> 15; h *= 0x2C1B3C6Du;
                h ^= h >> 12; h *= 0x297A2D39u;
                return h ^ (h >> 15);
            }
        }

        /// <summary>Số từ 0 đến 1, cố định cho mỗi ô.</summary>
        float Unit(int x, int y, int salt) => (Hash(x, y, salt) >> 8) / 16777216f;

        /// <summary>Nhiễu mượt từ 0 đến 1: các điểm gần nhau có giá trị gần nhau.</summary>
        float Noise(float x, float y, int salt)
        {
            int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y);
            float fx = x - ix, fy = y - iy;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            float a = Unit(ix, iy, salt) * (1 - fx) + Unit(ix + 1, iy, salt) * fx;
            float b = Unit(ix, iy + 1, salt) * (1 - fx) + Unit(ix + 1, iy + 1, salt) * fx;
            return a * (1 - fy) + b * fy;
        }
    }
}
