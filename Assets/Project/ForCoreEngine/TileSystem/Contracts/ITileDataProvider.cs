namespace CoreEngine.TileSystem.Contracts
{
    public interface ITileDataProvider // 데이터를 꺼내기 위함
    {
        bool TryGetTileCreationInfo(ulong tileId, out TileCreationInfo info);
    }
}