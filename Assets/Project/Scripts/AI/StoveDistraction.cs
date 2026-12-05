using UnityEngine;
using UnityEngine.Audio;
using TroUble.Audio;
using TroUble.Data;
using TroUble.Events;
using TroUble.Interaction;

namespace TroUble.AI {
    /// <summary>
    /// The gas stove. Turn a burner on without lighting it and the kitchen starts filling with gas. Mom smells it within
    /// a few seconds and heads for the stove (past the sink) to turn it off, furious. If she walks by the sink or stove
    /// while it's on, she turns it off on the spot.
    /// On her own she always makes it: the fuse is her walk from wherever she is plus a margin. The house only goes up
    /// if something else holds her up while the gas is on: once she's been busy with anything else (the cup, the tub, a
    /// room check) for Held Up Fuse seconds of gas, that's it. That's an ending. Dad only comes if Mom isn't around at
    /// all (out or asleep). Turning it back off yourself is always safe.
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
        [Tooltip( "Seconds she has to spare: the fuse is the smell delay plus her walk to the stove plus this." )]
        [SerializeField] private float margin = 12f;
        [Tooltip( "The fuse is never shorter than this." )]
        [SerializeField] private float minFuse = 25f;
        [Tooltip( "How long before she smells it, picked at random each time (it replaces Notice Delay)." )]
        [SerializeField] private Vector2 noticeRange = new( 3f, 6f );
        [Tooltip( "Free and this close to the stove (at the sink, say), she turns it off right away." )]
        [SerializeField] private float rightThere = 2.5f;
        [Tooltip( "Seconds of gas while Mom is busy with something else (not the stove) before it goes up." )]
        [SerializeField] private float heldUpFuse = 8f;
        [SerializeField] private EndingChannel endingReached;
        [SerializeField] private EndingData ending;

        private AudioSource hiss;
        private Quaternion knobClosed;
        private bool on;
        private bool sheTurnedItOff;
        private float fuse = float.PositiveInfinity;
        private float heldUp;

        public string Prompt => on ? "Turn off the stove" : "Turn on the stove";
        public float HoldTime => 0f;
        /// <summary>Gas is coming out.</summary>
        public bool GasOn => on;
        /// <summary>Seconds of gas so far.</summary>
        public float Gas { get; private set; }
        public float Fuse => fuse;
        /// <summary>Seconds of gas so far while Mom was busy with something else.</summary>
        public float HeldUp => heldUp;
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
                heldUp = 0f;
                fuse = FuseNow( noticeDelay );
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

        // Fixed without anyone coming means the day rolled over: it was turned off overnight, quietly.
        protected override void OnFixed() { SetGas( false ); }

        // Mom first. Dad only if she can't come at all (out, asleep): not when she's busy with something else, since
        // keeping her busy is the whole trick.
        protected override bool Wants( ParentAI parent ) {
            ParentAI mom = Mom;
            if ( mom == null || parent == mom ) { return true; }
            return !mom.Available && !mom.OnErrand;
        }

        private ParentAI Mom {
            get { foreach ( ParentAI p in responders ) { if ( p != null ) { return p; } } return null; }
        }

        /// <summary>Seconds until it goes up: the smell delay, the walk for whoever would come, and the margin.</summary>
        private float FuseNow( float smell ) {
            ParentAI who = null;
            foreach ( ParentAI p in responders ) {
                if ( p == null ) { continue; }
                if ( p.Available || p.OnErrand ) { who = p; break; }
            }
            if ( who == null ) { return float.PositiveInfinity; }   // nobody home who could ever come: it just leaks
            float walk = WalkTime( who );
            return Mathf.Max( minFuse, smell + walk + margin );
        }

        private float WalkTime( ParentAI p ) {
            Vector3 to = fixSpot != null ? fixSpot.position : transform.position;
            float length = Vector3.Distance( p.transform.position, to ) * 1.4f;
            var path = new UnityEngine.AI.NavMeshPath();
            if ( UnityEngine.AI.NavMesh.CalculatePath( p.transform.position, to, UnityEngine.AI.NavMesh.AllAreas, path ) && path.corners.Length > 1 ) {
                length = 0f;
                for ( int i = 1; i < path.corners.Length; i++ ) { length += Vector3.Distance( path.corners[i - 1], path.corners[i] ); }
            }
            float speed = p.TryGetComponent( out UnityEngine.AI.NavMeshAgent agent ) ? agent.speed : 1.4f;
            return length / Mathf.Max( 0.3f, speed * Mathf.Max( 0.5f, pace ) );
        }

        protected override void Update() {
            base.Update();
            if ( Exploded ) { return; }
            if ( on ) {
                Gas += Time.deltaTime;
                if ( Gas >= fuse ) { Blow(); return; }
                ParentAI mom = Mom;
                // Something else has her: every second of that is a second she isn't coming.
                if ( mom != null && mom.OnErrand && Responder != mom ) {
                    heldUp += Time.deltaTime;
                    if ( heldUp >= heldUpFuse ) { Blow(); return; }
                }
                // Passing the sink, she smells it straight away.
                if ( Responder == null && mom != null && mom.Available &&
                     Vector3.Distance( mom.transform.position, transform.position ) < rightThere ) { NoticeNow(); }
            } else {
                // An open kitchen airs out, slowly.
                Gas = Mathf.Max( 0f, Gas - Time.deltaTime * 0.5f );
            }
            // The hiss gets a little louder as the room fills (it doesn't really, but you start to notice it).
            float target = on ? hissVolume * ( 0.6f + 0.4f * Mathf.Clamp01( Gas / Mathf.Min( fuse, 90f ) ) ) : 0f;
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
