using UnityEngine;
using UnityEngine.Serialization;
using TroUble.Data;

namespace TroUble.Interaction {
    /// <summary>
    /// A place to tuck into: a vent, a box, a closet. Crouch while looking at it to squeeze in; crouch again
    /// (or click) to climb out. With a max hide time it pushes you out when the time is up (the bathroom, later).
    /// </summary>
    public class HidingSpot : MonoBehaviour, IHideSpot {
        [SerializeField] private Transform viewPoint;   // where the eyes go, facing the way it faces
        [SerializeField] private Transform exitPoint;   // where the feet land on the way out
        [SerializeField] private string enterPrompt = "Hide";
        [SerializeField] private string exitPrompt = "Climb out";
        [FormerlySerializedAs( "holdTime" )]
        [SerializeField] private float squeezeTime = 0f;
        [SerializeField] private float maxHideTime = 0f;    // 0 = stay as long as you like
        [SerializeField] private SfxCue enterSound;     // optional: vent scrape, closet rustle
        [SerializeField] private SfxCue exitSound;

        private IInteractor occupant;
        private float timer;

        public bool Occupied => occupant != null;
        public string HidePrompt => enterPrompt;
        public string ExitPrompt => exitPrompt;
        public float SqueezeTime => squeezeTime;

        public bool CanHide( IInteractor who ) { return !Occupied; }

        public void Enter( IInteractor who ) {
            if ( Occupied ) { return; }
            occupant = who;
            timer = 0f;
            who.SetHidden( true, viewPoint );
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
