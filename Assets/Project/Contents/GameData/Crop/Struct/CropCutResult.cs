using Farm.GameData.Crop;
using UnityEngine;

namespace Farm.Crop
{
    public readonly struct CropCutResult
    {
        public readonly bool Success;
        public readonly CropGrowthState PreviousState;
        public readonly CropRecord Record;
        public readonly int YieldCount;
        public readonly Vector3 DropWorldPos;

        public CropCutResult(
            bool success,
            CropGrowthState previousState,
            CropRecord record,
            int yieldCount,
            Vector3 dropWorldPos)
        {
            Success = success;
            PreviousState = previousState;
            Record = record;
            YieldCount = yieldCount;
            DropWorldPos = dropWorldPos;
        }
    }
}