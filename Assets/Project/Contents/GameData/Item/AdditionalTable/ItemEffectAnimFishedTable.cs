using CoreEngine.GameData;
using System.Collections.Generic;

namespace Farm.GameData.Item
{
    public class ItemEffectAnimFishedTable : BaseTable<ItemEffectRecord>
    {
        public const uint INDEX_EFFECT = 0;

        protected override List<KeyValuePair<uint, GetForeignKeyHash>> GetReverseIndexBuilder()
        {
            return new()
            {
                new(INDEX_EFFECT, record => record.ItemFK.TargetHashedPK),
            };
        }
    }
}
