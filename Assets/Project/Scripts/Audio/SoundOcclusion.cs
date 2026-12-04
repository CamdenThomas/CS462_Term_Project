using UnityEngine;
using TroUble.Data;

namespace TroUble.Audio {
    /// <summary>
    /// Muffles a sound by what stands between it and your ears. Ten times a second a line is drawn from the listener
    /// to the sound; every wall, floor or closed door it passes through takes off more of the highs and some of the
    /// level. Open a door and the room behind it comes through clear; a creak downstairs comes up dull through
    /// the floor. The thing the sound is inside, or right up against (the fridge's own body round its hum), doesn't count.
    /// Every SfxCue sound gets one automatically, and so do AmbientSound, ToyPiano and parents' voices.
    /// </summary>
    [RequireComponent( typeof( AudioSource ) )]
    public class SoundOcclusion : MonoBehaviour {
        [Tooltip( "Low-pass cutoff (Hz) with 0, 1, 2 and 3 or more things in the way." )]
        [SerializeField] private float[] cutoffByWalls = { 22000f, 1300f, 600f, 350f };
        [Tooltip( "Level with 0, 1, 2 and 3 or more things in the way." )]
        [SerializeField] private float[] gainByWalls = { 1f, 0.6f, 0.38f, 0.25f };
        [Tooltip( "What blocks sound: walls, floors and doors are on Default." )]
        [SerializeField] private LayerMask blockers = 1;
        [Tooltip( "Anything this close to the sound is its own casing and doesn't muffle it." )]
        [SerializeField] private float ignoreNear = 0.35f;
        [Tooltip( "How fast it eases to a new amount, per second." )]
        [SerializeField] private float ease = 10f;

        private static readonly RaycastHit[] hits = new RaycastHit[16];
        private static AudioListener listener;

        private AudioSource source;
        private AudioLowPassFilter lowPass;
        private float cutoff = 22000f;
        private float gain = 1f;             // eased on the main thread
        private volatile float audioGain = 1f; // read by the audio thread
        private float lastAudioGain = 1f;    // audio thread only
        private float nextCheck;

        /// <summary>Never muffled: the sound is in the walls (the house settling).</summary>
        public bool ThroughWalls { get; set; }

        /// <summary>Walls, floors and closed doors between the listener and the sound at the last check.</summary>
        public int Walls { get; private set; }
        public float Cutoff => cutoff;

        [RuntimeInitializeOnLoadMethod( RuntimeInitializeLoadType.SubsystemRegistration )]
        private static void Install() {
            listener = null;
            SfxCue.Played -= OnCuePlayed;
            SfxCue.Played += OnCuePlayed;
        }

        // Pool sources are shared by every cue, so each play says whether this one goes through walls.
        private static void OnCuePlayed( SfxCue cue, AudioSource s ) {
            SoundOcclusion o = Attach( s );
            o.ThroughWalls = cue.InTheWalls;
            o.Snap();
        }

        /// <summary>The occlusion on this source, added if it has none.</summary>
        public static SoundOcclusion Attach( AudioSource s ) {
            if ( s == null ) { return null; }
            if ( !s.TryGetComponent( out SoundOcclusion o ) ) { o = s.gameObject.AddComponent<SoundOcclusion>(); }
            return o;
        }

        private void Awake() {
            source = GetComponent<AudioSource>();
            if ( !TryGetComponent( out lowPass ) ) { lowPass = gameObject.AddComponent<AudioLowPassFilter>(); }
            lowPass.cutoffFrequency = cutoff;
        }

        private void OnEnable() { Snap(); }

        /// <summary>Measure now and jump straight there (a sound just started: no unmuffled first moment).</summary>
        public void Snap() {
            if ( source == null ) { return; }
            Measure();
            cutoff = Target( cutoffByWalls );
            gain = Target( gainByWalls );
            Apply();
            lastAudioGain = gain;
        }

        private void Update() {
            if ( !source.isPlaying ) { return; }
            if ( Time.unscaledTime >= nextCheck ) { Measure(); }
            float k = 1f - Mathf.Exp( -ease * Time.unscaledDeltaTime );
            // Ease the cutoff in octaves, so 22 kHz to 1 kHz doesn't race through the part you can hear.
            cutoff = Mathf.Exp( Mathf.Lerp( Mathf.Log( cutoff ), Mathf.Log( Target( cutoffByWalls ) ), k ) );
            gain = Mathf.Lerp( gain, Target( gainByWalls ), k );
            Apply();
        }

        private void Apply() {
            lowPass.cutoffFrequency = cutoff;
            lowPass.enabled = cutoff < 21000f;
            audioGain = gain;
        }

        private float Target( float[] table ) => table.Length == 0 ? 1f : table[Mathf.Min( Walls, table.Length - 1 )];

        private void Measure() {
            nextCheck = Time.unscaledTime + 0.1f + Random.value * 0.02f;   // spread the checks out
            Walls = 0;
            if ( ThroughWalls || source.spatialBlend < 0.5f ) { return; }   // flat UI sounds aren't anywhere
            if ( listener == null || !listener.isActiveAndEnabled ) { listener = FindAnyObjectByType<AudioListener>(); }
            if ( listener == null ) { return; }
            Vector3 from = listener.transform.position;
            Vector3 to = transform.position;
            float distance = Vector3.Distance( from, to );
            if ( distance < 0.01f ) { return; }
            int n = Physics.RaycastNonAlloc( from, ( to - from ) / distance, hits, distance, blockers, QueryTriggerInteraction.Ignore );
            int walls = 0;
            for ( int i = 0; i < n; i++ ) {
                // The thing the sound is inside (the fridge round its hum, the TV round its speaker) isn't in the way.
                if ( hits[i].distance >= distance - ignoreNear || hits[i].collider.bounds.Contains( to ) ) { continue; }
                walls++;
            }
            Walls = walls;
        }

        // The level change happens here, on the sound itself, so it works whatever else sets the source's volume.
        private void OnAudioFilterRead( float[] data, int channels ) {
            float target = audioGain;
            float g = lastAudioGain;
            int frames = data.Length / Mathf.Max( 1, channels );
            float step = frames > 0 ? ( target - g ) / frames : 0f;
            for ( int f = 0, i = 0; f < frames; f++ ) {
                g += step;
                for ( int c = 0; c < channels; c++, i++ ) { data[i] *= g; }
            }
            lastAudioGain = target;
        }
    }
}
