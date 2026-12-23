using CoreEngine.Pool;

namespace Farm.Pool
{
    public enum ObjectPoolType
    {
        Crop,
        WorldDropItem
    }
    public class ObjectPoolManager : BaseObjectPoolManager<ObjectPoolType>
    {

    }

}
