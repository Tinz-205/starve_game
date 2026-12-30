using System;
using System.Collections.Generic;
using LucDiaMoi.Building;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace LucDiaMoi.World
{
    /// <summary>
    /// Dựng cả bản đồ trong cảnh từ dữ liệu của <see cref="ForestMap"/>: rừng, tuyết, biển, sa mạc và dung nham.
    /// Lát nền bằng Tilemap, đặt cây và đá bằng Prefab.
    /// </summary>
    [NoAutoStaticsCleanup] // lớp này tự dọn biến static khi bị tắt hoặc bị hủy
    public sealed class ForestBuilder : MonoBehaviour
    {
        [Serializable]
        public struct PropPrefabs
        {
            public PropKind kind;
            [Tooltip("Có nhiều Prefab thì mỗi vật chọn ngẫu nhiên một cái.")]
            public GameObject[] prefabs;
        }

        [Header("Bản đồ")]
        [SerializeField] int width = 512;
        [SerializeField] int height = 512;
        [Tooltip("Đổi số này để có bản đồ khác. Cùng một số luôn ra cùng một bản đồ.")]
        [SerializeField] int seed = 2026;

        [Header("Tilemap hiển thị (lệch nửa ô)")]
        [SerializeField] Tilemap deepMap;
        [SerializeField] Tilemap shallowMap;
        [SerializeField] Tilemap sandMap;
        [SerializeField] Tilemap grassMap;
        [SerializeField] Tilemap snowMap;
        [Tooltip("Tuyết dày, đi rất chậm.")]
        [SerializeField] Tilemap driftMap;
        [SerializeField] Tilemap duneMap;
        [SerializeField] Tilemap ashMap;
        [SerializeField] Tilemap lavaMap;

        [Tooltip("Tường vô hình quanh mép bản đồ.")]
        [SerializeField] EdgeCollider2D mapBorder;

        [Header("Hình nền: 16 ô, thứ tự theo 4 góc")]
        [SerializeField] TileBase[] deepTiles;
        [SerializeField] TileBase[] shallowTiles;
        [SerializeField] TileBase[] sandTiles;
        [SerializeField] TileBase[] grassTiles;
        [Tooltip("Các biến thể của ô cỏ đầy. Ô đứng trước xuất hiện nhiều hơn.")]
        [SerializeField] TileBase[] fullGrassTiles;
        [SerializeField] TileBase[] snowTiles;
        [SerializeField] TileBase[] fullSnowTiles;
        [SerializeField] TileBase[] driftTiles;
        [SerializeField] TileBase[] fullDriftTiles;
        [SerializeField] TileBase[] duneTiles;
        [SerializeField] TileBase[] fullDuneTiles;
        [SerializeField] TileBase[] ashTiles;
        [SerializeField] TileBase[] fullAshTiles;
        [SerializeField] TileBase[] lavaTiles;
        [Tooltip("Hoa văn dung nham rộng 3 x 3 ô, xếp từng hàng từ dưới lên.")]
        [SerializeField] TileBase[] fullLavaTiles;

        [Header("Vật trên bản đồ")]
        [SerializeField] PropPrefabs[] props;

        ResourceNode[] nodes;
        Transform propRoot;

        public static ForestBuilder Current { get; private set; }

        public ForestMap Map { get; private set; }
        public Rect Bounds => new Rect(0, 0, width, height);

        /// <summary>Mã số của khu rừng đang dựng.</summary>
        public int Seed => seed;

        void Awake()
        {
            Current = this;
            Build(seed);
        }

        /// <summary>Dựng khu rừng theo mã số. Đang có đúng khu rừng đó rồi thì thôi.</summary>
        public void Build(int newSeed)
        {
            if (Map != null && newSeed == seed) return;
            seed = newSeed;
            Map = new ForestMap(width, height, seed);
            PaintGround();
            PlaceProps();
            PlaceBorder();
        }

        /// <summary>Mọi thứ hái được. Có ô trống ở những vật chỉ để trang trí.</summary>
        public IReadOnlyList<ResourceNode> Nodes => nodes;

        /// <summary>Tìm cây, đá, bụi theo số thứ tự.</summary>
        public ResourceNode Node(int id) => id >= 0 && id < nodes.Length ? nodes[id] : null;

        void OnDestroy()
        {
            if (Current == this) Current = null;
        }

        /// <summary>Loại nền ngay dưới một vị trí trong thế giới.</summary>
        public Ground GroundAt(Vector2 position) =>
            Map.At(Mathf.FloorToInt(position.x), Mathf.FloorToInt(position.y));

        public Zone ZoneAt(Vector2 position) =>
            Map.ZoneAt(Mathf.FloorToInt(position.x), Mathf.FloorToInt(position.y));

        void PaintGround()
        {
            // Mỗi ô hiển thị nằm lệch nửa ô, nên nó nhìn thấy đúng 4 ô dữ liệu ở 4 góc.
            // Với 4 góc "có" hoặc "không" ta có 16 hình, đủ để viền bờ luôn tròn và liền nhau.
            var area = new BoundsInt(0, 0, 0, width + 1, height + 1, 1);
            var deep = new TileBase[area.size.x * area.size.y];
            var shallow = new TileBase[deep.Length];
            var sand = new TileBase[deep.Length];
            var grass = new TileBase[deep.Length];
            var snow = new TileBase[deep.Length];
            var drift = new TileBase[deep.Length];
            var dune = new TileBase[deep.Length];
            var ash = new TileBase[deep.Length];
            var lava = new TileBase[deep.Length];

            for (int y = 0, i = 0; y <= height; y++)
            for (int x = 0; x <= width; x++, i++)
            {
                int grassMask = CornerMask(x, y, Ground.Grass, Ground.DeepSnow);
                int sandMask = CornerMask(x, y, Ground.Sand, Ground.Lava);
                int shallowMask = CornerMask(x, y, Ground.Shallow, Ground.Lava);
                int snowMask = CornerMask(x, y, Ground.Snow, Ground.DeepSnow);
                int driftMask = CornerMask(x, y, Ground.DeepSnow, Ground.DeepSnow);
                int duneMask = CornerMask(x, y, Ground.Dune, Ground.Dune);
                int ashMask = CornerMask(x, y, Ground.Ash, Ground.Lava);
                int lavaMask = CornerMask(x, y, Ground.Lava, Ground.Lava);

                // Lớp dưới chỉ cần vẽ khi lớp trên chưa che kín.
                lava[i] = lavaMask == 15 ? fullLavaTiles[y % 3 * 3 + x % 3] : lavaTiles[lavaMask];
                if (lavaMask != 15) ash[i] = ashMask == 15 ? Pick(fullAshTiles, x, y) : ashTiles[ashMask];
                dune[i] = duneMask == 15 ? Pick(fullDuneTiles, x, y) : duneTiles[duneMask];
                if (duneMask == 15 || ashMask == 15) continue;
                drift[i] = driftMask == 15 ? Pick(fullDriftTiles, x, y) : driftTiles[driftMask];
                if (driftMask != 15) snow[i] = snowMask == 15 ? Pick(fullSnowTiles, x, y) : snowTiles[snowMask];
                if (snowMask != grassMask) grass[i] = grassMask == 15 ? Pick(fullGrassTiles, x, y) : grassTiles[grassMask];
                if (grassMask != 15) sand[i] = sandTiles[sandMask];
                if (sandMask != 15) shallow[i] = shallowTiles[shallowMask];
                if (shallowMask != 15) deep[i] = deepTiles[(x * 7 + y * 13) % deepTiles.Length];
            }

            deepMap.SetTilesBlock(area, deep);
            shallowMap.SetTilesBlock(area, shallow);
            sandMap.SetTilesBlock(area, sand);
            grassMap.SetTilesBlock(area, grass);
            snowMap.SetTilesBlock(area, snow);
            driftMap.SetTilesBlock(area, drift);
            duneMap.SetTilesBlock(area, dune);
            ashMap.SetTilesBlock(area, ash);
            lavaMap.SetTilesBlock(area, lava);
        }

        /// <summary>Bốn góc của ô này, góc nào có loại nền nằm trong khoảng cho trước.</summary>
        int CornerMask(int x, int y, Ground from, Ground to)
        {
            bool Has(int cx, int cy)
            {
                var ground = Map.At(cx, cy);
                return ground >= from && ground <= to;
            }
            int mask = 0;
            if (Has(x - 1, y - 1)) mask |= 1; // dưới trái
            if (Has(x, y - 1)) mask |= 2;     // dưới phải
            if (Has(x - 1, y)) mask |= 4;     // trên trái
            if (Has(x, y)) mask |= 8;         // trên phải
            return mask;
        }

        /// <summary>Chọn một biến thể của ô đầy, cố định cho mỗi vị trí.</summary>
        TileBase Pick(TileBase[] variants, int x, int y)
        {
            uint h = unchecked((uint)(x * 73856093) ^ (uint)(y * 19349663) ^ (uint)seed);
            h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
            float t = (h & 0xffff) / 65536f;
            return variants[(int)(t * t * variants.Length)]; // bình phương để nghiêng về các ô đầu
        }

        void PlaceProps()
        {
            if (propRoot != null) Destroy(propRoot.gameObject);
            propRoot = new GameObject("Cây, đá, bụi").transform;
            propRoot.SetParent(transform, false);
            nodes = new ResourceNode[Map.Props.Count];

            for (int i = 0; i < Map.Props.Count; i++)
            {
                var spot = Map.Props[i];
                var prefab = PickPrefab(spot);
                if (prefab == null) continue;

                // Lệch nhẹ khỏi giữa ô, theo từng pixel, để rừng không thẳng hàng.
                float offsetX = ((int)(spot.Roll >> 8 & 7) - 4) / 16f;
                float offsetY = ((int)(spot.Roll >> 12 & 7) - 4) / 16f;
                var position = new Vector3(spot.X + .5f + offsetX, spot.Y + .5f + offsetY, 0);
                var prop = Instantiate(prefab, position, Quaternion.identity, propRoot);
                if (!prop.TryGetComponent(out ResourceNode node)) continue;
                node.Id = i;
                nodes[i] = node;
            }
        }

        GameObject PickPrefab(PropSpot spot)
        {
            foreach (var entry in props)
                if (entry.kind == spot.Kind && entry.prefabs.Length > 0)
                    return entry.prefabs[spot.Roll % entry.prefabs.Length];
            return null;
        }

        void PlaceBorder()
        {
            mapBorder.points = new[]
            {
                new Vector2(0, 0), new Vector2(width, 0), new Vector2(width, height), new Vector2(0, height), new Vector2(0, 0)
            };
        }

        /// <summary>
        /// Một điểm xuất hiện ngẫu nhiên trong rừng, dùng khi vào game và khi hồi sinh.
        /// Tránh những chỗ đã có người xây nhà, để không tỉnh dậy giữa căn cứ của ai đó.
        /// </summary>
        public Vector2 RandomSpawnPoint()
        {
            Vector2 point = default;
            for (int i = 0; i < 30; i++)
            {
                var spot = Map.SpawnPoints[UnityEngine.Random.Range(0, Map.SpawnPoints.Count)];
                point = new Vector2(spot.x + .5f, spot.y + .5f);
                if (!Structure.AnyNear(point, 9f)) break;
            }
            return point;
        }
    }
}
