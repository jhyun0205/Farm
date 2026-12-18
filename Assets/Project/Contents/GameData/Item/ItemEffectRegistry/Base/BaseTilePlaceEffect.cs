using CoreEngine.Helpers;
using CoreEngine.TileSystem.Contracts;
using Farm.Character;
using Farm.GameData.Tile;
using UnityEngine;

namespace Farm.GameData.Item
{
    /// <summary>
    /// 타일 설치 시 대상 셀의 기존 점유 상태를 검사하는 정책
    /// </summary>
    public enum TileOccupancyCheckMode : byte
    {
        /// <summary>대상 레이어 및 그 위 모든 레이어에 타일이 있으면 차단 (예: 괭이질, 길 깔기)</summary>
        TargetAndAbove = 0,

        /// <summary>대상 레이어 자체에 이미 타일이 있을 때만 차단, 상단 Object 무시 (예: 물주기, 비료)</summary>
        TargetLayerOnly = 1,

        /// <summary>점유 여부와 무관하게 덮어쓰기 허용 (동일 TileID 중복은 GridStorage가 처리)</summary>
        AllowOverwrite = 2
    }

    /// <summary>
    /// 그리드 타일을 설치하는 아이템 효과의 공통 파이프라인을 제공하는 추상 베이스 클래스
    /// </summary>
    public abstract class BaseTilePlaceEffect : ItemEffect
    {
        new protected const string MenuName = ItemEffect.MenuName + "TilePlaceEffect/";

        [Header("Tile Layer Settings")]
        [Tooltip("설치 조건을 검사할 기반 레이어 (유지 대상)")]
        [SerializeField] protected TileLayer _baseLayer = TileLayer.Ground;

        [Tooltip("새 타일을 설치할 대상 레이어 (TileMetaTable의 LayerIndex와 일치 필요)")]
        [SerializeField] protected TileLayer _targetLayer = TileLayer.Soil;

        [Header("Rule Settings")]
        [Tooltip("기반 타일이 만족해야 하는 카테고리 조건 (None이면 기반 타일 존재 여부만 검사)")]
        [SerializeField] protected TileCategory _requiredBaseCategory = TileCategory.None;

        [Tooltip("대상 레이어의 중복/상단 점유물 검사 방식")]
        [SerializeField] protected TileOccupancyCheckMode _occupancyCheckMode = TileOccupancyCheckMode.TargetAndAbove;

        public override void Apply(BaseCharacter character, ItemRecord item, int[] effectValue = null)
        {
            if (character == null) return;

            ulong tileId = ResolveTargetTileId(character, item, effectValue);
            if (tileId == 0)
            {
                LogHelper.LogWarning($"[{name}] 설치할 타일 ID가 설정되지 않았습니다.");
                return;
            }

            if (!character.TryGetFeature(out CharacterTileChecker tileChecker))
            {
                LogHelper.LogWarning($"[{name}] {nameof(CharacterTileChecker)}를 찾을 수 없습니다.");
                return;
            }

            ITileGridQuery query = tileChecker.GridQuery;
            ITileGridMutator mutator = tileChecker.GridMutator;

            if (query == null || mutator == null)
            {
                LogHelper.LogWarning($"[{name}] 타일 시스템이 캐릭터에 주입되지 않았습니다.");
                return;
            }

            if (!tileChecker.HasCachedTargetCell)
            {
                LogHelper.LogWarning($"[{name}] 캐싱된 타겟 셀 좌표가 없습니다.");
                return;
            }

            if (!CanApplyBeforePlace(character, item, effectValue)) return;

            Vector2Int targetCell = tileChecker.CachedTargetCell;
            if (TryPlaceAtCell(character, item, query, mutator, targetCell, tileId, effectValue))
            {
                OnTilePlaced(character, item, targetCell, tileId, effectValue);
            }
        }

