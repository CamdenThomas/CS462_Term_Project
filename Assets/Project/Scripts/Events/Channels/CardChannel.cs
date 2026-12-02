using TroUble.Data;
using UnityEngine;

namespace TroUble.Events {
    [CreateAssetMenu( menuName = "TroUble/Channels/Card" )]
    public class CardChannel : EventChannel<CardInfo> { }
}
