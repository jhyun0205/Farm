using CoreEngine.Helpers;
using Farm.Character;
using UnityEngine;

namespace Farm.GameData.Item.Hoe
{
    [CreateAssetMenu(fileName = "OnHoeUsed", menuName = MenuName + "OnHoeUsed")]
    public class OnHoeUsed : ItemEffect
    {
        public override void Apply(BaseCharacter character, ItemRecord item, int[] effectValue = null)
        {
            LogHelper.Log("Hoe 사용 효과 적용");
        }
    }
}
