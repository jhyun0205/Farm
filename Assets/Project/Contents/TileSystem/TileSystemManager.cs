using CoreEngine.EventBus;
using CoreEngine.TileSystem.Grid;
using Farm.Character;
using Farm.GameData.Tile;
using UnityEngine;

namespace Farm.Systems.TileContent
{
    /// <summary>
    /// 다중 레이어 GridStorage, 데이터 공급자, 렌더러를 총괄하고
    /// 제어권을 요청한 PlayableCharacter에 타일 시스템을 주입하는 씬 매니저
    /// </summary>
    public class TileSystemManager : MonoBehaviour
    {
        [Header("Grid Settings")]
        [SerializeField] private Vector2Int _gridOrigin = new Vector2Int(-50, -50);
        [SerializeField] private Vector2Int _gridSize = new Vector2Int(100, 100);
        [SerializeField] private Vector3 _worldOrigin = Vector3.zero;
        [SerializeField] private Vector2 _cellSize = Vector2.one;
        [SerializeField] private byte _layerCount = 3; // 0: 바닥(Ground), 1: 경작지(Plowed), 2: 상단 장애물/작물

        [Header("Scene References")]
        [SerializeField] private TileGridRenderer _gridRenderer;

        private TileDataProvider _dataProvider;
        private GridStorage _gridStorage;

        public GridStorage GridStorage => _gridStorage;
        public TileDataProvider DataProvider => _dataProvider;

        private void Awake()
        {
            // TODO: 프로젝트의 매니저 초기화 파이프라인(IScenedManager 등)이 있다면 Awake 대신 Initialize로 이동
            InitializeTileSystem();
        }

        private void OnEnable()
        {
            EventBus<CharacterRequestEvent>.Subscribe(OnCharacterRequest);
        }

        private void OnDisable()
        {
            EventBus<CharacterRequestEvent>.Unsubscribe(OnCharacterRequest);
        }

        public void InitializeTileSystem()
        {
            _dataProvider = new TileDataProvider();
            // 프로젝트의 실제 GridStorage 생성자 시그니처에 맞춰 인자 조정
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

            // TODO: 씬 시작 시 기존에 배치된 Ground Tilemap(레이어 0)을 스캔하여
            // _gridStorage에 초기 바닥 데이터를 등록하거나 세이브 데이터 로드
        }

        private void OnCharacterRequest(CharacterRequestEvent evt)
        {
            if (evt.requester == null) return;

            if (evt.Request == CharacterRequest.RequestControl)
            {
                if (evt.requester.TryGetFeature(out CharacterTileChecker tileChecker))
                {
                    tileChecker.InjectTileSystem(_gridStorage, _gridStorage, _dataProvider);
                }
            }
        }
    }
}
