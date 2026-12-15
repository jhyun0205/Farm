using Farm.Character;
using Farm.Character.Move;
using UnityEngine;

namespace Farm.Hoe
{
    public class HoeStateBehaviour : StateMachineBehaviour
    {
        // Hoe 상태에 들어올 때
        public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
        {
            SetCanMove(animator, false);
        }

        // Hoe 상태에서 나갈 때
        public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
        {
            SetCanMove(animator, true);
        }

        private static void SetCanMove(Animator animator, bool canMove)
        {
            // Animator가 붙은 캐릭터에서 이동 기능(Feature)을 찾아 잠금값을 바꿈
            if (animator.TryGetComponent(out BaseCharacter character) &&
                character.TryGetFeature(out CharacterMoveFeature move))
            {
                move.canMove = canMove;
            }
        }
    }
}
