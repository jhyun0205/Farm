using CoreEngine;
using CoreEngine.Actor;
using CoreEngine.Helpers;
using CoreEngine.EventBus;
using CoreEngine.TileSystem.Contracts;
using UnityEngine;

namespace Farm.Character.Move
{
    [System.Serializable]
    public class CharacterMoveFeature : BaseActorFeature, IFixedTick
    {
        public Vector2 inputMove;
        public bool isMove;
        public float moveSpeed = 6f;
        public float SprintMul = 2f;

        public bool IsSprint { get; private set; }
        private Rigidbody2D _rigidbody;
        // 스테미너 확인용
        private CharacterStaminaFeature staminaFeature;

        // 낚시 중 다른 액션 이동을 잠그는 용
        public bool canMove = true;

        protected override void OnInitialized()
        {
            base.OnInitialized();
            if(!Host.TryGetComponent(out _rigidbody))
            {
                LogHelper.LogWarning($"[{Host?.name}]에 {nameof(Rigidbody2D)} 없음");
            }
            Host.TryGetFeature(out staminaFeature);
        }

        public void FixedTick(float fixedDeltaTime)
        {
            Physics_Move(fixedDeltaTime);
        }

        // isManual=false 일 경우 자동 이동으로 간주하여 이벤트 발행 생략
        public virtual void Move(Vector2 input, bool isManual = true)
        {
            inputMove = input;
            isMove = input.sqrMagnitude > 0.01f;

            if (isManual && isMove)
            {
                EventBus<ManualMoveInputDetectedEvent>.Publish(new ManualMoveInputDetectedEvent());
            }

            // 액션 중(이동 잠금)에는 좌우 반전도 하지 않음 → 괭이질 등 도중 방향 고정
            if (!canMove) return;

            // Scale -1을 이용한 좌우 반전 로직
            // x값이 0일 때는 마지막 방향을 유지하기 위해 '0이 아닐 때만' 업데이트
            if (input.x != 0)
            {
                float direction = input.x > 0 ? 1f : -1f;

                // 부모의 Scale을 뒤집어 하위 무기, 이펙트 위치까지 한꺼번에 반전
                Host.transform.localScale = new Vector3(direction, 1f, 1f);
            }
            // 위 아래 일 시 정상 scale로 변경
            else if (input.y != 0)
            {
                Host.transform.localScale = Vector3.one;
            }
        }

        private void Physics_Move(float fixedDataTime)
        {
            if (isMove && canMove)
            {
                Vector2 nextVec = inputMove.normalized * moveSpeed;
                if (IsSprint) nextVec *= SprintMul;
                _rigidbody.linearVelocity = nextVec;
            }
            else
            {
                _rigidbody.linearVelocity = Vector2.zero;
            }
        }

        public void SetSprint(bool isSprint)
        {
            if (isSprint && staminaFeature != null && !staminaFeature.CanSprint)
            {
                isSprint = false; // 탈진 상태(회복 기준치 미만)면 스프린트 요청 자체를 거부
            }
            IsSprint = isSprint;
        }
    }
}
