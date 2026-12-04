using UnityEngine;
using TroUble.Data;

namespace TroUble.Events {
    [CreateAssetMenu( menuName = "TroUble/Channels/Dialogue" )]
    public class DialogueChannel : EventChannel<DialogueInfo> { }
}
