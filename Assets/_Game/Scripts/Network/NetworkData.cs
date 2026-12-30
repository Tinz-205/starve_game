using System;
using Unity.Collections;
using Unity.Netcode;

namespace LucDiaMoi.Network
{
    /// <summary>Một ô đồ khi gửi qua mạng.</summary>
    public struct ItemStack : INetworkSerializable, IEquatable<ItemStack>
    {
        public byte Item;
        public ushort Count;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Item);
            serializer.SerializeValue(ref Count);
        }

        public bool Equals(ItemStack other) => Item == other.Item && Count == other.Count;
    }

    /// <summary>Việc chế đồ của một người: công thức số mấy (0 là rảnh tay), còn mấy lần, đã xong bao nhiêu món, bắt đầu lúc nào.</summary>
    public struct CraftJob : INetworkSerializable, IEquatable<CraftJob>
    {
        public byte Recipe, Count, Done;
        public double StartedAt;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Recipe);
            serializer.SerializeValue(ref Count);
            serializer.SerializeValue(ref Done);
            serializer.SerializeValue(ref StartedAt);
        }

        public bool Equals(CraftJob other) =>
            Recipe == other.Recipe && Count == other.Count && Done == other.Done && StartedAt == other.StartedAt;
    }

    /// <summary>Cây, đá hoặc bụi đã bị hái bớt: vật số mấy, còn lại bao nhiêu.</summary>
    public struct NodeState : INetworkSerializable, IEquatable<NodeState>
    {
        public ushort Id;
        public byte Left;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Id);
            serializer.SerializeValue(ref Left);
        }

        public bool Equals(NodeState other) => Id == other.Id && Left == other.Left;
    }

    /// <summary>Điều mỗi người cần biết về một đồng đội. Vị trí tính theo ô, máu bằng 0 là đang chết.</summary>
    public struct MateInfo : INetworkSerializable, IEquatable<MateInfo>
    {
        public ulong Id;
        public FixedString64Bytes Name;
        public byte Health;
        public ushort X, Y;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Id);
            serializer.SerializeValue(ref Name);
            serializer.SerializeValue(ref Health);
            serializer.SerializeValue(ref X);
            serializer.SerializeValue(ref Y);
        }

        public bool Equals(MateInfo other) =>
            Id == other.Id && Name == other.Name && Health == other.Health && X == other.X && Y == other.Y;
    }

    /// <summary>Một dòng trong bảng xếp hạng.</summary>
    public struct RankRow : INetworkSerializable, IEquatable<RankRow>
    {
        public ulong Id;
        public FixedString64Bytes Name;
        public int Score;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Id);
            serializer.SerializeValue(ref Name);
            serializer.SerializeValue(ref Score);
        }

        public bool Equals(RankRow other) => Id == other.Id && Name == other.Name && Score == other.Score;
    }

    /// <summary>Các thanh chỉ số, làm tròn lên để gửi cho gọn.</summary>
    public struct Vitals : INetworkSerializable, IEquatable<Vitals>
    {
        public byte Health, Food, Water, Warmth, Breath;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Health);
            serializer.SerializeValue(ref Food);
            serializer.SerializeValue(ref Water);
            serializer.SerializeValue(ref Warmth);
            serializer.SerializeValue(ref Breath);
        }

        public bool Equals(Vitals other) =>
            Health == other.Health && Food == other.Food && Water == other.Water && Warmth == other.Warmth && Breath == other.Breath;
    }
}
