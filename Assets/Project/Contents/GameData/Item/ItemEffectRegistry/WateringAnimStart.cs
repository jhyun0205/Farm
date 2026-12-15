using Farm.Character;
using UnityEngine;

namespace Farm.GameData.Item
{
    [CreateAssetMenu(fileName = "WateringAnimStart", menuName = MenuName + "WateringAnimStart")]
    public class WateringAnimStart : AnimStartEffect
    {
        protected override void PlayAnimaition(CharacterAnimFeature animFeature)
        {
            animFeature?.PlayWartering();
        }
    }
}
