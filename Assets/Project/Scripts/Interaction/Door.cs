using UnityEngine;
using TroUble.Data;

namespace TroUble.Interaction {
    /// <summary>
    /// A door or cabinet door. Swings around its hinge between closed and open, and can be locked.
    /// The pose it has in the scene is its closed pose.
    /// </summary>
    public class Door : MonoBehaviour, IInteractable {
        [SerializeField] private Transform hinge;
        [SerializeField] private float openAngle = 100f;
        [SerializeField] private float swingTime = 0.25f;
        [SerializeField] private string openPrompt = "Open";
        [SerializeField] private string closePrompt = "Close";
        [SerializeField] private float holdTime = 0f;
        [SerializeField] private bool isOpen;
        [SerializeField] private bool isLocked;
        [Tooltip( "A room door people walk through: parents open it when they reach it and close it behind them. Off for cabinets." )]
        [SerializeField] private bool parentsUse;
        [Tooltip( "Start a closed door partly open (left ajar). It still counts as closed: using it swings it the rest of the way open." )]
        [SerializeField, Range( 0f, 1f )] private float startAjar = 0f;

        [Header( "Sound (optional)" )]
        [SerializeField] private SfxCue openSound;
        [SerializeField] private SfxCue closeSound;

        private Quaternion closedRotation;
        private float swing;    // 0 = closed, 1 = fully open
        private float restSwing;    // where "closed" sits: ajar until someone first uses the door

        public string Prompt => isOpen ? closePrompt : openPrompt;
        public float HoldTime => holdTime;
        public bool IsOpen => isOpen;
        public bool ParentsUse => parentsUse;
        /// <summary>The middle of the doorway (where the closed panel sits), even if the door starts ajar.</summary>
        public Vector3 Doorway { get; private set; }

        private void Awake() {
            if ( hinge == null ) { hinge = transform; }
            closedRotation = hinge.localRotation;
            Doorway = PanelCenter();
            restSwing = startAjar;
            swing = isOpen ? 1f : restSwing;
            ApplySwing();
        }

        private void Update() {
            float target = isOpen ? 1f : restSwing;
            if ( Mathf.Approximately( swing, target ) ) { return; }
            swing = Mathf.MoveTowards( swing, target, Time.deltaTime / swingTime );
            ApplySwing();
        }

        // Ease in and out so the door doesn't snap, then turn the hinge around its up axis.
        private void ApplySwing() {
            float angle = openAngle * Mathf.SmoothStep( 0f, 1f, swing );
            hinge.localRotation = closedRotation * Quaternion.Euler( 0f, angle, 0f );
        }

        // Read while the door is still in its scene pose (closed), before any ajar swing is applied.
        private Vector3 PanelCenter() {
            Renderer[] parts = GetComponentsInChildren<Renderer>();
            if ( parts.Length == 0 ) { return transform.position; }
            Bounds b = parts[0].bounds;
            foreach ( Renderer r in parts ) { b.Encapsulate( r.bounds ); }
            return b.center;
        }

        public bool CanInteract( IInteractor who ) { return !isLocked; }

        public void Interact( IInteractor who ) { SetOpen( !isOpen ); }

        /// <summary>Open or close it from code (a parent walking through). Locks don't stop parents.</summary>
        public void SetOpen( bool open ) {
            if ( open == isOpen && restSwing == 0f ) { return; }
            isOpen = open;
            restSwing = 0f;
            SfxCue cue = isOpen ? openSound : closeSound;
            if ( cue != null ) { cue.PlayAt( hinge.position ); }
        }

        public void SetLocked( bool locked ) { isLocked = locked; }
    }
}
