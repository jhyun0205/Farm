using CoreEngine.EventBus;
using Farm.GameData.Item;
using UnityEngine;

namespace Farm.WorldItem
{
    public enum DropItemState : byte
    {
        Idle = 0, // 바닥에 놓여 있음 (줍기 대상)
        Attracting = 1, // n초 동안 캐릭터 origin으로 이동 중
        FadingOut = 2  // 획득 성공 후 Shade Out 재생 중
    }

    /// <summary>추후 UI 토스트/퀵슬롯 갱신용 아이템 획득 이벤트</summary>
    public struct ItemAcquiredEvent : IEvent
    {
        public ItemRecord Item;
        public int AcquiredAmount;
        public int FirstRegisteredSlotIndex;

        public ItemAcquiredEvent(ItemRecord item, int acquiredAmount, int firstRegisteredSlotIndex)
        {
            Item = item;
            AcquiredAmount = acquiredAmount;
            FirstRegisteredSlotIndex = firstRegisteredSlotIndex;
        }
    }

    /// <summary>추후 UI 알림용 인벤토리 가득 참 이벤트</summary>
    public struct ItemPickupFailedEvent : IEvent
    {
        public ItemRecord Item;
        public int RemainingAmount;
        public Vector2 DroppedWorldPos;

        public ItemPickupFailedEvent(ItemRecord item, int remainingAmount, Vector2 droppedWorldPos)
        {
            Item = item;
            RemainingAmount = remainingAmount;
            DroppedWorldPos = droppedWorldPos;
        }
    }

    /// <summary>
    /// 줍기 주체(캐릭터)가 제공해야 할 최소 계약 (퀵슬롯/인벤토리 결합 분리)
    /// </summary>
    public interface IItemCollector
    {
        Vector2 PickupOrigin { get; }
        float PickupRadius { get; }

        /// <summary>
        /// 퀵슬롯 순서대로 아이템 등록 시도.
        /// 반환값은 실제 등록된 개수이며, 슬롯 부족 시 remainingAmount에 미등록 수량이 남음.
        /// </summary>
        int TryAddToQuickSlot(ItemRecord item, int amount, out int remainingAmount, out int firstSlotIndex);
    }

    /// <summary>
    /// 화면의 1개 이미지와 분리된 순수 드롭 아이템 런타임 데이터
    /// </summary>
    public sealed class WorldDropItemData
    {
        public int DropId { get; }
        public ItemRecord Record { get; }
        public int Amount { get; set; }
        public Vector2 Position { get; set; }
        public DropItemState State { get; private set; }

        internal Vector2 MoveStartPos;
        internal float Elapsed;
        internal float Duration;
        internal IItemCollector TargetCollector;

        public WorldDropItemData(int dropId, ItemRecord record, int amount, Vector2 worldPos)
        {
            DropId = dropId;
            Record = record;
            Amount = amount;
            Position = worldPos;
            State = DropItemState.Idle;
        }

        internal void BeginAttract(IItemCollector collector, float duration)
        {
            TargetCollector = collector;
            MoveStartPos = Position;
            Elapsed = 0f;
            Duration = Mathf.Max(0.01f, duration);
            State = DropItemState.Attracting;
        }

        internal void BeginFadeOut(float duration)
        {
            Elapsed = 0f;
            Duration = Mathf.Max(0.01f, duration);
            State = DropItemState.FadingOut;
        }

        internal void DropAt(Vector2 worldPos)
        {
            Position = worldPos;
            TargetCollector = null;
            Elapsed = 0f;
            Duration = 0f;
            State = DropItemState.Idle;
        }
    }
}
