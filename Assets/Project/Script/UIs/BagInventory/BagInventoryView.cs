using CoreEngine.EventBus;
using Farm.Character;
using Farm.Controller;
using UnityEngine;

namespace Farm.UI.Item
{
    /// <summary>
    /// 인벤토리의 가방 칸(9 ~ 44)을 가방 창 슬롯에 보여준다.
    /// 창이 닫혀 있어도 이벤트를 받아야 하므로, 항상 켜져 있는 BagInventoryPopup 루트에 붙인다.
    /// </summary>
    public class BagInventoryView : MonoBehaviour
    {
        private ItemViewer[] itemViewers;
        private CharacterInventory inventory;

        private void Awake()
        {
            // 하이어라키 순서 = GridLayoutGroup의 배치 순서 (왼쪽 위부터). 오브젝트 이름의 번호는 순서와 다름
            itemViewers = GetComponentsInChildren<ItemViewer>(true);
            if (itemViewers.Length != CharacterInventory.BAG_SLOT_SIZE)
            {
                Debug.LogWarning($"가방 창 슬롯 수({itemViewers.Length})가 가방 칸 수({CharacterInventory.BAG_SLOT_SIZE})와 다릅니다.", this);
            }

            EventBus<ControlTargetChangedEvent>.Subscribe(OnControlTargetChanged);
            EventBus<CharacterInventory.ItemSlotChangedEvent>.Subscribe(OnItemSlotChanged);
        }

        private void OnDestroy()
        {
            EventBus<ControlTargetChangedEvent>.Unsubscribe(OnControlTargetChanged);
            EventBus<CharacterInventory.ItemSlotChangedEvent>.Unsubscribe(OnItemSlotChanged);

            // 아이템 쪽에 남은 구독 해제
            for (int i = 0; i < itemViewers.Length; i++)
            {
                if (itemViewers[i] != null) itemViewers[i].Disconnect();
            }
        }

        private void OnControlTargetChanged(ControlTargetChangedEvent evt)
        {
            if (evt.ControlTarget == null) return;
            if (!evt.ControlTarget.TryGetFeature(out CharacterDataFeature characterData)) return;

            Show(characterData.Inventory);
        }

        private void Show(CharacterInventory target)
        {
            inventory = target;
            for (int i = 0; i < itemViewers.Length; i++)
            {
                Refresh(i);
            }
        }

        private void OnItemSlotChanged(CharacterInventory.ItemSlotChangedEvent evt)
        {
            if (inventory == null || evt.Inventory != inventory) return;

            int viewIndex = evt.SlotIndex - CharacterInventory.QUICK_SLOT_SIZE;
            if (viewIndex < 0 || viewIndex >= itemViewers.Length) return; // 퀵슬롯 칸은 QuickSlot이 담당

            Refresh(viewIndex);
        }

        private void Refresh(int viewIndex)
        {
            itemViewers[viewIndex].Connect(inventory.GetItem(CharacterInventory.QUICK_SLOT_SIZE + viewIndex));
        }
    }
}
