using Farm.Character;
using Farm.Character.Move;

namespace Farm.GameData.Item
{
    public abstract class AnimStartEffect : ItemEffect
    {
        new protected const string MenuName = ItemEffect.MenuName + "AnimStart/";
        public override void Apply(BaseCharacter character, ItemRecord item, int[] effectValue = null)
        {
            character.TryGetFeature<CharacterAnimFeature>(out var animFeature);
            character.TryGetFeature<CharacterMoveFeature>(out var moveFeature);

            // TODO: 상태머신으로 현재 상태 체크하도록 수정
            if (moveFeature != null && !moveFeature.canMove) return;

            PlayAnimaition(animFeature);
        }

        protected abstract void PlayAnimaition(CharacterAnimFeature animFeature);
    }

}
