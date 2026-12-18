using CoreEngine.GameData;
using CoreEngine.Helpers;
using CoreEngine.TileSystem.Contracts;
using Farm.Character;
using Farm.GameData.Tile;
using UnityEngine;

namespace Farm.GameData.Item.Hoe
{
    [CreateAssetMenu(fileName = "OnHoeUsed", menuName = MenuName + "OnHoeUsed")]
    public class OnHoeUsed : ItemEffect
    {
        [Header("Tile Layer Settings")]
        [Tooltip("기존 바닥 타일이 위치한 레이어 (유지 대상)")]
        [SerializeField] private TileLayer _groundLayer = TileLayer.Ground;

        [Tooltip("경작지 타일을 새로 덮어씌울 상위 레이어 (TileMetaTable의 경작지 레이어와 일치 필요)")]
        [SerializeField] private TileLayer _plowedLayer = TileLayer.Plowed;

        [Header("Rule Settings")]
        [Tooltip("경작 가능한 바닥 타일의 카테고리 조건 (None이면 바닥 타일 존재 여부만 검사)")]
        [SerializeField] private TileCategory _requiredGroundCategory = TileCategory.Farmable;

        [Tooltip("설치할 경작지 타일 레코드 (TileMetaTable)")]
        [SerializeField] private ForeignKey<TileMetaRecord, TileMetaTable> _plowedTileFK;

        public override void Apply(BaseCharacter character, ItemRecord item, int[] effectValue = null)
        {
            if (character == null) return;

            // ForeignKey가 class인 경우 _plowedTileFK?.TargetHashedPK ?? 0UL 형태로 사용
            ulong plowedTileId = _plowedTileFK.TargetHashedPK;
            if (plowedTileId == 0)
            {
                LogHelper.LogWarning($"[{name}] 설치할 경작지 타일(_plowedTileFK)이 설정되지 않았습니다.");
                return;
            }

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
            byte groundLayerIndex = (byte)_groundLayer;
            byte plowedLayerIndex = (byte)_plowedLayer;

            // 1. 기존 바닥 레이어(Ground)에 경작 가능한 땅이 존재하는지 검증
            if (!query.TryGetTileAtLayer(targetCell, groundLayerIndex, out TileSnapshot groundTile))
            {
                LogHelper.LogWarning("허공에 경작 시도");
                return;
            }

            int requiredMask = (int)_requiredGroundCategory;
            if (requiredMask != 0 && (groundTile.CategoryMask & requiredMask) == 0)
            {
                LogHelper.LogWarning("경작 불가능한 바닥 (돌길, 물 등)에 경작 시도");
                return;
            }

            // 2. 이미 경작지 레이어(Plowed)가 덮여 있거나 그 위 레이어(Object 등)에 점유 타일이 있는지 검사
            if (query.TryGetTopTile(targetCell, out TileSnapshot topTile) && topTile.LayerIndex >= plowedLayerIndex)
            {
                LogHelper.LogWarning("이미 경작지가 설치되었거나 상단 점유물이 있는 위치에 경작 시도");
                return;
            }

            // 3. 기존 바닥 타일은 유지한 채 상위 레이어(Plowed)에 경작지 오토타일 설치
            // (실제 배치 레이어는 GridStorage 내부에서 plowedTileId의 TileMetaTable 정보로 결정됨)
            if (mutator.PlaceTileWithRules(targetCell, plowedTileId))
            {
                LogHelper.Log($"Hoe 사용 효과 적용: {targetCell} (Layer {_plowedLayer}) 경작 완료");
            }
        }
    }
}
