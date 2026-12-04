using UnityEngine;
using TroUble.Data;
using TroUble.Events;

namespace TroUble.UI {
    /// <summary>
    /// Feeds the meters into the HUD: the Hunger, Energy and Boredom bars and the Suspicion eye. The HUD lives in
    /// the GameUI scene, which loads a moment after the House, so this keeps the latest numbers and hands them
    /// over once the HUD shows up.
    /// </summary>
    public class HUDMeters : MonoBehaviour {
        [SerializeField] private MeterSnapshotChannel metersChanged;

        private MeterSnapshot latest;
        private bool hasMeters;
        private HUD shownOn;

        private void OnEnable() { metersChanged.Subscribe( OnMeters ); }
        private void OnDisable() { metersChanged.Unsubscribe( OnMeters ); }

        private void OnMeters( MeterSnapshot meters ) {
            latest = meters;
            hasMeters = true;
            Push();
        }

        private void Update() {
            if ( hasMeters && HUD.Instance != shownOn ) { Push(); }
        }

        private void Push() {
            HUD hud = HUD.Instance;
            if ( hud == null ) { return; }
            hud.SetHunger( latest.Hunger );
            hud.SetEnergy( latest.Energy );
            hud.SetBoredom( latest.Fun );
            hud.SetSuspicion( latest.Suspicion );
            shownOn = hud;
        }
    }
}
