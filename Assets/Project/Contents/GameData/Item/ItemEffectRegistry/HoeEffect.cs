using Farm.Character;
using Farm.Character.Move;
using Farm.GameData.Item;
using UnityEngine;
using UnityEngine.TextCore.Text;

namespace Farm.GameData
{
    [CreateAssetMenu(fileName = "HoeEffect", menuName = "Item/ItemEffect/HoeEffect")]
    public class HoeEffect : ItemEffect
    {
        public override void Apply(BaseCharacter character, ItemRecord item, int[] effectValue = null)
        {
            character.TryGetFeature<CharacterAnimFeature>(out var animFeature);
            character.TryGetFeature<CharacterMoveFeature>(out var moveFeature);
            PlayHoeAnim(animFeature, moveFeature);
            // TODO:추가 효과 정리
        }

        private void PlayHoeAnim(CharacterAnimFeature animFeature, CharacterMoveFeature moveFeature)
        {
            // 이미 괭이질(또는 낚시 등) 중이라 이동이 잠겨 있으면 새로 재생하지 않음
            // (잠금/해제는 Tori.controller의 Hoe 상태에 붙은 HoeStateBehaviour가 처리)
            if (moveFeature != null && !moveFeature.canMove) return;

            animFeature?.PlayHoe();
        }
    }

}
