using UnityEngine;


namespace Farm.Crop
{
    public enum CropGrowthState : byte
    {
        Growing = 0, // 성장 중
        Mature = 1, // 수확 가능
        Rotten = 2  // 방치로 부패
    }
}