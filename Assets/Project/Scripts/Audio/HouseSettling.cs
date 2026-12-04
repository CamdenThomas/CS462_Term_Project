using UnityEngine;
using TroUble.Data;
using TroUble.Events;

namespace TroUble.Audio {
    /// <summary>
    /// Every so often the house groans somewhere: a joist under the stairs, the attic over the hall, a wall in an empty
    /// room. Mostly the deep groan, sometimes a slow creak of timber instead. More often in the evening as it cools, which is the explanation if anyone asks. Never right beside the
    /// player (that would sound like a step) and never too far to hear. Parents don't react to these.
    /// Put spots as children; the sound picks one of them each time.
    /// </summary>
    public class HouseSettling : MonoBehaviour {
        [SerializeField] private SfxCue groan;
        [Tooltip( "Optional. A slow creak of timber, played instead of the groan some of the time." )]
        [SerializeField] private SfxCue creak;
        [SerializeField, Range( 0f, 1f )] private float creakShare = 0.35f;
        [Tooltip( "Seconds between groans, picked at random in this range." )]
        [SerializeField] private Vector2 every = new( 30f, 80f );
        [Tooltip( "From this hour until morning it settles this many times as often." )]
        [SerializeField, Range( 0f, 24f )] private float eveningFrom = 18f;
        [SerializeField, Range( 0f, 24f )] private float morningAt = 6f;
        [SerializeField] private float eveningRate = 2f;
        [Tooltip( "Only spots between these distances from the listener (metres)." )]
        [SerializeField] private Vector2 distance = new( 3f, 11f );
        [SerializeField, Range( 0f, 1f )] private float volume = 0.6f;
        [SerializeField] private ClockChannel clockTicked;

        private Transform[] spots = System.Array.Empty<Transform>();
        private AudioListener listener;
        private float hour = 12f;
        private float timer;

        public Vector3 LastSpot { get; private set; }
        public string LastSound { get; private set; }

        private void Awake() {
            spots = new Transform[transform.childCount];
            for ( int i = 0; i < spots.Length; i++ ) { spots[i] = transform.GetChild( i ); }
            timer = Random.Range( every.x, every.y );
        }

        private void OnEnable() { if ( clockTicked != null ) { clockTicked.Subscribe( OnClock ); } }
        private void OnDisable() { if ( clockTicked != null ) { clockTicked.Unsubscribe( OnClock ); } }
        private void OnClock( ClockTime time ) { hour = Mathf.Repeat( time.Hour, 24f ); }

        private bool Evening => eveningFrom > morningAt ? hour >= eveningFrom || hour < morningAt : hour >= eveningFrom && hour < morningAt;

        private void Update() {
            timer -= Time.deltaTime * ( Evening ? eveningRate : 1f );
            if ( timer > 0f ) { return; }
            timer = Random.Range( every.x, every.y );
            Groan();
        }

        /// <summary>Groan now from a fitting spot. False if no spot is at a good distance.</summary>
        public bool Groan() {
            if ( groan == null || spots.Length == 0 ) { return false; }
            if ( listener == null ) { listener = FindAnyObjectByType<AudioListener>(); }
            Vector3 ear = listener != null ? listener.transform.position : transform.position;
            int start = Random.Range( 0, spots.Length );
            Transform fallback = null;
            float fallbackMiss = float.MaxValue;
            for ( int k = 0; k < spots.Length; k++ ) {
                Transform s = spots[( start + k ) % spots.Length];
                float d = Vector3.Distance( s.position, ear );
                if ( d >= distance.x && d <= distance.y ) { Play( s ); return true; }
                // None in range (you're in a far corner): the closest one that isn't right beside you will do.
                float miss = d < distance.x ? float.MaxValue : d - distance.y;
                if ( miss < fallbackMiss ) { fallbackMiss = miss; fallback = s; }
            }
            if ( fallback == null ) { return false; }
            Play( fallback );
            return true;
        }

        private void Play( Transform spot ) {
            LastSpot = spot.position;
            SfxCue cue = creak != null && Random.value < creakShare ? creak : groan;
            LastSound = cue.name;
            cue.PlayAt( spot.position, volume );
        }
    }
}
