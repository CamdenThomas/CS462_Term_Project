using UnityEngine;
using UnityEngine.Audio;
using TroUble.Audio;
using TroUble.Data;
using TroUble.Events;
using TroUble.Interaction;

namespace TroUble.AI {
    /// <summary>
    /// The gas stove. Turn a burner on without lighting it and the kitchen starts filling with gas. Sooner or later
    /// Mom smells it and runs in to turn it off, which gets her into the kitchen, and she's furious about it.
    /// The risk: if nobody notices in time (she's slow to smell it, she's busy, asleep or out), the house goes up.
    /// That's an ending. Turning it back off yourself before anyone comes is always safe.
    /// </summary>
    public class StoveDistraction : Distraction, IInteractable {
        [Header( "Stove" )]
        [Tooltip( "The knob that turns when the gas is on." )]
        [SerializeField] private Transform knob;
        [Tooltip( "Where the hiss comes from (the burner)." )]
        [SerializeField] private Transform burner;
        [SerializeField] private AudioMixerGroup output;
        [SerializeField, Range( 0f, 1f )] private float hissVolume = 0.3f;
        [SerializeField] private float hissDistance = 7f;
        [SerializeField] private SfxCue knobSound;

        [Header( "Danger" )]
        [Tooltip( "Seconds of gas before it goes up. Someone has to get there and turn it off first." )]
        [SerializeField] private float fuse = 75f;
        [Tooltip( "How long before anyone smells it, picked at random each time (it replaces Notice Delay)." )]
        [SerializeField] private Vector2 noticeRange = new( 12f, 55f );
        [SerializeField] private EndingChannel endingReached;
        [SerializeField] private EndingData ending;

        private AudioSource hiss;
        private Quaternion knobClosed;
        private bool on;
        private bool sheTurnedItOff;

        public string Prompt => on ? "Turn off the stove" : "Turn on the stove";
        public float HoldTime => 0f;
        /// <summary>Gas is coming out.</summary>
        public bool GasOn => on;
        /// <summary>Seconds of gas so far.</summary>
        public float Gas { get; private set; }
        public float Fuse => fuse;
        public bool Exploded { get; private set; }

        private void Awake() {
            if ( knob != null ) { knobClosed = knob.localRotation; }
            Transform at = burner != null ? burner : transform;
            hiss = at.gameObject.AddComponent<AudioSource>();
            hiss.clip = ProceduralSound.Get( ProceduralSound.Kind.GasHiss );
            hiss.loop = true;
            hiss.playOnAwake = false;
            hiss.spatialBlend = 1f;
            hiss.rolloffMode = AudioRolloffMode.Linear;
            hiss.minDistance = 0.5f;
            hiss.maxDistance = hissDistance;
            hiss.dopplerLevel = 0f;
            hiss.outputAudioMixerGroup = output;
            hiss.volume = 0f;
            SoundOcclusion.Attach( hiss );
        }

        public bool CanInteract( IInteractor who ) => !Exploded && ( on || !Broken );

        public void Interact( IInteractor who ) {
            if ( on ) {
                // Thought better of it. If nobody's on the way yet, nobody ever knew.
                SetGas( false );
                Forget();
            } else {
                noticeDelay = Random.Range( noticeRange.x, Mathf.Max( noticeRange.x, noticeRange.y ) );
                sheTurnedItOff = false;
                if ( !Trigger() ) { return; }
            }
            if ( knobSound != null ) { knobSound.PlayAt( knob != null ? knob.position : transform.position ); }
        }

        protected override void OnBreak() { SetGas( true ); }

        // She turns it off the moment she gets there, then opens the window and stands there being angry.
        protected override void OnFixing() {
            sheTurnedItOff = true;
            if ( on && knobSound != null ) { knobSound.PlayAt( knob != null ? knob.position : transform.position ); }
            SetGas( false );
        }

        protected override void OnFixed() {
            // Fixed without anyone coming means the day rolled over with the gas still on: nobody fixed that.
            if ( on && !sheTurnedItOff ) { Blow(); return; }
            SetGas( false );
        }

        protected override void Update() {
            base.Update();
            if ( Exploded ) { return; }
            if ( on ) {
                Gas += Time.deltaTime;
                if ( Gas >= fuse ) { Blow(); return; }
            } else {
                // An open kitchen airs out, slowly.
                Gas = Mathf.Max( 0f, Gas - Time.deltaTime * 0.5f );
            }
            // The hiss gets a little louder as the room fills (it doesn't really, but you start to notice it).
            float target = on ? hissVolume * ( 0.6f + 0.4f * Mathf.Clamp01( Gas / fuse ) ) : 0f;
            hiss.volume = Mathf.MoveTowards( hiss.volume, target, Time.deltaTime * hissVolume / 0.4f );
            if ( target <= 0f && hiss.volume <= 0f && hiss.isPlaying ) { hiss.Stop(); }
        }

        private void SetGas( bool value ) {
            on = value;
            if ( knob != null ) { knob.localRotation = value ? knobClosed * Quaternion.Euler( 0f, 90f, 0f ) : knobClosed; }
            if ( value && !hiss.isPlaying ) { hiss.Play(); }
        }

        /// <summary>Nobody came. (Public for tests.)</summary>
        public void Blow() {
            if ( Exploded ) { return; }
            Exploded = true;
            on = false;
            hiss.Stop();
            // A blinding flash from the stove for the moment before the screen takes over.
            var flash = new GameObject( "Blast" ).AddComponent<Light>();
            flash.transform.position = ( burner != null ? burner.position : transform.position ) + Vector3.up * 0.5f;
            flash.type = LightType.Point;
            flash.color = new Color( 1f, 0.62f, 0.25f );
            flash.intensity = 60f;
            flash.range = 40f;
            flash.shadows = LightShadows.None;
            if ( endingReached != null ) { endingReached.Raise( ending ); }
        }
    }
}
