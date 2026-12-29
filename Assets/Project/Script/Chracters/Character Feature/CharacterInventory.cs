using CoreEngine.EventBus;
using CoreEngine.Extensions;
using CoreEngine.GameData;
using CoreEngine.Helpers;
using CoreEngine.Interface;
using Farm.GameData;
using Farm.GameData.Item;
using Farm.UI.Item;
using System;
using System.Collections.Generic;

namespace Farm.Character
{
    [Serializable]
    public class CharacterInventory : BaseDataHandler<ItemTable, ItemRecord, ItemInstance, ItemDataToSave>
    {
        // 한 배열을 나눠 쓴다: 0 ~ 8 퀵슬롯, 9 ~ 44 가방
        public const int QUICK_SLOT_SIZE = 9;
        public const int BAG_SLOT_SIZE = 36;
        public const int TOTAL_SLOT_SIZE = QUICK_SLOT_SIZE + BAG_SLOT_SIZE;

        protected int curItemIndex;
        protected bool hasBag;  // TODO: 저장 기능 구현 시 함께 저장 필요
        protected ItemInstance[] items = new ItemInstance[TOTAL_SLOT_SIZE];
        public IReadOnlyList<ItemInstance> Items => items;

        private readonly InterfaceReceiver<IQuickSlotUpdate> _quickSlotUpdateReceiver = new();
        private CharacterActionController actionController;

        // 가방을 얻기 전에는 열어볼 수 없는 칸에 아이템이 들어가지 않도록 퀵슬롯만 사용
        public int UnlockedSlotCount => hasBag ? TOTAL_SLOT_SIZE : QUICK_SLOT_SIZE;

        public int CurItemIndex => curItemIndex;
        public ItemInstance CurrentItem => GetItem(curItemIndex);

        protected override void OnInitialized()
        {
            base.OnInitialized();
            Array.Clear(items, 0, items.Length);
            curItemIndex = 0;
            hasBag = false;
            Host.TryGetFeature(out actionController);
        }

        public override void OnSpawn()
        {
            base.OnSpawn();
            _quickSlotUpdateReceiver.Bind();

#if UNITY_EDITOR
            // 테스트 획득 예시 (자동 생성된 ulong 키 사용)
            AcquireItem(ItemTableKeys._0_괭이);
            AcquireItem(ItemTableKeys._10_물뿌리개);
            AcquireItem(ItemTableKeys._20_낫);
            AcquireItem(ItemTableKeys._100_볍씨, 50);
            //AcquireItem(ItemTableKeys._30_낚시대, 1);
            // 가방 창 확인용: 퀵슬롯을 넘친 볍씨가 가방 칸으로 들어감 (확인 후 두 줄 삭제)
            AcquireItem(ItemTableKeys._1_가방);
            AcquireItem(ItemTableKeys._100_볍씨, 1000);
#endif
        }

        public override void OnDespawn()
        {
            _quickSlotUpdateReceiver.Unbind();
            base.OnDespawn();
        }

        // 부모 클래스가 요구하는 함수라 자리만 남김. 불러오기는 세이브 데이터 형식이 정해지면 구현
        public override void LoadData() { }

        public ItemInstance GetItem(int index)
        {
            return items.TryGet(index, out var slot) ? slot : null;
        }
        // 마우스 휠로 교체하는걸 퀵슬롯만 가능하게 
        public void ScrollSlot(float scrollDelta)
        {
            if (scrollDelta == 0) return;

            if (scrollDelta > 0) curItemIndex--;
            else curItemIndex++;

            // 손에 들 수 있는 것은 퀵슬롯 아이템뿐이므로 가방 칸은 돌지 않음
            if (curItemIndex < 0) curItemIndex = QUICK_SLOT_SIZE - 1;
            else if (curItemIndex >= QUICK_SLOT_SIZE) curItemIndex = 0;

            NotifySelectedSlotChanged();
        }

        public void SetSelectedSlot(int index)
        {
            if (0 <= index && index < QUICK_SLOT_SIZE)
            {
                curItemIndex = index;
                NotifySelectedSlotChanged();
            }
            else
            {
                LogHelper.LogWarning($"Selected slot out of range: {index}");
            }
        }

        private void NotifySelectedSlotChanged()
        {
            if (_quickSlotUpdateReceiver.TryGet(out var quickSlotUpdate))
            {
                quickSlotUpdate.OnSelectedSlotChanged(curItemIndex);
            }
            actionController?.EquipItem(curItemIndex);
            EventBus<SelectedSlotChangedEvent>.Publish(new SelectedSlotChangedEvent { SlotIndex = curItemIndex });
        }
        // 칸에 변화가 생기면 호출
        private void NotifyItemSlotChanged(int index)
        {
            // 퀵슬롯 UI에는 가방 칸이 없으므로 앞쪽 9칸만 전달
            if (index < QUICK_SLOT_SIZE && _quickSlotUpdateReceiver.TryGet(out var quickSlotUpdate))
            {
                quickSlotUpdate.OnItemSlotChanged(index);
            }

            EventBus<ItemSlotChangedEvent>.Publish(new ItemSlotChangedEvent { Inventory = this, SlotIndex = index });
        }

