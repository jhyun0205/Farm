using Farm.Character;
using Farm.GameData.Tile;
using UnityEngine;

namespace Farm.GameData.Item.Hoe
{
    [CreateAssetMenu(fileName = "OnHoeUsed", menuName = MenuName + "OnHoeUsed")]
    public class OnHoeUsed : BaseTilePlaceEffect
    {
        private void Reset()
        {
            _baseLayer = TileLayer.Ground;
            _targetLayer = TileLayer.Soil;
            _requiredBaseCategory = TileCategory.Farmable;
            _occupancyCheckMode = TileOccupancyCheckMode.TargetAndAbove;
        }

        protected override ulong ResolveTargetTileId(BaseCharacter character, ItemRecord item, int[] effectValue)
        {
            // TODO: 추후 ForeignKey 또는 effectValue 기반 조회로 전환
            return TileMetaTableKeys._2_경작된_땅;
        }
    }
}
