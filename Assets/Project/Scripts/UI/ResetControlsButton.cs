using UnityEngine;
using UnityEngine.UI;
using TroUble.Input;

namespace TroUble.UI {
    /// <summary>The "Reset" button on the Settings Controls tab: every key back to its default.</summary>
    [RequireComponent( typeof( Button ) )]
    public class ResetControlsButton : MonoBehaviour {
        [SerializeField] private InputReader input;

        private void Awake() { GetComponent<Button>().onClick.AddListener( input.ResetBindings ); }
    }
}
