namespace CoreEngine.TileSystem.Contracts
{
    public readonly struct TileCreationInfo //데이터
    {
        public readonly ulong TileID;
        public readonly byte LayerIndex;
        public readonly int CategoryMask;
        public readonly ulong ConnectGroupID;
        public readonly BitmaskRuleType RuleType;
        public readonly int MaxDurability;

        public TileCreationInfo(
            ulong tileId,
            byte layerIndex,
            int categoryMask,
            ulong connectGroupId,
            BitmaskRuleType ruleType,
            int maxDurability)
        {
            TileID = tileId;
            LayerIndex = layerIndex;
            CategoryMask = categoryMask;
            ConnectGroupID = connectGroupId;
            RuleType = ruleType;
            MaxDurability = maxDurability;
        }
    }

    public interface ITileDataProvider // 데이터를 꺼내기 위함
    {
        bool TryGetTileCreationInfo(ulong tileId, out TileCreationInfo info);
    }
}