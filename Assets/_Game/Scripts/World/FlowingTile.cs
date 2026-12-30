using UnityEngine;
using UnityEngine.Tilemaps;

namespace LucDiaMoi.World
{
    /// <summary>Ô nền có nhiều khung hình chạy vòng, dùng cho dung nham đang chảy.</summary>
    public sealed class FlowingTile : Tile
    {
        public Sprite[] frames;
        [Tooltip("Số khung hình mỗi giây.")]
        public float framesPerSecond = 2f;

        public override bool GetTileAnimationData(Vector3Int position, ITilemap tilemap, ref TileAnimationData data)
        {
            if (frames == null || frames.Length == 0) return false;
            data.animatedSprites = frames;
            data.animationSpeed = framesPerSecond;
            data.animationStartTime = 0; // mọi ô chạy cùng nhịp thì mép các ô mới khớp nhau
            return true;
        }
    }
}
