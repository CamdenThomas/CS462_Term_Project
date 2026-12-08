using UnityEngine;
using TroUble.Data;
using TroUble.Events;

namespace TroUble.Interaction {
    /// <summary>
    /// Your place at the dinner table. From a little before DinnerHour until the window closes, the plate is out and
    /// clicking it sits you down for family dinner (DinnerJoined). The DayDirector does the rest: you sit (SitPoint),
    /// the family comes to the table, the story's questions, then the dinner card, the clock skipping ahead, the full
    /// stomach, and you're up beside the chair (GetUpPoint). Once a day.
    /// </summary>
    public class DinnerSeat : MonoBehaviour, IInteractable {
        [SerializeField] private DayPlan plan;
        [Tooltip( "Hours before DinnerHour that the table is set and you can already sit down." )]
        [SerializeField] private float setEarly = 0.15f;
        [Tooltip( "The plate and glass: shown while dinner is on the table." )]
        [SerializeField] private GameObject[] whileServed;
        [Tooltip( "Where your eyes are sitting in your chair, facing the table." )]
        [SerializeField] private Transform sitPoint;
        [Tooltip( "Where you stand after dinner, beside the chair, facing the way to go." )]
        [SerializeField] private Transform getUpPoint;

        [Header( "Channels" )]
        [SerializeField] private ClockChannel clockTicked;
        [SerializeField] private VoidEventChannel dinnerJoined;

        private int day = int.MinValue;
        private float hour;
        private int joinedOnDay = int.MinValue;
        private int shown = -1;     // -1 unknown, 0 hidden, 1 served

        private bool Open => hour >= plan.DinnerHour - setEarly && hour < plan.DinnerHour + plan.DinnerWindowHours && joinedOnDay != day;

        public Transform SitPoint => sitPoint;
        public Transform GetUpPoint => getUpPoint;

        public string Prompt => "Sit down for dinner";
        public float HoldTime => 0f;

        private void OnEnable() { clockTicked.Subscribe( OnClock ); }
        private void OnDisable() { clockTicked.Unsubscribe( OnClock ); }

        private void OnClock( ClockTime time ) {
            day = time.Day;
            hour = time.Hour;
            Refresh();
        }

        public bool CanInteract( IInteractor who ) { return Open; }

        public void Interact( IInteractor who ) {
            if ( !Open ) { return; }
            joinedOnDay = day;
            dinnerJoined.Raise();
            Refresh();
        }

        private void Refresh() {
            int state = Open ? 1 : 0;
            if ( state == shown ) { return; }
            shown = state;
            foreach ( GameObject go in whileServed ) {
                if ( go != null ) { go.SetActive( state == 1 ); }
            }
        }
    }
}
