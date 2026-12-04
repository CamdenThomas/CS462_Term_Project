using UnityEngine;
using UnityEngine.Audio;
using TroUble.Data;

namespace TroUble.Audio {
    /// <summary>
    /// A sound the house makes by itself, looping from one spot: the fridge, a buzzing tube, the kitchen clock, a TV.
    /// With no music in normal play these carry the mood, so keep them quiet: you notice them when the house is still.
    /// It can follow a light (a tube only buzzes while lit, a dying bulb crackles as it stutters) and it can run in
    /// cycles (the fridge compressor runs for a minute or two, shudders to a stop, rests, starts again).
    /// Goes quiet with its GameObject, so a TV's sound can sit under the part that switches off. Walls and closed doors
    /// muffle it (SoundOcclusion).
    /// </summary>
    [RequireComponent( typeof( AudioSource ) )]
    public class AmbientSound : MonoBehaviour {
        [SerializeField] private ProceduralSound.Kind sound = ProceduralSound.Kind.FridgeHum;
        [Tooltip( "Optional. A recording to loop instead of the generated sound." )]
        [SerializeField] private AudioClip recording;
        [SerializeField] private AudioMixerGroup output;
        [SerializeField, Range( 0f, 1f )] private float volume = 0.2f;
        [SerializeField] private float minDistance = 0.6f;
        [Tooltip( "Beyond this many metres it can't be heard." )]
        [SerializeField] private float maxDistance = 6f;

        [Header( "Following a light" )]
        [Tooltip( "Optional. Only plays while this light is on, and dips with it when it flickers." )]
        [SerializeField] private Light followLight;

        [Header( "Running in cycles" )]
        [Tooltip( "Seconds it runs before resting, picked at random. Zero = it never rests." )]
        [SerializeField] private Vector2 runFor = Vector2.zero;
        [SerializeField] private Vector2 restFor = new( 25f, 60f );
        [Tooltip( "Optional. Played when it stops running (the fridge's shudder)." )]
        [SerializeField] private SfxCue stopSound;
        [Tooltip( "Seconds to fade in when it starts running again." )]
        [SerializeField] private float spinUp = 1.5f;

        private AudioSource source;
        private float lightPeak;
        private bool running = true;
        private float runLevel = 1f;
        private float switchAt;

        public bool IsRunning => running;

        private void Awake() {
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = minDistance;
            source.maxDistance = maxDistance;
            source.dopplerLevel = 0f;
            if ( output != null ) { source.outputAudioMixerGroup = output; }
            source.clip = recording != null ? recording : ProceduralSound.Get( sound );
            SoundOcclusion.Attach( source );
            if ( followLight != null ) { lightPeak = followLight.intensity; }
            // Not every fridge in the world starts at the top of its cycle.
            if ( runFor.y > 0f ) { switchAt = Time.time + Random.Range( 0f, runFor.y ); }
        }

        private void OnEnable() {
            if ( source == null || source.clip == null ) { return; }
            source.volume = 0f;
            // Start somewhere in the loop, so two of the same don't play in step.
            source.timeSamples = Random.Range( 0, source.clip.samples );
            source.Play();
            Update();
        }

        private void OnDisable() {
            if ( source != null ) { source.Stop(); }
        }

        private void Update() {
            if ( source == null ) { return; }
            Cycle();
            float lit = 1f;
            if ( followLight != null ) {
                // The light's own level is the guide: FlickerLight only ever turns it down from its peak.
                lightPeak = Mathf.Max( lightPeak, followLight.intensity );
                lit = followLight.isActiveAndEnabled && lightPeak > 0f ? Mathf.Clamp01( followLight.intensity / lightPeak ) : 0f;
            }
            source.volume = volume * lit * runLevel;
        }

        private void Cycle() {
            if ( runFor.y <= 0f ) { runLevel = 1f; return; }
            if ( Time.time >= switchAt ) {
                running = !running;
                switchAt = Time.time + ( running ? Random.Range( runFor.x, runFor.y ) : Random.Range( restFor.x, restFor.y ) );
                if ( !running && stopSound != null ) { stopSound.PlayAt( transform.position ); }
            }
            // Stopping is abrupt (the shudder covers it); starting spins up.
            runLevel = running ? Mathf.MoveTowards( runLevel, 1f, Time.deltaTime / Mathf.Max( 0.01f, spinUp ) ) : 0f;
        }

        /// <summary>For tests: stop or start the cycle right now.</summary>
        public void ForceRunning( bool run ) {
            switchAt = Time.time;
            running = !run;
            Cycle();
        }
    }
}
