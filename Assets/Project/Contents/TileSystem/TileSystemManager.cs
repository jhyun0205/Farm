using System;
using System.Collections;
using CoreEngine;
using CoreEngine.EventBus;
using CoreEngine.GameData;
using CoreEngine.Helpers;
using CoreEngine.TileSystem.Grid;
using Farm.Character;
using Farm.GameData.Tile;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Farm.Systems.TileContent
{
    /// <summary>
    /// 씬에 분리 배치된 초기 타일맵과 논리 TileMetaRecord를 연결하기 위한 매핑 구조체
    /// </summary>
    [Serializable]
    public struct InitialTilemapBinding
    {
        [Tooltip("초기 논리 데이터를 스캔할 씬의 타일맵 (에디터에 미리 그려둔 타일맵만 등록)")]
        public Tilemap Tilemap;

        [Tooltip("해당 타일맵에 타일이 존재하는 셀에 일괄 등록할 TileMetaTable 레코드")]
        public ForeignKey<TileMetaRecord, TileMetaTable> TileFK;
    }

    /// <summary>
    /// 다중 레이어 GridStorage, 데이터 공급자, 렌더러를 총괄하고
    /// 제어권을 요청한 PlayableCharacter에 타일 시스템을 주입하는 씬 매니저
    /// </summary>
    public class TileSystemManager : BaseManager
    {
        [Header("Grid Settings")]
        [SerializeField] private bool _autoSyncBoundsFromTilemaps = true;
        [SerializeField] private Vector2Int _gridOrigin = new Vector2Int(-50, -50);
        [SerializeField] private Vector2Int _gridSize = new Vector2Int(100, 100);
        [SerializeField] private Vector3 _worldOrigin = Vector3.zero;
        [SerializeField] private Vector2 _cellSize = Vector2.one;
        [SerializeField] private byte _layerCount = 3; // 0: Ground, 1: Plowed, 2: Object

        [Header("Scene References")]
        [SerializeField] private TileGridRenderer _gridRenderer;

        [Header("Initial Tilemap Bake (Separated Tilemaps)")]
        [Tooltip("에디터에 미리 배치된 초기 타일맵 목록 (배열 뒤쪽 항목이 동일 셀/레이어에 겹칠 경우 덮어씀)")]
        [SerializeField] private InitialTilemapBinding[] _initialTilemaps;

        private TileDataProvider _dataProvider;
        private GridStorage _gridStorage;
        private CharacterTileChecker _pendingTileChecker;

        public GridStorage GridStorage => _gridStorage;
        public TileDataProvider DataProvider => _dataProvider;

        private void OnEnable()
        {
            EventBus<CharacterRequestEvent>.Subscribe(OnCharacterRequest);
        }

        private void OnDisable()
        {
            EventBus<CharacterRequestEvent>.Unsubscribe(OnCharacterRequest);
        }

        protected override IEnumerator OnInitialize()
        {
            InitializeTileSystem();
            yield break;
        }

        public override void OnExit()
        {
            base.OnExit();
            _pendingTileChecker = null;
            _gridStorage?.ClearAll();
            _gridStorage = null;
            _dataProvider = null;
        }

        public void InitializeTileSystem()
        {
            _dataProvider = new TileDataProvider();

            if (_autoSyncBoundsFromTilemaps)
            {
                SyncGridBoundsFromInitialTilemaps();
            }

            _gridStorage = new GridStorage(
                width: _gridSize.x,
                height: _gridSize.y,
                layerCount: _layerCount,
                origin: _gridOrigin,
                dataProvider: _dataProvider,
                worldOrigin: _worldOrigin,
                cellSize: _cellSize);

            if (_gridRenderer != null)
            {
                _gridRenderer.Initialize(_dataProvider);
            }

            BakeInitialTilemaps();

            if (_pendingTileChecker != null)
            {
                _pendingTileChecker.InjectTileSystem(_gridStorage, _gridStorage, _dataProvider);
                _pendingTileChecker = null;
            }
        }

        private void SyncGridBoundsFromInitialTilemaps()
        {
            if (_initialTilemaps == null || _initialTilemaps.Length == 0) return;

            bool hasValidBounds = false;
            bool hasLayoutGrid = false;
            int minX = int.MaxValue;
            int minY = int.MaxValue;
            int maxX = int.MinValue;
            int maxY = int.MinValue;

            for (int i = 0; i < _initialTilemaps.Length; i++)
            {
                Tilemap tilemap = _initialTilemaps[i].Tilemap;
                if (tilemap == null) continue;

                tilemap.CompressBounds();
                BoundsInt bounds = tilemap.cellBounds;

                if (bounds.size.x > 0 && bounds.size.y > 0)
                {
                    if (bounds.xMin < minX) minX = bounds.xMin;
                    if (bounds.yMin < minY) minY = bounds.yMin;
                    if (bounds.xMax > maxX) maxX = bounds.xMax;
                    if (bounds.yMax > maxY) maxY = bounds.yMax;
                    hasValidBounds = true;
                }

                if (!hasLayoutGrid && tilemap.layoutGrid != null)
                {
                    GridLayout grid = tilemap.layoutGrid;
                    _worldOrigin = grid.transform.position;
                    _cellSize = new Vector2(grid.cellSize.x, grid.cellSize.y);
                    hasLayoutGrid = true;
                }
            }

            if (hasValidBounds)
            {
                _gridOrigin = new Vector2Int(minX, minY);
                _gridSize = new Vector2Int(maxX - minX, maxY - minY);
            }
        }

        private void BakeInitialTilemaps()
        {
            if (_initialTilemaps == null || _initialTilemaps.Length == 0)
            {
                LogHelper.LogWarning("[TileSystemManager] InitialTilemaps가 비어 있어 초기 타일을 등록하지 않았습니다.");
                return;
            }

            int totalRegistered = 0;

            for (int i = 0; i < _initialTilemaps.Length; i++)
            {
                InitialTilemapBinding binding = _initialTilemaps[i];
                if (binding.Tilemap == null) continue;

                // ForeignKey가 class인 경우 binding.TileFK?.TargetHashedPK ?? 0UL 형태로 사용
                ulong tileId = binding.TileFK.TargetHashedPK;
                if (tileId == 0)
                {
                    LogHelper.LogWarning(
                        $"[TileSystemManager] '{binding.Tilemap.name}'의 TileFK가 비어 있어(TargetHashedPK == 0) 스캔을 건너뜁니다. " +
                        $"초기 바닥 타일맵이라면 TileFK를 지정하고, 런타임 전용 빈 타일맵이라면 InitialTilemaps에서 제거하세요.");
                    continue;
                }

                BoundsInt bounds = binding.Tilemap.cellBounds;
                int scannedTileCount = 0;
                int registeredCount = 0;

                foreach (Vector3Int pos in bounds.allPositionsWithin)
                {
                    if (!binding.Tilemap.HasTile(pos)) continue;

                    scannedTileCount++;
                    if (_gridStorage.SetInitialTile(new Vector2Int(pos.x, pos.y), tileId))
                    {
                        registeredCount++;
                    }
                }

                totalRegistered += registeredCount;

                if (scannedTileCount > 0 && registeredCount == 0)
                {
                    LogHelper.LogWarning(
                        $"[TileSystemManager] '{binding.Tilemap.name}'에서 {scannedTileCount}개 타일을 찾았으나 0개 등록됨. " +
                        $"TileMetaTable 로드 시점, TileFK({tileId}), LayerIndex 범위를 확인하세요.");
                }
            }

            if (totalRegistered > 0)
            {
                _gridStorage.RecalculateAllMasksSilent();
            }

            LogHelper.Log($"[TileSystemManager] 초기 타일맵 스캔 완료: 총 {totalRegistered}개 셀 등록 (Origin={_gridOrigin}, Size={_gridSize})");
        }

        private void OnCharacterRequest(CharacterRequestEvent evt)
        {
            if (evt.requester == null) return;

            if (evt.Request == CharacterRequest.RequestControl)
            {
                if (evt.requester.TryGetFeature(out CharacterTileChecker tileChecker))
                {
                    if (_gridStorage != null && _dataProvider != null)
                    {
                        tileChecker.InjectTileSystem(_gridStorage, _gridStorage, _dataProvider);
                        _pendingTileChecker = null;
                    }
                    else
                    {
                        _pendingTileChecker = tileChecker;
                    }
                }
            }
        }
    }
}
