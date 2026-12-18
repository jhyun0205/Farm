using CoreEngine.GameData;
using CoreEngine.TileSystem.Contracts;
using Farm.Systems.TileContent;
using System;
using UnityEngine;

namespace Farm.GameData.Tile
{
    [Serializable]
    public class TileMetaRecord : BaseRecord
    {
        #region Schema

        [TableColumn, SerializeField] protected int id;
        [TableColumn, SerializeField] protected string name;
        [TableColumn, SerializeField] protected TileLayer layerIndex;
        [TableColumn, SerializeField] protected int categoryMask;
        [TableColumn, SerializeField] protected ulong connectGroupId;
        [TableColumn, SerializeField] protected BitmaskRuleType ruleType;
        [TableColumn, SerializeField] protected int maxDurability;

        #endregion

        public int Id => id;
        public string Name => name;
        public TileLayer LayerIndex => layerIndex;
        public int CategoryMask => categoryMask;
        public ulong ConnectGroupId => connectGroupId;
        public BitmaskRuleType RuleType => ruleType;
        public int MaxDurability => maxDurability;

        public TileCreationInfo ToCreationInfo() =>
            new TileCreationInfo(
                HashedPK,
                (byte)layerIndex,
                categoryMask,
                connectGroupId,
                ruleType,
                maxDurability);
    }

    public class TileMetaTable : BaseTable<TileMetaRecord>
    {
    }
}