using TroUble.Data;
using UnityEngine;

namespace TroUble.Events {
    [CreateAssetMenu( menuName = "TroUble/Channels/Item" )]
    public class ItemChannel : EventChannel<ItemData> { }
}