        /// <summary>
        /// 단일 셀에 대한 기반 타일·카테고리·점유 조건 검증 및 규칙 타일 설치 실행
        /// (다중 타일 범위 확장 시 자식 클래스에서 셀별 반복 호출 가능)
        /// </summary>
        protected bool TryPlaceAtCell(
            BaseCharacter character,
            ItemRecord item,
            ITileGridQuery query,
            ITileGridMutator mutator,
            Vector2Int cell,
            ulong tileId,
            int[] effectValue)
        {
            byte baseLayerIndex = (byte)_baseLayer;
            byte targetLayerIndex = (byte)_targetLayer;

            // 1. 기반 레이어 타일 존재 및 카테고리 조건 검증
            if (!query.TryGetTileAtLayer(cell, baseLayerIndex, out TileSnapshot baseTile))
            {
                LogHelper.LogWarning($"[{name}] 기반 레이어({_baseLayer})에 타일이 없어 설치 불가: {cell}");
                return false;
            }

            int requiredMask = (int)_requiredBaseCategory;
            if (requiredMask != 0 && (baseTile.CategoryMask & requiredMask) == 0)
            {
                LogHelper.LogWarning($"[{name}] 기반 타일 카테고리({_requiredBaseCategory}) 불일치: {cell}");
                return false;
            }

            // 2. 정책에 따른 대상 레이어 점유 검증
            if (!CheckOccupancy(query, cell, targetLayerIndex))
            {
                return false;
            }

            // 3. 자식 클래스 고유 추가 검증 훅
            if (!CanPlaceAtCell(character, item, query, cell, baseTile, effectValue))
            {
                return false;
            }

            // 4. 규칙 타일 설치
            if (!mutator.PlaceTileWithRules(cell, tileId))
            {
                return false;
            }

            LogHelper.Log($"[{name}] 타일 설치 완료: {cell} (Layer {_targetLayer})");
            return true;
        }

        private bool CheckOccupancy(ITileGridQuery query, Vector2Int cell, byte targetLayerIndex)
        {
            switch (_occupancyCheckMode)
            {
                case TileOccupancyCheckMode.TargetAndAbove:
                    if (query.TryGetTopTile(cell, out TileSnapshot topTile) && topTile.LayerIndex >= targetLayerIndex)
                    {
                        LogHelper.LogWarning($"[{name}] 대상 레이어({_targetLayer}) 이상에 이미 점유 타일 존재: {cell}");
                        return false;
                    }
                    return true;

                case TileOccupancyCheckMode.TargetLayerOnly:
                    if (query.TryGetTileAtLayer(cell, targetLayerIndex, out _))
                    {
                        LogHelper.Log($"[{name}] 이미 대상 레이어({_targetLayer})에 타일 존재: {cell}");
                        return false;
                    }
                    return true;

                case TileOccupancyCheckMode.AllowOverwrite:
                default:
                    return true;
            }
        }

        /// <summary>설치할 타일의 해시 PK를 반환 (향후 FK/테이블 조회로 교체 지점)</summary>
        protected abstract ulong ResolveTargetTileId(BaseCharacter character, ItemRecord item, int[] effectValue);

        /// <summary>타일 설치 전 자원/스태미나/물 잔량 등 캐릭터 단위 선행 조건 검증 훅</summary>
        protected virtual bool CanApplyBeforePlace(BaseCharacter character, ItemRecord item, int[] effectValue) => true;

        /// <summary>특정 셀 단위 추가 검증 훅 (예: 특정 작물 상태 확인 등)</summary>
        protected virtual bool CanPlaceAtCell(
            BaseCharacter character,
            ItemRecord item,
            ITileGridQuery query,
            Vector2Int cell,
            in TileSnapshot baseTile,
            int[] effectValue) => true;

        /// <summary>타일 설치 성공 직후 후처리 훅 (예: 스태미나/물 소모, 아이템 차감, VFX/SFX)</summary>
        protected virtual void OnTilePlaced(
            BaseCharacter character,
            ItemRecord item,
            Vector2Int cell,
            ulong tileId,
            int[] effectValue)
        { }
    }
}
