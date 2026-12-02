using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TroUble.Input;

namespace TroUble.UI {
    /// <summary>
    /// One keycap on the Settings Controls tab. Shows the key currently bound to an action; click it, then
    /// press a key or mouse button to change it (Escape cancels). Part names a piece of a composite,
    /// like "up" of Move; leave it empty for plain buttons.
    /// </summary>
    [RequireComponent( typeof( Button ) )]
    public class RebindKey : MonoBehaviour {
        [SerializeField] private InputReader input;
        [SerializeField] private string actionName = "Interact";
        [SerializeField] private string part = "";
        [SerializeField] private TMP_Text label;
        [SerializeField] private string waitingText = "...";

        private void Awake() { GetComponent<Button>().onClick.AddListener( Begin ); }

        private void OnEnable() {
            input.BindingsChanged += Refresh;
            Refresh();
        }

        private void OnDisable() {
            input.BindingsChanged -= Refresh;
            if ( InputReader.IsRebinding ) { input.CancelRebind(); }
        }

        private void Begin() {
            if ( InputReader.IsRebinding ) { return; }
            label.text = waitingText;
            input.StartRebind( actionName, part, Refresh );
        }

        private void Refresh() { label.text = input.BindingLabel( actionName, part ); }
    }
}
