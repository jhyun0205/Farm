using System.Collections;
using System.Collections.Generic;
using CoreEngine;
using CoreEngine.EventBus;
using CoreEngine.Facades;
using CoreEngine.Helpers;
using CoreEngine.Pool;
using CoreEngine.TimeSystem;
using Farm.GameData.Item;
using Farm.Pool;
using UnityEngine;

namespace Farm.WorldItem
{
    public class WorldDropItemManager : BaseManager, ITickable
    {
        [Header("Pickup Motion Settings")]
        [Tooltip("아이템이 캐릭터 origin까지 이동하는 시간 (n초)")]
        [SerializeField] private float _attractDuration = 0.35f;

        [Tooltip("도착 후 Shade Out 연출 지속 시간")]
        [SerializeField] private float _shadeOutDuration = 0.15f;

        [Tooltip("획득 실패 시 캐릭터 발밑에 겹치지 않도록 주는 소량 랜덤 오프셋 반경 (0이면 정확히 origin)")]
        [SerializeField] private float _failDropScatterRadius = 0.15f;

        public TickGroup TickGroup => TickGroup.Controller;

        private readonly List<WorldDropItemData> _drops = new();
        private readonly Dictionary<int, WorldDropItemViewer> _viewers = new();

        private ObjectPoolManager _poolManager;
        private int _nextDropId = 1;

        private ObjectPoolManager PoolManager => _poolManager ??= CoreFacade.GetManager<ObjectPoolManager>();

        protected override IEnumerator OnInitialize()
        {
            yield return base.OnInitialize();
            _poolManager = CoreFacade.GetManager<ObjectPoolManager>();
        }

        public override void OnExit()
        {
            foreach (WorldDropItemViewer viewer in _viewers.Values)
            {
                if (viewer != null)
                {
                    viewer.Disconnect();
                }
            }

            _viewers.Clear();
            _drops.Clear();
            _poolManager = null;

            base.OnExit();
        }

        /// <summary>
        /// 지정 월드 좌표에 1개 이미지 + 수량 데이터를 가진 드롭 아이템 생성
        /// </summary>
        public WorldDropItemData SpawnDrop(ItemRecord record, int amount, Vector3 worldPos)
        {
            if (record == null || amount <= 0) return null;

            Vector2 pos2D = new(worldPos.x, worldPos.y);
            WorldDropItemData data = new(_nextDropId++, record, amount, pos2D);
            _drops.Add(data);

            SpawnAndBindViewer(data);
            return data;
        }

        /// <summary>
        /// 마우스 우클릭(특수키) 시 collector의 r 범위 내 모든 Idle 아이템을 자동 줍기 시작
        /// </summary>
        public int TriggerCollectInRange(IItemCollector collector)
        {
            if (collector == null || _drops.Count == 0) return 0;

            Vector2 origin = collector.PickupOrigin;
            float radius = Mathf.Max(0f, collector.PickupRadius);
            float radiusSqr = radius * radius;
            int triggeredCount = 0;

            for (int i = 0; i < _drops.Count; i++)
            {
                WorldDropItemData drop = _drops[i];
                if (drop.State != DropItemState.Idle) continue;

                if ((drop.Position - origin).sqrMagnitude <= radiusSqr)
                {
                    drop.BeginAttract(collector, _attractDuration);
                    triggeredCount++;
                }
            }

            return triggeredCount;
        }

        public void Tick(float deltaTime)
        {
            if (_drops.Count == 0) return;

            float dt = TimeDirector.Inst.WorldDeltaTime;
            if (dt <= 0f) return;

            for (int i = _drops.Count - 1; i >= 0; i--)
            {
                WorldDropItemData drop = _drops[i];
                if (drop.State == DropItemState.Idle) continue;

                if (drop.State == DropItemState.Attracting)
                {
                    UpdateAttracting(drop, dt);
                }
                else if (drop.State == DropItemState.FadingOut)
                {
                    if (UpdateFadingOut(drop, dt))
                    {
                        RemoveAndReleaseAt(i);
                    }
                }
            }
        }

