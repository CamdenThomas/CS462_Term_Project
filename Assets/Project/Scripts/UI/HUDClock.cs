using UnityEngine;
using TroUble.Data;
using TroUble.Events;

namespace TroUble.UI {
    /// <summary>
    /// Feeds the game clock into the HUD's day-and-time box ("TUESDAY  4:12 PM"). The HUD lives in the GameUI
    /// scene, which loads a moment after the House, so this keeps the latest time and hands it over once the HUD
    /// shows up.
    /// </summary>
    public class HUDClock : MonoBehaviour {
        [SerializeField] private ClockChannel clockTicked;

        private ClockTime latest;
        private bool hasTime;
        private HUD shownOn;

        private void OnEnable() { clockTicked.Subscribe( OnClock ); }
        private void OnDisable() { clockTicked.Unsubscribe( OnClock ); }

        private void OnClock( ClockTime time ) {
            latest = time;
            hasTime = true;
            Push();
        }

        private void Update() {
            if ( hasTime && HUD.Instance != shownOn ) { Push(); }
        }

        private void Push() {
            HUD hud = HUD.Instance;
            if ( hud == null ) { return; }
            hud.SetDayTime( latest.DayName.ToUpper(), latest.Hour24, latest.Minute );
            shownOn = hud;
        }
    }
}
