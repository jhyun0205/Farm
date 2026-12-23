using System.Collections;
using System.Collections.Generic;
using CoreEngine;
using CoreEngine.EventBus;
using CoreEngine.Facades;
using CoreEngine.GameData;
using CoreEngine.Helpers;
using CoreEngine.TileSystem.Contracts;
using Farm.GameData.Crop;
using Farm.GameData.Tile;
using Farm.GameLogic.Time;
using Farm.Pool;
using Farm.Systems.TileContent;
using UnityEngine;

namespace Farm.Crop
{
    public class CropManager : BaseManager
    {
        [Header("Growth Rule Settings")]
        [SerializeField] private CropGrowthRuleConfig _growthRule = CropGrowthRuleConfig.Default;

        [Header("Tile Layer Settings")]
        [SerializeField] private TileLayer _wetSoilLayer = TileLayer.WetSoil;
        [SerializeField] private TileLayer _objectLayer = TileLayer.Object;

        private readonly TableHandler<CropTable, CropRecord> _cropTableHandler = new();
        private readonly SaveDataRepository<CropInstance, CropRecord, CropRuntimeData> _repository = new();

        private readonly Dictionary<Vector2Int, CropInstance> _crops = new();
        private readonly Dictionary<Vector2Int, CropInstanceViewer> _viewers = new();

        private ObjectPoolManager _poolManager;
        private TileSystemManager _tileSystemManager;
        private ITileGridQuery _injectedQuery;
        private ITileGridMutator _injectedMutator;

        // CropManager 자신이 Object 레이어를 제거할 때 TileChangedEvent 재진입 방지
        private bool _isInternalRemoval;

        private ObjectPoolManager PoolManager => _poolManager ??= CoreFacade.GetManager<ObjectPoolManager>();
        private TileSystemManager TileSystemManager => _tileSystemManager ??= CoreFacade.GetManager<TileSystemManager>();

        // 수동 주입이 있으면 우선 사용하고, 없으면 TileSystemManager의 최신 인스턴스를 초기화 순서와 무관하게 조회
        private ITileGridQuery GridQuery => _injectedQuery ?? (TileSystemManager != null ? TileSystemManager.GridStorage : null);
        private ITileGridMutator GridMutator => _injectedMutator ?? (TileSystemManager != null ? TileSystemManager.GridStorage : null);

        protected override void OnEnable()
        {
            base.OnEnable();
            EventBus<GameHourPassedEvent>.Subscribe(OnGameHourPassed);
            EventBus<TileChangedEvent>.Subscribe(OnTileChanged);
            EventBus<TileLayerClearedEvent>.Subscribe(OnTileLayerCleared);
        }

        protected override void OnDisable()
        {
            EventBus<GameHourPassedEvent>.Unsubscribe(OnGameHourPassed);
            EventBus<TileChangedEvent>.Unsubscribe(OnTileChanged);
            EventBus<TileLayerClearedEvent>.Unsubscribe(OnTileLayerCleared);
            base.OnDisable();
        }

        protected override IEnumerator OnInitialize()
        {
            yield return base.OnInitialize();
            _poolManager = CoreFacade.GetManager<ObjectPoolManager>();
            _tileSystemManager = CoreFacade.GetManager<TileSystemManager>();
        }

        public override void OnExit()
        {
            foreach (CropInstanceViewer viewer in _viewers.Values)
            {
                if (viewer != null)
                {
                    viewer.Disconnect();
                }
            }

            _viewers.Clear();
            _crops.Clear();
            _injectedQuery = null;
            _injectedMutator = null;
            _tileSystemManager = null;
            _poolManager = null;

            base.OnExit();
        }

        /// <summary>테스트 또는 다중 그리드 환경에서 타일 시스템을 명시적으로 주입할 때 사용</summary>
        public void BindTileSystem(ITileGridQuery gridQuery, ITileGridMutator gridMutator)
        {
            _injectedQuery = gridQuery;
            _injectedMutator = gridMutator;
        }

        public bool HasCrop(Vector2Int cellPos) => _crops.ContainsKey(cellPos);

        public bool TryGetCrop(Vector2Int cellPos, out CropInstance crop) => _crops.TryGetValue(cellPos, out crop);

        public bool RegisterPlantedCrop(Vector2Int cellPos, CropRecord record)
        {
            if (record == null || _crops.ContainsKey(cellPos))
            {
                LogHelper.LogWarning($"[CropManager] 작물 등록 실패: cell={cellPos}");
                return false;
            }

            CropInstance instance = new(record, cellPos);
            _crops.Add(cellPos, instance);
            _repository.Add(instance);

            SpawnAndBindViewer(cellPos, instance);
            return true;
        }

        public CropHarvestResult TryHarvest(Vector2Int cellPos)
        {
            if (!_crops.TryGetValue(cellPos, out CropInstance instance))
            {
                return default;
            }

            if (instance.State == CropGrowthState.Growing)
            {
                return default;
            }

            bool wasRotten = instance.IsRotten;
            CropRecord record = instance.Record;
            // TODO: 추후 record.SeasonMulFK + instance.RuntimeData.seasonMulIndex 기반 계절 배율 적용
            int yieldCount = wasRotten ? 0 : record.DefaultYieldCount;

            RemoveCropInternal(cellPos, removeTileOccupancy: true);
            return new CropHarvestResult(true, wasRotten, record, yieldCount);
        }

