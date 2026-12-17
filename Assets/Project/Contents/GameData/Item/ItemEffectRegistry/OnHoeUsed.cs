using CoreEngine.Helpers;
using CoreEngine.TileSystem.Contracts;
using Farm.Character;
using UnityEngine;

namespace Farm.GameData.Item.Hoe
{
    [CreateAssetMenu(fileName = "OnHoeUsed", menuName = MenuName + "OnHoeUsed")]
    public class OnHoeUsed : ItemEffect
    {
        [Header("Tile Layer Settings")]
        [Tooltip("기존 바닥 타일이 위치한 레이어 인덱스 (유지 대상)")]
        [SerializeField] private byte _groundLayerIndex = 0;

        [Tooltip("경작지 타일을 새로 덮어씌울 상위 레이어 인덱스 (TileMetaTable의 경작지 레이어와 일치 필요)")]
        [SerializeField] private byte _plowedLayerIndex = 1;

        [Header("Rule Settings")]
        [Tooltip("경작 가능한 바닥 타일의 카테고리 마스크 (0이면 바닥 타일 존재 여부만 검사)")]
        [SerializeField] private int _requiredGroundCategoryMask = 0;

        [Tooltip("설치할 경작지 타일의 HashedPK (TileMetaTable 키)")]
        [SerializeField] private ulong _plowedTileId;

        public override void Apply(BaseCharacter character, ItemRecord item, int[] effectValue = null)
        {
            if (character == null) return;

            if (!character.TryGetFeature(out CharacterTileChecker tileChecker))
            {
                LogHelper.LogWarning($"{nameof(CharacterTileChecker)}를 찾을 수 없습니다.");
                return;
            }

            ITileGridQuery query = tileChecker.GridQuery;
            ITileGridMutator mutator = tileChecker.GridMutator;

            if (query == null || mutator == null)
            {
                LogHelper.LogWarning("타일 시스템이 캐릭터에 주입되지 않았습니다.");
                return;
            }

            if (!tileChecker.HasCachedTargetCell)
            {
                LogHelper.LogWarning("캐싱된 타겟 셀 좌표가 없습니다.");
                return;
            }

            Vector2Int targetCell = tileChecker.CachedTargetCell;

            // 1. 기존 바닥 레이어(0)에 경작 가능한 땅이 존재하는지 검증
            if (!query.TryGetTileAtLayer(targetCell, _groundLayerIndex, out TileSnapshot groundTile))
            {
                return; // 허공
            }

            if (_requiredGroundCategoryMask != 0 && (groundTile.CategoryMask & _requiredGroundCategoryMask) == 0)
            {
                return; // 경작 불가능한 바닥 (돌길, 물 등)
            }

            // 2. 이미 경작지 레이어(1)가 덮여 있거나 그 위 레이어(장애물/작물 등)에 점유 타일이 있는지 검사
            if (query.TryGetTopTile(targetCell, out TileSnapshot topTile) && topTile.LayerIndex >= _plowedLayerIndex)
            {
                return;
            }

            // 3. 기존 바닥 타일은 유지한 채 상위 레이어(1)에 경작지 오토타일 설치
            // (실제 배치 레이어는 GridStorage 내부에서 _plowedTileId의 TileMetaTable 정보로 결정됨)
            if (mutator.PlaceTileWithRules(targetCell, _plowedTileId))
            {
                LogHelper.Log($"Hoe 사용 효과 적용: {targetCell} (Layer {_plowedLayerIndex}) 경작 완료");
            }
        }
    }
}
