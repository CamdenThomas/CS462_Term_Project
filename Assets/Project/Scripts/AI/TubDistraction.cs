using UnityEngine;
using UnityEngine.Audio;
using TroUble.Audio;
using TroUble.Data;
using TroUble.Interaction;

namespace TroUble.AI {
    /// <summary>
    /// The bathtub upstairs. Turn the tap on and leave it running: once it's been going a while, Mom hears it and
    /// comes up to turn it off and mop up. A way to get her upstairs.
    /// </summary>
    public class TubDistraction : Distraction, IInteractable {
        [Header( "Tub" )]
        [Tooltip( "The water falling from the tap: shown while it runs." )]
        [SerializeField] private GameObject stream;
        [Tooltip( "Where the sound comes from (the tap)." )]
        [SerializeField] private Transform tap;
        [SerializeField] private AudioMixerGroup output;
        [SerializeField, Range( 0f, 1f )] private float volume = 0.55f;
        [SerializeField] private float maxDistance = 16f;
        [SerializeField] private SfxCue tapSound;

        private AudioSource water;
        private float target;

        public string Prompt => "Turn on the tap";
        public float HoldTime => 0f;
        public bool Running => target > 0f;
        public override bool Going => Running;

        private void Awake() {
            Transform at = tap != null ? tap : transform;
            water = at.gameObject.AddComponent<AudioSource>();
            water.clip = ProceduralSound.Get( ProceduralSound.Kind.Water );
            water.loop = true;
            water.playOnAwake = false;
            water.spatialBlend = 1f;
            water.rolloffMode = AudioRolloffMode.Linear;
            water.minDistance = 1f;
            water.maxDistance = maxDistance;
            water.dopplerLevel = 0f;
            water.outputAudioMixerGroup = output;
            water.volume = 0f;
            SoundOcclusion.Attach( water );
            if ( stream != null ) { stream.SetActive( false ); }
        }

        public bool CanInteract( IInteractor who ) => !Broken;

        public void Interact( IInteractor who ) {
            if ( !Trigger() ) { return; }
            if ( tapSound != null ) { tapSound.PlayAt( tap != null ? tap.position : transform.position ); }
        }

        protected override void OnBreak() { SetRunning( true ); }

        // She turns it off as soon as she gets there, then mops.
        protected override void OnFixing() {
            SetRunning( false );
            if ( tapSound != null ) { tapSound.PlayAt( tap != null ? tap.position : transform.position ); }
        }

        protected override void OnFixed() { SetRunning( false ); }

        private void SetRunning( bool on ) {
            target = on ? volume : 0f;
            if ( stream != null ) { stream.SetActive( on ); }
            if ( on && !water.isPlaying ) { water.Play(); }
        }

        protected override void Update() {
            base.Update();
            if ( water == null ) { return; }
            water.volume = Mathf.MoveTowards( water.volume, target, Time.deltaTime * volume / 0.6f );
            if ( target <= 0f && water.volume <= 0f && water.isPlaying ) { water.Stop(); }
        }
    }
}
