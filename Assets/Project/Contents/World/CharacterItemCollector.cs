using CoreEngine.Facades;
using Farm.GameData.Item;
using Farm.WorldItem;
using UnityEngine;

namespace Farm.Character
{
    public class CharacterItemCollector : MonoBehaviour, IItemCollector
    {
        [Header("Origin & Range Settings")]
        [Tooltip("아이템이 빨려 들어올 캐릭터 기준점 (비어 있으면 본인 Transform 사용)")]
        [SerializeField] private Transform _pickupOrigin;

        [Tooltip("기본 줍기 반경 r")]
        [SerializeField] private float _basePickupRadius = 2.5f;

        private float _achievementBonusRadius;

        public Vector2 PickupOrigin => _pickupOrigin != null
            ? (Vector2)_pickupOrigin.position
            : (Vector2)transform.position;

        // 업적작에 따라 동적으로 변동되는 최종 반경 r
        public float PickupRadius => Mathf.Max(0f, _basePickupRadius + _achievementBonusRadius);

        /// <summary>업적 달성/로드 시 추가 반경 반영</summary>
        public void SetAchievementBonusRadius(float bonusRadius)
        {
            _achievementBonusRadius = Mathf.Max(0f, bonusRadius);
        }

        /// <summary>마우스 우클릭(특수키) 입력 콜백에서 호출</summary>
        public void RequestCollectNearbyItems()
        {
            WorldDropItemManager dropManager = CoreFacade.GetManager<WorldDropItemManager>();
            dropManager?.TriggerCollectInRange(this);
        }

        public int TryAddToQuickSlot(ItemRecord item, int amount, out int remainingAmount, out int firstSlotIndex)
        {
            // TODO: 기존 캐릭터 퀵슬롯(인벤토리) Feature와 연결
            // - 기존 같은 아이템 스택 슬롯 우선 합산 -> 빈 슬롯 순서대로 등록
            // - 등록된 총 수량 반환, 남은 수량은 remainingAmount에 기록
            remainingAmount = amount;
            firstSlotIndex = -1;
            return 0;
        }
    }
}
