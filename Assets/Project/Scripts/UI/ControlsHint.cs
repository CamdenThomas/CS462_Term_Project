using TMPro;
using UnityEngine;
using TroUble.Input;

namespace TroUble.UI {
    /// <summary>
    /// The one-line controls reminder on the HUD, built from the current key bindings so it stays right
    /// after the player rebinds something in Settings.
    /// </summary>
    [RequireComponent( typeof( TMP_Text ) )]
    public class ControlsHint : MonoBehaviour {
        [SerializeField] private InputReader input;
        [SerializeField] private string gap = "    ";

        private TMP_Text label;

        private void Awake() { label = GetComponent<TMP_Text>(); }

        private void OnEnable() {
            input.BindingsChanged += Refresh;
            Refresh();
        }

        private void OnDisable() { input.BindingsChanged -= Refresh; }

        private void Refresh() {
            string move = input.BindingLabel( "Move", "up" ) + input.BindingLabel( "Move", "left" )
                + input.BindingLabel( "Move", "down" ) + input.BindingLabel( "Move", "right" );
            label.text = string.Join( gap,
                $"{move} move",
                $"{input.BindingLabel( "Sprint", null )} sprint",
                $"{input.CrouchKeyLabel} crouch / hide",
                $"{input.UseKeyLabel} use",
                $"{input.BindingLabel( "Restart", null )} restart" );
        }
    }
}