        private void UpdateAttracting(WorldDropItemData drop, float dt)
        {
            // 이동 도중 수집 대상이 소멸한 경우 현재 위치에 안전하게 재드롭
            if (drop.TargetCollector == null)
            {
                drop.DropAt(drop.Position);
                return;
            }

            drop.Elapsed += dt;
            float t = Mathf.Clamp01(drop.Elapsed / drop.Duration);
            float easedT = t * t; // 가속되며 빨려 들어오는 EaseInQuad

            Vector2 targetOrigin = drop.TargetCollector.PickupOrigin;
            drop.Position = Vector2.Lerp(drop.MoveStartPos, targetOrigin, easedT);

            if (_viewers.TryGetValue(drop.DropId, out WorldDropItemViewer viewer) && viewer != null)
            {
                viewer.SetWorldPosition(drop.Position);
            }

            if (t >= 1f)
            {
                ResolveArrival(drop, targetOrigin);
            }
        }

        private void ResolveArrival(WorldDropItemData drop, Vector2 arrivalOrigin)
        {
            int added = drop.TargetCollector.TryAddToQuickSlot(
                drop.Record,
                drop.Amount,
                out int remaining,
                out int firstSlotIndex);

            if (added > 0)
            {
                EventBus<ItemAcquiredEvent>.Publish(new ItemAcquiredEvent(drop.Record, added, firstSlotIndex));
                LogHelper.Log($"[ItemPickup] 획득 성공: {drop.Record} x{added} (퀵슬롯 #{firstSlotIndex})");
            }

            // 전량 획득 성공 -> Shade Out 시작
            if (remaining <= 0)
            {
                drop.Amount = 0;
                drop.BeginFadeOut(_shadeOutDuration);
                return;
            }

            // 퀵슬롯 가득 참 (전량 또는 일부 실패) -> 캐릭터 위치에 남은 수량 재드롭
            Vector2 dropPos = arrivalOrigin;
            if (_failDropScatterRadius > 0f)
            {
                dropPos += Random.insideUnitCircle * _failDropScatterRadius;
            }

            drop.Amount = remaining;
            drop.DropAt(dropPos);

            if (_viewers.TryGetValue(drop.DropId, out WorldDropItemViewer viewer) && viewer != null)
            {
                viewer.SetWorldPosition(dropPos);
                viewer.SetAlpha(1f);
            }

            EventBus<ItemPickupFailedEvent>.Publish(new ItemPickupFailedEvent(drop.Record, remaining, dropPos));
            LogHelper.LogWarning($"[ItemPickup] 퀵슬롯 가득 참 -> 캐릭터 위치에 드롭: {drop.Record} x{remaining}");
        }

        private bool UpdateFadingOut(WorldDropItemData drop, float dt)
        {
            drop.Elapsed += dt;
            float t = Mathf.Clamp01(drop.Elapsed / drop.Duration);

            if (_viewers.TryGetValue(drop.DropId, out WorldDropItemViewer viewer) && viewer != null)
            {
                if (drop.TargetCollector != null)
                {
                    viewer.SetWorldPosition(drop.TargetCollector.PickupOrigin);
                }
                viewer.SetAlpha(1f - t);
            }

            return t >= 1f;
        }

        private void SpawnAndBindViewer(WorldDropItemData data)
        {
            if (PoolManager == null) return;

            // ObjectPoolType에 WorldDropItem 항목 추가 필요
            IPoolable spawned = PoolManager.Spawn2D(
                ObjectPoolType.WorldDropItem,
                data.Position,
                Quaternion.identity);

            if (spawned is WorldDropItemViewer viewer)
            {
                viewer.Connect(data);
                _viewers[data.DropId] = viewer;
            }
            else
            {
                LogHelper.LogWarning($"[WorldDropItemManager] 프리팹에 {nameof(WorldDropItemViewer)}가 없습니다.");
                if (spawned != null)
                {
                    ReleasePoolable(spawned);
                }
            }
        }

        private void RemoveAndReleaseAt(int dropIndex)
        {
            WorldDropItemData drop = _drops[dropIndex];
            _drops.RemoveAt(dropIndex);

            if (_viewers.TryGetValue(drop.DropId, out WorldDropItemViewer viewer))
            {
                _viewers.Remove(drop.DropId);
                if (viewer != null)
                {
                    viewer.Disconnect();
                    ReleasePoolable(viewer);
                }
            }
        }

        private void ReleasePoolable(IPoolable poolable)
        {
            if (poolable.Releaser != null)
            {
                poolable.Releaser.Release(poolable);
            }
            else
            {
                PoolManager?.Release(ObjectPoolType.WorldDropItem, poolable);
            }
        }
    }
}
