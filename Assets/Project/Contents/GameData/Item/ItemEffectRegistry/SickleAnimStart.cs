using Farm.Character;
using UnityEngine;

namespace Farm.GameData.Item
{
    [CreateAssetMenu(fileName = "SickleAnimStart", menuName = MenuName+"SickleAnimStart")]
    public class SickleAnimStart : AnimStartEffect
    {
        protected override void PlayAnimaition(CharacterAnimFeature animFeature)
        {
            animFeature?.PlaySickle();
        }
    }
}
