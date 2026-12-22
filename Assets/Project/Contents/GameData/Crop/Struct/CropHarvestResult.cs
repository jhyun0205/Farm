using Farm.GameData.Crop;
using UnityEngine;

namespace Farm.Crop
{
    public readonly struct CropHarvestResult
    {
        public readonly bool Success;
        public readonly bool WasRotten;
        public readonly CropRecord Record;
        public readonly int YieldCount;

        public CropHarvestResult(bool success, bool wasRotten, CropRecord record, int yieldCount)
        {
            Success = success;
            WasRotten = wasRotten;
            Record = record;
            YieldCount = yieldCount;
        }
    }
}
