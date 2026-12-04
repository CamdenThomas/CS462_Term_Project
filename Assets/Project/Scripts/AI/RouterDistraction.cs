using UnityEngine;
using TroUble.Data;
using TroUble.Interaction;

namespace TroUble.AI {
    /// <summary>
    /// The Wi-Fi router in the study. Pull the plug and the lights go out; a little later Dad (or Mom) notices, stomps
    /// upstairs and spends a good while getting it back: the lights come on one by one, then it beeps. Long, and
    /// they're cross about it.
    /// </summary>
    public class RouterDistraction : Distraction, IInteractable {
        private static readonly int EmissionId = Shader.PropertyToID( "_EmissionColor" );
        private static readonly int BaseColorId = Shader.PropertyToID( "_BaseColor" );

        [Header( "Router" )]
        [SerializeField] private Renderer[] leds;
        [SerializeField] private SfxCue unplugSound;
        [SerializeField] private SfxCue bootSound;
        [SerializeField] private float unplugTime = 0.6f;

        private MaterialPropertyBlock dark;
        private bool booting;
        private float bootT;

        public string Prompt => Broken ? "" : "Unplug the router";
        public float HoldTime => unplugTime;
        /// <summary>For tests: how many lights are on.</summary>
        public int LitCount { get; private set; }

        private void Awake() {
            dark = new MaterialPropertyBlock();
            SetLit( leds.Length );
        }

        public bool CanInteract( IInteractor who ) => !Broken;

        public void Interact( IInteractor who ) {
            if ( !Trigger() ) { return; }
            if ( unplugSound != null ) { unplugSound.PlayAt( transform.position ); }
        }

        protected override void OnBreak() { booting = false; SetLit( 0 ); }

        protected override void OnFixing() { booting = true; bootT = 0f; }

        protected override void Update() {
            base.Update();
            if ( !booting || !Broken ) { return; }
            // Plugged back in: the lights come up one at a time over the fix, the newest one blinking.
            bootT += Time.deltaTime / Mathf.Max( 0.1f, fixTime );
            int lit = Mathf.Clamp( Mathf.FloorToInt( bootT * ( leds.Length + 1 ) ), 0, leds.Length );
            bool blinkOff = lit > 0 && lit < leds.Length && Mathf.Repeat( Time.time * 2.5f, 1f ) > 0.5f;
            SetLit( blinkOff ? lit - 1 : lit );
        }

        protected override void OnFixed() {
            booting = false;
            SetLit( leds.Length );
            if ( bootSound != null ) { bootSound.PlayAt( transform.position ); }
        }

        private void SetLit( int count ) {
            LitCount = count;
            for ( int i = 0; i < leds.Length; i++ ) {
                if ( leds[i] == null ) { continue; }
                if ( i < count ) {
                    leds[i].SetPropertyBlock( null );
                } else {
                    leds[i].GetPropertyBlock( dark );
                    dark.SetColor( EmissionId, Color.black );
                    dark.SetColor( BaseColorId, new Color( 0.05f, 0.07f, 0.05f ) );
                    leds[i].SetPropertyBlock( dark );
                }
            }
        }
    }
}