        /// <summary>
        /// 아이템 획득 (ItemTableKeys의 ulong 해시 전달)
        /// </summary>
        public void AcquireItem(ulong itemKey, int count = 1)
        {
            if (count <= 0) return;
            if (!tableHandler.TryGetRecord(itemKey, out ItemRecord record)) return;

            AcquireItem(record, count, out int remainCount, out _);

            if (remainCount > 0)
            {
                LogHelper.LogWarning($"인벤토리가 꽉 차서 {record.Name} {remainCount}개를 획득하지 못했습니다.");
            }
        }

        
        // 아이템 획득. 같은 아이템 스택 -> 퀵슬롯 빈칸 -> 가방 빈칸 순서로 채우고,
        // 최대 스택을 넘는 수량은 다음 빈칸으로 넘긴다.
        /// </summary>
        /// <param name="remainCount">칸이 부족해 넣지 못한 수량</param>
        /// <param name="firstSlotIndex">처음으로 들어간 슬롯 번호 (칸에 넣지 않았으면 -1)</param>
        /// <returns>실제로 획득한 수량</returns>
        public int AcquireItem(ItemRecord record, int count, out int remainCount, out int firstSlotIndex)
        {
            remainCount = Math.Max(0, count);
            firstSlotIndex = -1;
            if (record == null || count <= 0) return 0;

            // 첫 가방은 칸을 차지하지 않고 가방 칸을 열어준다 (퀵슬롯이 꽉 차도 획득 가능)
            if (!hasBag && record.HashedPK == ItemTableKeys._1_가방)
            {
                hasBag = true;
                remainCount--;
            }

            int slotCount = UnlockedSlotCount;

            // 같은 아이템이 있고 여유가 있는 칸에 먼저 합침 (장비 제외)
            for (int i = 0; i < slotCount && remainCount > 0; i++)
            {
                ItemInstance slot = items[i];
                if (slot != null && slot.Record.HashedPK == record.HashedPK && slot.CanAddMore())
                {
                    slot.Push(remainCount, out remainCount);
                    if (firstSlotIndex < 0) firstSlotIndex = i;
                }
            }

            // 남은 수량은 앞 번호의 빈칸부터 새로 넣음
            for (int i = 0; i < slotCount && remainCount > 0; i++)
            {
                if (items[i] != null) continue;

                ItemInstance newInstance = new ItemInstance(record, i);
                newInstance.Push(remainCount, out remainCount);

                items[i] = newInstance;
                repository.Add(newInstance);
                if (firstSlotIndex < 0) firstSlotIndex = i;

                NotifyItemSlotChanged(i);
                if (i == curItemIndex)
                {
                    NotifySelectedSlotChanged();
                }
            }

            int acquiredCount = count - remainCount;
            if (acquiredCount > 0)
            {
                EventBus<ItemAcquiredEvent>.Publish(new ItemAcquiredEvent   // 이벤트 발행 (구독자 없으면 그냥 무시됨)
                {
                    ItemKey = record.HashedPK,
                    Count = acquiredCount
                });
            }

            return acquiredCount;
        }

        public void UseItem(int count = 1)
        {
            if (curItemIndex < 0 || curItemIndex >= items.Length) return;

            ItemInstance item = items[curItemIndex];
            if (item == null || item.IsEmpty())
            {
                LogHelper.Log("빈 슬롯입니다.");
                return;
            }

            if (item.TryUse(Host as BaseCharacter, count))
            {
                if (item.Record.ItemType == ItemType.Equipment)
                {
                    item.ReduceDurability(count);
                }
                else if (item.Record.ItemType == ItemType.Consumable)
                {
                    item.Pop(count, out _);

                    // 소모품을 모두 사용했다면 저장소에서 제거하고 슬롯을 null로 비움
                    if (item.IsEmpty())
                    {
                        repository.Remove(item);
                        items[curItemIndex] = null;
                        NotifySelectedSlotChanged();
                        NotifyItemSlotChanged(curItemIndex);
                    }
                }

                // TODO: ItemEffectTable에 연결된 즉시 발동 효과(ApplyEffect)가 있다면 여기서 실행 가능
                actionController?.OnItemUseInput();
            }
            else
            {
                LogHelper.LogWarning("사용 실패시 효과음 출력 바람");
            }
        }

        public struct SelectedSlotChangedEvent : IEvent
        {
            public int SlotIndex;
        }

        public struct ItemSlotChangedEvent : IEvent   // 슬롯에 든 아이템이 새로 생기거나 사라졌을 때 (수량 변화는 ItemInstance 이벤트가 담당)
        {
            public CharacterInventory Inventory;
            public int SlotIndex;
        }

        public struct ItemAcquiredEvent : IEvent   // 어떤 아이템을 먹었는지 다른 시스템에 알리는 용도
        {
            public ulong ItemKey;   // 어떤 아이템인지 (ItemTableKeys._1_가방 같은 값)
            public int Count;       // 실제로 획득된 개수
        }
    }
}