        public bool TryCutCrop(Vector2Int cellPos, out CropCutResult result)
        {
            if (!_crops.TryGetValue(cellPos, out CropInstance instance))
            {
                result = default;
                return false;
            }

            CropGrowthState prevState = instance.State;
            CropRecord record = instance.Record;
            Vector3 dropWorldPos = ResolveWorldCenter(cellPos);

            // 성숙 상태일 때만 수확량 산출, 덜 자람/썩음은 0 (단순 파괴)
            // TODO: 추후 record.SeasonMulFK 기반 계절 배율 적용
            int yieldCount = prevState == CropGrowthState.Mature ? record.DefaultYieldCount : 0;

            RemoveCropInternal(cellPos, removeTileOccupancy: true);
            result = new CropCutResult(true, prevState, record, yieldCount, dropWorldPos);
            return true;
        }

        public bool RemoveCrop(Vector2Int cellPos, bool removeTileOccupancy = true)
        {
            return RemoveCropInternal(cellPos, removeTileOccupancy);
        }

        public void LoadSavedCrops(ulong cropOccupancyTileId)
        {
            ClearAllViewersAndRuntime(clearRepository: false);

            List<CropInstance> loaded = _repository.Load(
                _cropTableHandler,
                (record, runtimeData) => new CropInstance(record, runtimeData));

            ITileGridMutator mutator = GridMutator;

            for (int i = 0; i < loaded.Count; i++)
            {
                CropInstance instance = loaded[i];
                Vector2Int cell = instance.CellPos;

                if (_crops.ContainsKey(cell)) continue;

                _crops.Add(cell, instance);

                if (cropOccupancyTileId != 0 && mutator != null)
                {
                    mutator.PlaceTileWithRules(cell, cropOccupancyTileId);
                }

                SpawnAndBindViewer(cell, instance);
            }
        }

        public void SaveCrops() => _repository.Save();

        private void OnGameHourPassed(GameHourPassedEvent evt)
        {
            if (evt.DeltaHours <= 0 || _crops.Count == 0) return;

            ITileGridQuery query = GridQuery;
            byte wetLayerIndex = (byte)_wetSoilLayer;

            foreach (KeyValuePair<Vector2Int, CropInstance> pair in _crops)
            {
                CropInstance crop = pair.Value;
                if (crop.IsRotten) continue;

                bool isWet = query != null &&
                             query.TryGetTileAtLayer(pair.Key, wetLayerIndex, out _);

                crop.AdvanceHours(evt.DeltaHours, isWet, in _growthRule);
            }
        }

        private void OnTileChanged(TileChangedEvent evt)
        {
            if (_isInternalRemoval) return;

            if (evt.LayerIndex == (byte)_objectLayer && evt.TileId == 0 && _crops.ContainsKey(evt.CellPos))
            {
                RemoveCropInternal(evt.CellPos, removeTileOccupancy: false);
            }
        }

        private void OnTileLayerCleared(TileLayerClearedEvent evt)
        {
            if (evt.LayerIndex == (byte)_objectLayer && _crops.Count > 0)
            {
                ClearAllViewersAndRuntime(clearRepository: true);
            }
        }

        private bool RemoveCropInternal(Vector2Int cellPos, bool removeTileOccupancy)
        {
            if (!_crops.TryGetValue(cellPos, out CropInstance instance))
            {
                return false;
            }

            _crops.Remove(cellPos);
            _repository.Remove(instance);
            DespawnViewer(cellPos);

            ITileGridMutator mutator = GridMutator;
            if (removeTileOccupancy && mutator != null)
            {
                _isInternalRemoval = true;
                try
                {
                    mutator.RemoveTileWithRules(cellPos, (byte)_objectLayer);
                }
                finally
                {
                    _isInternalRemoval = false;
                }
            }

            return true;
        }

        private void SpawnAndBindViewer(Vector2Int cellPos, CropInstance instance)
        {
            if (PoolManager == null) return;

            Vector3 worldPos = ResolveWorldCenter(cellPos);
            var spawned = PoolManager.Spawn2D(
                ObjectPoolType.Crop,
                new Vector2(worldPos.x, worldPos.y),
                Quaternion.identity);

            if (spawned is CropInstanceViewer viewer)
            {
                viewer.Connect(instance);
                _viewers[cellPos] = viewer;
            }
            else
            {
                LogHelper.LogWarning($"[CropManager] ObjectPoolType.Crop 프리팹에 {nameof(CropInstanceViewer)}가 없습니다.");
                if (spawned != null)
                {
                    ReleasePoolable(spawned);
                }
            }
        }

        private void DespawnViewer(Vector2Int cellPos)
        {
            if (!_viewers.TryGetValue(cellPos, out CropInstanceViewer viewer)) return;

            _viewers.Remove(cellPos);
            ReleaseViewer(viewer);
        }

        private void ClearAllViewersAndRuntime(bool clearRepository)
        {
            foreach (CropInstanceViewer viewer in _viewers.Values)
            {
                ReleaseViewer(viewer);
            }

            _viewers.Clear();
            _crops.Clear();

            if (clearRepository)
            {
                _repository.Clear();
            }
        }

        private void ReleaseViewer(CropInstanceViewer viewer)
        {
            if (viewer == null) return;

            // 씬 종료 중 Releaser.Release가 조기 반환되더라도 이벤트 구독을 확실히 해제
            viewer.Disconnect();
            ReleasePoolable(viewer);
        }

        private void ReleasePoolable(CoreEngine.Pool.IPoolable poolable)
        {
            if (poolable.Releaser != null)
            {
                poolable.Releaser.Release(poolable);
            }
            else
            {
                PoolManager?.Release(ObjectPoolType.Crop, poolable);
            }
        }

        private Vector3 ResolveWorldCenter(Vector2Int cellPos)
        {
            ITileGridQuery query = GridQuery;
            if (query != null)
            {
                return query.CellToWorldCenter(cellPos);
            }

            return new Vector3(cellPos.x + 0.5f, cellPos.y + 0.5f, 0f);
        }
    }
}
