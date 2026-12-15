using Farm.Character;
using UnityEngine;

namespace Farm.GameData.Item
{
    
    public abstract class ItemEffect : ScriptableObject
    {
        protected const string MenuName = "Item/ItemEffect/";

        public abstract void Apply(BaseCharacter character, ItemRecord item, int[] effectValue = null);
    }
}

