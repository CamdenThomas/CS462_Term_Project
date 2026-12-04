using UnityEngine;
using UnityEngine.Audio;
using TroUble.Data;
using TroUble.Events;

namespace TroUble.Audio {
    /// <summary>
    /// Your old battery toy piano. Its batteries are dying, and once in a long while, in the evening or at night, it
    /// plays the start of its tune by itself, slowing and going flat, and stops partway. It's the batteries. It never
    /// starts while you're standing over it, so you never see a key that nothing pressed.
    /// </summary>
    [RequireComponent( typeof( AudioSource ) )]
    public class ToyPiano : MonoBehaviour {
        [SerializeField] private AudioMixerGroup output;
        [SerializeField, Range( 0f, 1f )] private float volume = 0.45f;
        [SerializeField] private float maxDistance = 11f;
        [Tooltip( "Real minutes between tunes, picked at random. The clock only runs while it's the right time of day." )]
        [SerializeField] private Vector2 everyMinutes = new( 5f, 11f );
        [Tooltip( "It only stirs from this hour until the morning one." )]
        [SerializeField, Range( 0f, 24f )] private float fromHour = 19f;
        [SerializeField, Range( 0f, 24f )] private float untilHour = 7f;
        [Tooltip( "It waits while the listener is this close." )]
        [SerializeField] private float quietWithin = 2.5f;
        [SerializeField] private ClockChannel clockTicked;

        private AudioSource source;
        private AudioListener listener;
        private float hour = 12f;
        private float timer;
        private int lastTake = -1;

        public bool IsPlaying => source != null && source.isPlaying;

        private void Awake() {
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 0.5f;
            source.maxDistance = maxDistance;
            source.dopplerLevel = 0f;
            source.volume = volume;
            if ( output != null ) { source.outputAudioMixerGroup = output; }
            SoundOcclusion.Attach( source );
            Rewind();
        }

        private void OnEnable() { if ( clockTicked != null ) { clockTicked.Subscribe( OnClock ); } }
        private void OnDisable() { if ( clockTicked != null ) { clockTicked.Unsubscribe( OnClock ); } }
        private void OnClock( ClockTime time ) { hour = Mathf.Repeat( time.Hour, 24f ); }

        private bool Stirring => fromHour > untilHour ? hour >= fromHour || hour < untilHour : hour >= fromHour && hour < untilHour;

        private void Rewind() { timer = Random.Range( everyMinutes.x, everyMinutes.y ) * 60f; }

        private void Update() {
            if ( !Stirring || source.isPlaying ) { return; }
            timer -= Time.deltaTime;
            if ( timer > 0f ) { return; }
            if ( listener == null ) { listener = FindAnyObjectByType<AudioListener>(); }
            if ( listener != null && Vector3.Distance( listener.transform.position, transform.position ) < quietWithin ) { return; }
            Play();
        }

        /// <summary>Play a run of the tune now (tests, or a later "it went off when you knocked it").</summary>
        public void Play() {
            int takes = ProceduralSound.Takes( ProceduralSound.Kind.ToyPiano );
            int take = Random.Range( 0, takes );
            if ( take == lastTake ) { take = ( take + 1 ) % takes; }
            lastTake = take;
            source.clip = ProceduralSound.Get( ProceduralSound.Kind.ToyPiano, take );
            source.pitch = Random.Range( 0.97f, 1.01f );
            source.Play();
            Rewind();
        }
    }
}
