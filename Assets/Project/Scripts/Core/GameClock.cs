using UnityEngine;
using TroUble.Data;
using TroUble.Events;

namespace TroUble.Core {
    /// <summary>
    /// The in-game time. Runs at the DayPlan's speed for the current phase, stops whenever the game is frozen
    /// (it uses scaled time), and raises ClockTicked once per in-game minute and DayPhaseChanged when the phase
    /// turns over. DayDirector sets and starts it; everything else only listens.
    /// Hour keeps counting past 24 until the day ends, so 25.5 means 1:30 AM that same night.
    /// </summary>
    public class GameClock : MonoBehaviour {
        [SerializeField] private DayPlan plan;
        [SerializeField] private ClockChannel clockTicked;
        [SerializeField] private DayPhaseChannel phaseChanged;

        [Header( "Debug (editor and development builds): ] = +1 hour, \\ = 10x speed" )]
        [SerializeField] private bool debugKeys = true;

        private int lastMinute = int.MinValue;
        private bool hasPhase;
        private float speed = 1f;

        public int Day { get; private set; }
        public float Hour { get; private set; }
        public DayPhase Phase { get; private set; }
        public bool Running { get; private set; }

        public ClockTime Now => new ClockTime { Day = Day, DayName = plan.DayName( Day ), Hour = Hour, Phase = Phase };

        public void Set( int day, float hour ) {
            Day = day;
            Hour = hour;
            Publish( true );
        }

        public void Run() { Running = true; }
        public void Stop() { Running = false; }

        private void Update() {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if ( debugKeys ) { DebugKeys(); }
#endif
            if ( !Running ) { return; }
            Hour += Time.deltaTime * speed / ( plan.MinutesPerHour( Phase ) * 60f );
            Publish( false );
        }

        private void Publish( bool force ) {
            DayPhase phase = plan.PhaseAt( Hour );
            if ( !hasPhase || phase != Phase ) {
                Phase = phase;
                hasPhase = true;
                if ( phaseChanged != null ) { phaseChanged.Raise( phase ); }
            }

            int minute = Mathf.FloorToInt( Hour * 60f );
            if ( !force && minute == lastMinute ) { return; }
            lastMinute = minute;
            clockTicked.Raise( Now );
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private void DebugKeys() {
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if ( keyboard == null ) { return; }
            if ( keyboard.rightBracketKey.wasPressedThisFrame && Running ) {
                Hour += 1f;
                Publish( true );
            }
            if ( keyboard.backslashKey.wasPressedThisFrame ) {
                speed = speed > 1f ? 1f : 10f;
                Debug.Log( $"GameClock: speed x{speed}" );
            }
        }
#endif
    }
}
