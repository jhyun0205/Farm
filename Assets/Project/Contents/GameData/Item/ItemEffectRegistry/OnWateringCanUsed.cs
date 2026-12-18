using Farm.Character;
using Farm.GameData.Tile;
using UnityEngine;

namespace Farm.GameData.Item.WateringCan
{
    [CreateAssetMenu(fileName = "OnWateringCanUsed", menuName = MenuName + "OnWateringCanUsed")]
    public class OnWateringCanUsed : BaseTilePlaceEffect
    {
        private void Reset()
        {
            _baseLayer = TileLayer.Soil;
            _targetLayer = TileLayer.WetSoil;
            _requiredBaseCategory = TileCategory.Waterable;
            _occupancyCheckMode = TileOccupancyCheckMode.TargetLayerOnly;
        }

        protected override ulong ResolveTargetTileId(BaseCharacter character, ItemRecord item, int[] effectValue)
        {
            return TileMetaTableKeys._3_젖은_땅;
        }
    }
}
