using UnityEngine;
using TroUble.Data;
using TroUble.Events;

namespace TroUble.Interaction {
    /// <summary>
    /// Your bed. Use it to lie down; while lying, moving gets you up. From bedtime on, holding Use while lying
    /// falls asleep, which ends the day (DayDirector listens for SleepRequested). Lying in bed is not hiding:
    /// a parent who looks in sees a kid in bed, which is exactly what they want to see. Lying down in a made bed
    /// messes it up again (TaskUndone), so making it has to come last.
    /// </summary>
    public class Bed : MonoBehaviour, IInteractable {
        [SerializeField] private Transform eyes;        // on the pillow, looking up and toward the foot of the bed
        [SerializeField] private Transform getUpPoint;  // beside the bed, where the feet land
        [SerializeField] private DayPlan plan;
        [SerializeField] private ClockChannel clockTicked;
        [SerializeField] private VoidEventChannel sleepRequested;
        [SerializeField] private float sleepHoldTime = 1.5f;
        [Tooltip( "The chore that lying down undoes (Make the bed)." )]
        [SerializeField] private TaskData unmakes;
        [SerializeField] private TaskChannel taskUndone;

        private float hour = 12f;
        private IInteractor occupant;

        private bool Occupied => occupant != null && occupant.IsLyingDown;
        private bool SleepTime => plan.IsSleepTime( hour );

        public string Prompt => !Occupied ? "Lie down" : SleepTime ? "Sleep" : "Get up";
        public float HoldTime => Occupied && SleepTime ? sleepHoldTime : 0f;

        private void OnEnable() { clockTicked.Subscribe( OnClock ); }
        private void OnDisable() { clockTicked.Unsubscribe( OnClock ); }
        private void OnClock( ClockTime time ) { hour = time.Hour; }

        public bool CanInteract( IInteractor who ) { return true; }

        public void Interact( IInteractor who ) {
            if ( !who.IsLyingDown ) {
                PutIn( who );
                if ( unmakes != null ) { taskUndone.Raise( unmakes ); }
                return;
            }
            if ( SleepTime ) { sleepRequested.Raise(); }
            else { who.GetUp(); }
        }

        /// <summary>Put someone in this bed (how each morning starts).</summary>
        public void PutIn( IInteractor who ) {
            occupant = who;
            who.LieDown( this, eyes, getUpPoint );
        }

        /// <summary>Where someone stands after getting out of this bed.</summary>
        public Transform GetUpPoint => getUpPoint;
    }
}
