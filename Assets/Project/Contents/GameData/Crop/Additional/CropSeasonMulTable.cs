using CoreEngine.GameData;
using UnityEngine;

namespace Farm.GameData.Crop
{
    [System.Serializable]
    public class CropSeasonMulRecord : BaseRecord
    {
        #region Schema
        [TableColumn, SerializeField] private Season season;
        [TableColumn, SerializeField] private float inSeasonMaxMul; // 제철일 때 최대 수확량 배율
        [TableColumn, SerializeField] private float offSeasonMaxMul; // 비제철일 때 최대 수확량 배율
        #endregion
        public Season Season => season;
        public float InSeasonMaxMul => inSeasonMaxMul;
        public float OffSeasonMaxMul => offSeasonMaxMul;
    }
    public class CropSeasonMulTable : BaseTable<CropSeasonMulRecord>
    {

    }
}

