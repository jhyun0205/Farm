using Farm.Character;
using Farm.Character.Move;
using UnityEngine;

namespace Farm.GameData.Item
{
    [CreateAssetMenu(fileName = "SimpleActionAnim", menuName = MenuName + "SimpleActionAnim", order = 0)]
    public class SimpleActionAnim : ItemEffect
    {
        public override void Apply(BaseCharacter character, ItemRecord item, int[] effectValue = null)
        {
            character.TryGetFeature<CharacterAnimFeature>(out var animFeature);
            character.TryGetFeature<CharacterMoveFeature>(out var moveFeature);

            // TODO: 상태머신으로 현재 상태 체크하도록 수정
            if (moveFeature != null && !moveFeature.canMove) return;

            if (ValueIsValid(effectValue))
            {
                animFeature.PlaySimpleAction(effectValue[0]);
            }
            else
            {
                animFeature.PlaySimpleAction(item.Id);
            }
        }

        private bool ValueIsValid(int[] effectValue)
        {
            return effectValue != null && effectValue.Length > 0;
        }
    }

}
