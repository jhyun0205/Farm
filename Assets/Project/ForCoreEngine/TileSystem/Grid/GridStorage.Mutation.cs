using System;
using CoreEngine.EventBus;
using CoreEngine.TileSystem.Contracts;
using CoreEngine.TileSystem.Math;
using UnityEngine;

namespace CoreEngine.TileSystem.Grid
{
    public sealed partial class GridStorage : ITileGridMutator
    {
        private readonly TileChangedEvent[] _changeBuffer = new TileChangedEvent[9];

        public bool PlaceTileWithRules(Vector2Int cellPos, ulong tileId)
        {
            if (tileId == 0 || !TryGetFlatIndex(cellPos, out int centerFlatIndex))
            {
                return false;
            }

            if (!_dataProvider.TryGetTileCreationInfo(tileId, out TileCreationInfo info))
            {
                return false;
            }

            byte layerIndex = info.LayerIndex;
            if (layerIndex >= _layerCount)
            {
                return false;
            }

            InternalTileCell[] layerArray = _layerCells[layerIndex];
            ref InternalTileCell targetCell = ref layerArray[centerFlatIndex];

            // 1단계: 중복 설치 차단
            if (targetCell.TileID == tileId)
            {
                return false;
            }

            // 2단계: 데이터 선반영
            targetCell.Set(in info, 0);

            // 3단계 & 4단계: 주변 3x3(1-Depth) 마스크 재산출 및 이벤트 발행
            Recalculate3x3AndPublish(cellPos, layerIndex, layerArray);
            return true;
        }

        public bool ApplyTileWork(Vector2Int cellPos, byte layerIndex, int workAmount, out bool isCompleted)
        {
            isCompleted = false;

            if (workAmount <= 0 || layerIndex >= _layerCount || !TryGetFlatIndex(cellPos, out int flatIndex))
            {
                return false;
            }

            InternalTileCell[] layerArray = _layerCells[layerIndex];
            ref InternalTileCell targetCell = ref layerArray[flatIndex];

            if (targetCell.IsEmpty)
            {
                return false;
            }

            targetCell.CurrentDurability -= workAmount;

            // 내구도가 아직 남아있으면 작업 진행 성공만 반환 (타일 형태 변화 없음)
            if (targetCell.CurrentDurability > 0)
            {
                return true;
            }

            // 내구도가 0 이하가 되어 파괴(작업 완료)된 경우: 셀 비우기 후 주변 3x3 마스크 갱신 및 이벤트 발행
            isCompleted = true;
            targetCell.Clear();
            Recalculate3x3AndPublish(cellPos, layerIndex, layerArray);
            return true;
        }

        public bool RemoveTileWithRules(Vector2Int cellPos, byte layerIndex)
        {
            if (layerIndex >= _layerCount || !TryGetFlatIndex(cellPos, out int centerFlatIndex))
            {
                return false;
            }

            InternalTileCell[] layerArray = _layerCells[layerIndex];
            ref InternalTileCell targetCell = ref layerArray[centerFlatIndex];

            if (targetCell.IsEmpty)
            {
                return false;
            }

            targetCell.Clear();
            Recalculate3x3AndPublish(cellPos, layerIndex, layerArray);
            return true;
        }

        public void ClearLayer(byte layerIndex)
        {
            if (layerIndex >= _layerCount)
            {
                return;
            }

            InternalTileCell[] layerArray = _layerCells[layerIndex];
            if (layerArray == null)
            {
                return;
            }

            Array.Clear(layerArray, 0, layerArray.Length);
            PublishTileLayerCleared(new TileLayerClearedEvent(layerIndex));
        }

        private void Recalculate3x3AndPublish(Vector2Int centerPos, byte layerIndex, InternalTileCell[] layerArray)
        {
            int changedCount = 0;

            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    Vector2Int currentPos = new Vector2Int(centerPos.x + dx, centerPos.y + dy);
                    if (!TryGetFlatIndex(currentPos, out int currentFlatIndex))
                    {
                        continue;
                    }

                    bool isCenter = dx == 0 && dy == 0;
                    ref InternalTileCell currentCell = ref layerArray[currentFlatIndex];

                    if (currentCell.IsEmpty)
                    {
                        // 중심 타일이 파괴되어 비워진 경우 tileId = 0 이벤트 기록
                        if (isCenter)
                        {
                            _changeBuffer[changedCount++] = new TileChangedEvent(currentPos, layerIndex, 0UL, 0);
                        }
                        continue;
                    }

                    byte newMaskIndex = ComputeCellMaskIndex(currentPos, in currentCell, layerArray);
                    bool maskChanged = currentCell.MaskIndex != newMaskIndex;

                    if (maskChanged)
                    {
                        currentCell.MaskIndex = newMaskIndex;
                    }

                    if (isCenter || maskChanged)
                    {
                        _changeBuffer[changedCount++] = new TileChangedEvent(
                            currentPos,
                            layerIndex,
                            currentCell.TileID,
                            currentCell.MaskIndex);
                    }
                }
            }

