using CoreEngine.Actor;
using UnityEngine;
using UnityEngine.Windows;
using CoreEngine.Animation;
using Farm.Character.Move;

namespace Farm.Character
{
    [System.Serializable]
    public class CharacterAnimFeature : BaseAnimFeature
    {
        int Hash_InputX;
        int Hash_InputY;
        int Hash_IsMove;
        int Hash_IsSprint;
        int Hash_IsFishing;
        int Hash_FishCatch;
        int Hash_FishMiss;
        int Hash_ChangeSubState;
        int Hash_Hoe;
        int Hash_Sickle;
        int Hash_Wartering;

        protected override void OnInitialized()
        {
            base.OnInitialized();
            GetAnimPrarmHash();
        }


        protected override void GetAnimPrarmHash()
        {
            Hash_InputX = Animator.StringToHash("InputX");
            Hash_InputY = Animator.StringToHash("InputY");
            Hash_IsMove = Animator.StringToHash("IsMove");
            Hash_IsSprint = Animator.StringToHash("IsSprint");
            Hash_IsFishing = Animator.StringToHash("isFishing"); 
            Hash_FishCatch = Animator.StringToHash("FishCatch");
            Hash_FishMiss = Animator.StringToHash("FishMiss");
            Hash_ChangeSubState = Animator.StringToHash("ChangeSubState");
            Hash_Hoe = Animator.StringToHash("Hoe");
            Hash_Sickle = Animator.StringToHash("Sickle");
            Hash_Wartering = Animator.StringToHash("Wartering");
        }

        // 이동 잠금 여부 확인용 (괭이질/낚시 등 액션 중에는 바라보는 방향 고정)
        private CharacterMoveFeature _moveFeature;

        public void SetInputMove(Vector2 inputMove)
        {
            if (_moveFeature == null) Host.TryGetFeature(out _moveFeature);
            // 액션 중(이동 잠금)이면 블렌드 트리 방향을 갱신하지 않음 → 스윙 도중 방향 안 바뀜
            if (_moveFeature != null && !_moveFeature.canMove) return;

            SetParam(Hash_InputX, inputMove.x);
            SetParam(Hash_InputY, inputMove.y);
        }

        public void SetIsMove(bool isMove) => SetParam(Hash_IsMove, isMove);
        public void SetIsSprint(bool isRun) => SetParam(Hash_IsSprint, isRun);

        public void SetIsFishing(bool isFishing) => SetParam(Hash_IsFishing, isFishing); // bool값
        public void SetFishCatch() => SetParam(Hash_FishCatch);
        public void SetFishMiss() => SetParam(Hash_FishMiss);

        // 괭이질: Bare Hands 서브스테이트머신을 빠져나오는 게이트(ChangeSubState)와
        // Hoe 서브스테이트머신으로 들어가는 트리거(Hoe)를 같이 발동
        public void PlayHoe()
        {
            SetParam(Hash_ChangeSubState);
            SetParam(Hash_Hoe);
        }

        public void PlaySickle()
        {
            SetParam(Hash_ChangeSubState);
            SetParam(Hash_Sickle);
        }

        public void PlayWartering()
        {
            SetParam(Hash_ChangeSubState);
            SetParam(Hash_Wartering);
        }

    }
}

