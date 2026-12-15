using Farm.Character;
using UnityEngine;

namespace Farm.GameData.Item
{
    [CreateAssetMenu(fileName = "HoeAnimStart", menuName = MenuName + "HoeAnimStart")]
    public class HoeAnimStart : AnimStartEffect
    {
        protected override void PlayAnimaition(CharacterAnimFeature animFeature)
        {
            animFeature?.PlayHoe();
        }
    }
}