            for (int i = 0; i < changedCount; i++)
            {
                PublishTileChanged(in _changeBuffer[i]);
            }
        }

        private void PublishTileChanged(in TileChangedEvent evt)
        {
            EventBus<TileChangedEvent>.Publish(evt);
        }

        private void PublishTileLayerCleared(in TileLayerClearedEvent evt)
        {
            EventBus<TileLayerClearedEvent>.Publish(evt);
        }

        private byte ComputeCellMaskIndex(
            Vector2Int cellPos,
            in InternalTileCell centerCell,
            InternalTileCell[] layerArray)
        {
            if (centerCell.RuleType == BitmaskRuleType.None)
            {
                return 0;
            }

            byte rawMask = 0;

            for (int i = 0; i < TileDirections.Clockwise8.Length; i++)
            {
                if (centerCell.RuleType == BitmaskRuleType.Cardinal4 && (i & 1) != 0)
                {
                    continue;
                }

                Vector2Int neighborPos = cellPos + TileDirections.Clockwise8[i];
                if (!TryGetFlatIndex(neighborPos, out int neighborFlatIndex))
                {
                    continue;
                }

                ref readonly InternalTileCell neighborCell = ref layerArray[neighborFlatIndex];
                if (AreTilesConnected(in centerCell, in neighborCell))
                {
                    rawMask |= (byte)(1 << i);
                }
            }

            return TileBitmaskCalculator.ComputeMaskIndex(centerCell.RuleType, rawMask);
        }

        private static bool AreTilesConnected(in InternalTileCell a, in InternalTileCell b)
        {
            if (b.IsEmpty)
            {
                return false;
            }

            if (a.TileID == b.TileID)
            {
                return true;
            }

            return a.ConnectGroupID != 0 && a.ConnectGroupID == b.ConnectGroupID;
        }

        /// <summary>
        /// 씬 초기 타일맵 스캔 및 세이브 데이터 로드 시 이벤트 발행 없이 셀 데이터를 직접 등록합니다.
        /// </summary>
        public bool SetInitialTile(Vector2Int cellPos, ulong tileId, byte maskIndex = 0)
        {
            if (tileId == 0 || !TryGetFlatIndex(cellPos, out int flatIndex)) return false;
            if (!_dataProvider.TryGetTileCreationInfo(tileId, out TileCreationInfo info)) return false;
            if (info.LayerIndex >= _layerCount) return false;

            ref InternalTileCell cell = ref _layerCells[info.LayerIndex][flatIndex];
            cell.Set(in info, maskIndex);
            return true;
        }

        /// <summary>
        /// 초기 스캔/로드 완료 후 변경 이벤트를 발행하지 않고 지정 레이어의 오토타일 마스크만 메모리 상에서 동기화합니다.
        /// </summary>
        public void RecalculateLayerMasksSilent(byte layerIndex)
        {
            if (layerIndex >= _layerCount) return;

            InternalTileCell[] layerArray = _layerCells[layerIndex];

            for (int localY = 0; localY < _height; localY++)
            {
                int rowOffset = localY * _width;
                int cellY = _origin.y + localY;

                for (int localX = 0; localX < _width; localX++)
                {
                    ref InternalTileCell cell = ref layerArray[rowOffset + localX];
                    if (cell.IsEmpty || cell.RuleType == BitmaskRuleType.None) continue;

                    Vector2Int cellPos = new Vector2Int(_origin.x + localX, cellY);
                    cell.MaskIndex = ComputeCellMaskIndex(cellPos, in cell, layerArray);
                }
            }
        }

        /// <summary>
        /// 모든 레이어에 대해 이벤트 발행 없이 초기 마스크 인덱스를 일괄 동기화합니다.
        /// </summary>
        public void RecalculateAllMasksSilent()
        {
            for (byte layer = 0; layer < _layerCount; layer++)
            {
                RecalculateLayerMasksSilent(layer);
            }
        }
    }
}
