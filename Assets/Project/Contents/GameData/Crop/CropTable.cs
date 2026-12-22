using CoreEngine.GameData;
using Farm.GameData.Item;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Farm.GameData.Crop
{
    [System.Serializable]
    public class CropRecord : BaseRecord
    {
        #region Schema
        // 기본 정보 및 수확물 아이템 식별 정보
        [TableColumn, SerializeField] private int id;
        [TableColumn, SerializeField] private string name;

        // 재배 정보
        [TableColumn, SerializeField] private Season season; // 제철인 계절
        [TableColumn, SerializeField] private int daysToMaturity; // 수확까지 걸리는 날짜 (계산할때는 시간으로 환산)
        [TableColumn, SerializeField] private int defaultYieldCount; // 기본 수확량

        // 성장 리소스
        [TableColumn, SerializeField] private AssetId<Sprite, SpriteRegistry>[] growthSpriteIds;

        // 씨앗 아이템 참조
        [TableColumn, SerializeField] private int seedItemId;
        [TableColumn, SerializeField] private string seedItemName;

        // 수확물 아이템 참조
        [TableColumn, SerializeField] private int cropItemId;
        [TableColumn, SerializeField] private string cropItemName;

        /// <summary>
        /// <b>Coposite of</b><br/>
        /// <see cref="seedItemId"/>, <see cref="seedItemName"/>
        /// </summary>
        [SerializeField] private ForeignKey<ItemRecord, ItemTable> seedItemFK;

        /// <summary>
        /// <b>Coposite of</b><br/>
        /// <see cref="cropItemId"/>, <see cref="cropItemName"/>
        /// </summary>
        [SerializeField] private ForeignKey<ItemRecord, ItemTable> cropItemFK;

        [SerializeField] private ForeignKey<CropSeasonMulRecord, CropSeasonMulTable> seasonMulFK;

        #endregion


        public string CropName => name;
        public Season Season => season;
        public int DaysToMaturity => daysToMaturity;
        public int DefaultYieldCount => defaultYieldCount;

        public ForeignKey<ItemRecord, ItemTable> SeedItemFK => seedItemFK;
        public ForeignKey<ItemRecord, ItemTable> CropItemFK => cropItemFK;
        public ForeignKey<CropSeasonMulRecord, CropSeasonMulTable> SeasonMulFK => seasonMulFK;

        public Sprite[] GetSprites()
        {
            int size = growthSpriteIds.Length;
            Sprite[] result = new Sprite[size];
            for(int i = 0; i<size; ++i)
            {
                result[i] = growthSpriteIds[i].Get();
            }
            return result;
        }

        public int GrowthStageCount => growthSpriteIds?.Length -1 ?? 0;

        public Sprite GetGrowthSprite(int stage)
        {
            if (growthSpriteIds == null || growthSpriteIds.Length == 0) return null;
            int clamped = Mathf.Clamp(stage, 0, growthSpriteIds.Length - 1);
            return growthSpriteIds[clamped].Get();
        }
    }
    public class CropTable : BaseTable<CropRecord>
    {
        public const uint INDEX_SEED = 0;
        protected override List<KeyValuePair<uint, GetForeignKeyHash>> GetReverseIndexBuilder()
        {
            return new()
            {
                new(INDEX_SEED, record => record.SeedItemFK.TargetHashedPK),
            };
        }
    }

}
