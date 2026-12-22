using CoreEngine.Facades;
using CoreEngine.GameData;
using CoreEngine.Helpers;
using CoreEngine.TileSystem.Contracts;
using Farm.Character;
using Farm.Crop;
using Farm.GameData.Crop;
using Farm.GameData.Item;
using Farm.GameData.Tile;
using UnityEngine;

namespace Farm.GameData
{
    [CreateAssetMenu(fileName = "PlantSeedEffect", menuName = MenuName + "PlantSeedEffect")]
    public class PlantSeedEffect : BaseTilePlaceEffect
    {
        private readonly TableHandler<CropTable, CropRecord> _cropTableHandler = new();

        private CropManager _cropManager;
        private CropRecord _pendingCropRecord;

        private CropManager CropManager
        {
            get
            {
                if (_cropManager == null)
                {
                    _cropManager = CoreFacade.GetManager<CropManager>();
                }
                return _cropManager;
            }
        }

        private void Reset()
        {
            _baseLayer = TileLayer.Soil;
            _targetLayer = TileLayer.Object;
            _requiredBaseCategory = TileCategory.Plantable;
            _occupancyCheckMode = TileOccupancyCheckMode.TargetAndAbove;
        }

        protected override ulong ResolveTargetTileId(BaseCharacter character, ItemRecord item, int[] effectValue)
        {
            return TileMetaTableKeys._4_작물;
        }

        protected override bool CanApplyBeforePlace(BaseCharacter character, ItemRecord item, int[] effectValue)
        {
            _pendingCropRecord = null;

            if (CropManager == null)
            {
                LogHelper.LogWarning($"[{name}] {nameof(CropManager)}를 찾을 수 없습니다.");
                return false;
            }

            if (!TryGetCropRecord(item, out _pendingCropRecord))
            {
                return false;
            }

            return true;
        }

        protected override bool CanPlaceAtCell(
            BaseCharacter character,
            ItemRecord item,
            ITileGridQuery query,
            Vector2Int cell,
            in TileSnapshot baseTile,
            int[] effectValue)
        {
            if (CropManager.HasCrop(cell))
            {
                LogHelper.LogWarning($"[{name}] 이미 작물이 심어져 있는 셀입니다: {cell}");
                return false;
            }

            return true;
        }

        protected override void OnTilePlaced(
            BaseCharacter character,
            ItemRecord item,
            Vector2Int cell,
            ulong tileId,
            int[] effectValue)
        {
            if (_pendingCropRecord == null) return;

            CropRecord record = _pendingCropRecord;
            _pendingCropRecord = null;

            if (!CropManager.RegisterPlantedCrop(cell, record))
            {
                // 드물게 등록이 실패한 경우 방금 올린 Object 점유 타일 롤백
                if (character.TryGetFeature(out CharacterTileChecker tileChecker) && tileChecker.GridMutator != null)
                {
                    tileChecker.GridMutator.RemoveTileWithRules(cell, (byte)_targetLayer);
                }
            }
        }

        private bool TryGetCropRecord(ItemRecord item, out CropRecord cropRecord)
        {
            cropRecord = null;
            if (item == null) return false;

            ulong seedId = ((IIdentifiable)item).ID;
            if (_cropTableHandler.TryGetReferencingRecords(CropTable.INDEX_SEED, seedId, out var result)
                && result != null
                && result.Count > 0)
            {
                cropRecord = result[0];
                return true;
            }

            LogHelper.LogError($"씨앗 -> 작물 역참조 실패: id = {seedId}");
            return false;
        }
    }
}
