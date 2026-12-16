using Farm.Character;
using UnityEngine;

public class ItemAnimFinished : StateMachineBehaviour
{
    public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if(!animator.TryGetComponent(out BaseCharacter character)) return;
        character.TryGetFeature(out CharacterActionController actionController);
        actionController?.OnAnimFinished();
    }
}
