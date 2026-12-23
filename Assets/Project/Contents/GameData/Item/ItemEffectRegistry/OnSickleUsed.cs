using CoreEngine.Facades;
using CoreEngine.GameData;
using CoreEngine.Helpers;
using Farm.Character;
using Farm.Crop;
using Farm.GameData.Item;
using Farm.WorldItem;
using UnityEngine;

namespace Farm.GameData.Item.Sickle
{
    [CreateAssetMenu(fileName = "OnSickleUsed", menuName = MenuName + "OnSickleUsed")]
    public class OnSickleUsed : ItemEffect
    {
        private readonly TableHandler<ItemTable, ItemRecord> _itemTableHandler = new();

        public override void Apply(BaseCharacter character, ItemRecord item, int[] effectValue = null)
        {
            if (character == null) return;
            if (!character.TryGetFeature(out CharacterTileChecker tileChecker)) return;
            if (!tileChecker.HasCachedTargetCell) return;

            CropManager cropManager = CoreFacade.GetManager<CropManager>();
            if (cropManager == null) return;

            Vector2Int targetCell = tileChecker.CachedTargetCell;
            if (!cropManager.TryCutCrop(targetCell, out CropCutResult cutResult))
            {
                return;
            }

            // 1. 덜 자란 작물 / 썩은 작물: 파괴만 수행
            if (cutResult.PreviousState != CropGrowthState.Mature || cutResult.YieldCount <= 0)
            {
                LogHelper.Log($"[Sickle] {cutResult.PreviousState} 작물 파괴 완료: {targetCell}");
                return;
            }

            // 2. 다 자란 작물: 작물 위치에 수확물 1개 이미지 + 수량 데이터 드롭
            ulong cropItemId = cutResult.Record.CropItemFK.TargetHashedPK;
            if (!_itemTableHandler.TryGetRecord(cropItemId, out ItemRecord dropItemRecord))
            {
                LogHelper.LogWarning($"[Sickle] 수확물 ItemRecord 조회 실패: ID={cropItemId}");
                return;
            }

            WorldDropItemManager dropManager = CoreFacade.GetManager<WorldDropItemManager>();
            if (dropManager == null)
            {
                LogHelper.LogWarning($"[Sickle] {nameof(WorldDropItemManager)}를 찾을 수 없습니다.");
                return;
            }

            dropManager.SpawnDrop(dropItemRecord, cutResult.YieldCount, cutResult.DropWorldPos);
            LogHelper.Log($"[Sickle] 수확물 드롭 완료: {cutResult.Record.CropName} x{cutResult.YieldCount} @ {targetCell}");
        }
    }
}
