using System;
using UnityEngine;
using UnityEngine.Serialization;
using TroUble.Data;

namespace TroUble.Interaction {
    /// <summary>
    /// A place to tuck into: a vent, a box, a closet. Crouch while looking at it to squeeze in; crouch again
    /// (or click) to climb out. With a max hide time it pushes you out when the time is up (the bathroom, later).
    /// A crawl vent has an opening: the tighter it is on you, the longer the squeeze, and the prompt warns you when
    /// it's tight. Too small and you don't fit (later, with growth: you get stuck halfway).
    /// Inside, the view can be held to looking out through the grate.
    /// </summary>
    public class HidingSpot : MonoBehaviour, IHideSpot {
        [SerializeField] private Transform viewPoint;   // where the eyes go, facing the way it faces
        [SerializeField] private Transform exitPoint;   // where the feet land on the way out
        [SerializeField] private string enterPrompt = "Hide";
        [SerializeField] private string exitPrompt = "Climb out";
        [Tooltip( "Seconds of holding crouch to get in when there's room to spare." )]
        [FormerlySerializedAs( "holdTime" )]
        [SerializeField] private float squeezeTime = 0f;
        [SerializeField] private float maxHideTime = 0f;    // 0 = stay as long as you like
        [SerializeField] private SfxCue enterSound;     // optional: vent scrape, closet rustle
        [SerializeField] private SfxCue exitSound;

        [Header( "Vent fit" )]
        [Tooltip( "Smallest side of the way in (m). 0 = anyone fits (a box, a closet)." )]
        [SerializeField] private float opening = 0f;
        [Tooltip( "Room to spare (opening minus shoulders, m) at which it's an easy squeeze." )]
        [SerializeField] private float roomySlack = 0.25f;
        [Tooltip( "Extra seconds of squeezing at the tightest fit." )]
        [SerializeField] private float tightExtra = 2f;
        [Tooltip( "Less room to spare than this and the prompt warns you." )]
        [SerializeField] private float tightSlack = 0.08f;
        [SerializeField] private string tightPrompt = "Squeeze in (tight)";
        [Tooltip( "Off until growth exists: when on, too small means stuck halfway (GotStuck) instead of no way in." )]
        [SerializeField] private bool canGetStuck = false;

        [Header( "View from inside" )]
        [SerializeField] private bool limitLook = false;
        [Tooltip( "Degrees you can turn either side of looking straight out." )]
        [SerializeField] private float lookAround = 40f;
        [SerializeField] private float lookUp = 15f;
        [SerializeField] private float lookDown = 25f;

        private IInteractor occupant;
        private IInteractor lastAsked;
        private float timer;

        /// <summary>Squeezed in when too small (only with canGetStuck). For growth, later: legs sticking out.</summary>
        public event Action<IInteractor> GotStuck;

        public bool Occupied => occupant != null;
        public float Opening => opening;
        public string HidePrompt => IsTight( lastAsked ) ? tightPrompt : enterPrompt;
        public string ExitPrompt => exitPrompt;
        public float SqueezeTime => SqueezeTimeFor( lastAsked );

        /// <summary>Room to spare for this body (m); infinite where size doesn't matter.</summary>
        public float Slack( IInteractor who ) {
            if ( opening <= 0f || who == null ) { return float.PositiveInfinity; }
            return opening - who.BodyWidth;
        }

        public bool Fits( IInteractor who ) => Slack( who ) >= 0f;
        public bool IsTight( IInteractor who ) => Slack( who ) < tightSlack;

        /// <summary>How long getting in takes for this body: the base time, plus more the tighter it is.</summary>
        public float SqueezeTimeFor( IInteractor who ) {
            float slack = Slack( who );
            if ( float.IsPositiveInfinity( slack ) ) { return squeezeTime; }
            float tightness = 1f - Mathf.Clamp01( slack / Mathf.Max( 0.01f, roomySlack ) );
            return squeezeTime + tightExtra * tightness;
        }

        public bool CanHide( IInteractor who ) {
            lastAsked = who;
            return !Occupied && ( Fits( who ) || canGetStuck );
        }

        public void Enter( IInteractor who ) {
            if ( Occupied ) { return; }
            if ( !Fits( who ) ) {
                if ( canGetStuck ) { GotStuck?.Invoke( who ); }
                return;
            }
            occupant = who;
            timer = 0f;
            who.SetHidden( true, viewPoint );
            if ( limitLook ) { who.LimitLook( lookAround, lookUp, lookDown ); }
            if ( enterSound != null ) { enterSound.PlayAt( transform.position ); }
        }

        public void Exit() {
            if ( !Occupied ) { return; }
            IInteractor who = occupant;
            occupant = null;
            who.SetHidden( false, exitPoint );
            if ( exitSound != null ) { exitSound.PlayAt( transform.position ); }
        }

        private void Update() {
            if ( !Occupied || maxHideTime <= 0f ) { return; }
            timer += Time.deltaTime;
            if ( timer >= maxHideTime ) { Exit(); }
        }
    }
}
