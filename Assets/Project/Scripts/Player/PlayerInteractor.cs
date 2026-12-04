using UnityEngine;
using TroUble.Data;
using TroUble.Events;
using TroUble.Input;
using TroUble.Interaction;

namespace TroUble.Player {
    /// <summary>
    /// Finds what the player is looking at. Use (click) works things: doors, cabinets, pickups, switches.
    /// Crouch works hiding spots, but only a fresh crouch press made while looking at the spot, so walking
    /// past a vent while already crouched never pulls you in. Carrying food with nothing usable in front of you
    /// (or tucked away in a hiding spot), holding Use eats it. Talks to the UI only through channels.
    /// </summary>
    public class PlayerInteractor : MonoBehaviour, IInteractor {
        private enum HoldKind { None, Use, Hide }

        [SerializeField] private InputReader input;
        [SerializeField] private PlayerController controller;
        [SerializeField] private Inventory inventory;
        [SerializeField] private Camera cam;
        [SerializeField] private float reach = 1.6f;
        [SerializeField] private LayerMask mask;
        [SerializeField] private FocusChannel focusChanged;
        [SerializeField] private FloatChannel interactProgress;

        [Header( "Eating what you carry" )]
        [SerializeField] private float eatTime = 1.5f;
        [SerializeField] private SfxCue eatSound;
        [SerializeField] private ItemChannel itemEaten;

        [Header( "Squeezing into a hiding spot" )]
        [Tooltip( "Crouching drops the eyes, which can slide the view off a low vent. Mid-squeeze the spot stays "
            + "picked while it is this much past reach..." )]
        [SerializeField] private float squeezeSlack = 0.5f;
        [Tooltip( "...and within this many degrees of where the player is looking." )]
        [SerializeField] private float squeezeAngle = 40f;

        [Header( "Holding Use" )]
        [Tooltip( "A held Use survives the view slipping off its target this long (a frame hitch, someone walking "
            + "through the line of sight). Looking away for longer cancels it." )]
        [SerializeField] private float useSlip = 0.15f;

        private IInteractable focused;      // something to use
        private IHideSpot focusedSpot;      // somewhere to hide
        private IHideSpot hideSpot;         // where the player is hidden right now
        private bool lookingAtOffLimits;
        private HoldKind holding;
        private float holdTimer;
        private float slipTimer;
        private Vector3 lastHitPoint;
        private Vector3 squeezePoint;
        private IInteractable restingOn;    // the bed the player is lying in
        private string raisedPrompt;
        private readonly System.Collections.Generic.List<IInteractable> candidates = new();
        private EatAction eat;

        public Transform Transform => transform;
        public IItemHolder Items => inventory;
        public bool IsHidden { get; private set; }
        public bool IsLyingDown => controller.IsLying;

        /// <summary>
        /// True while the player is doing something a parent would mind: looking at something off limits from
        /// within reach, carrying contraband, or being out of their room after lights out. Just being around the
        /// house is fine.
        /// </summary>
        public bool IsMisbehaving => lookingAtOffLimits || inventory.FirstContraband() != null || BreakingCurfew;

        /// <summary>Set by the day: past lights out and not in your room.</summary>
        public bool BreakingCurfew { get; set; }
        public IInteractable Focused => focused;

        private void Awake() { eat = new EatAction( this ); }

        private void OnEnable() {
            input.InteractStarted += OnUsePressed;
            input.InteractCanceled += OnUseReleased;
            input.CrouchChanged += OnCrouch;
            controller.GotUp += OnGotUp;
        }

        private void OnDisable() {
            input.InteractStarted -= OnUsePressed;
            input.InteractCanceled -= OnUseReleased;
            input.CrouchChanged -= OnCrouch;
            controller.GotUp -= OnGotUp;
            SetFocus( null, null, true );
        }

        private void Update() {
            Look( out IInteractable use, out IHideSpot spot );
            if ( holding == HoldKind.Hide && spot != focusedSpot && StillFacingSqueeze() ) {
                use = null;
                spot = focusedSpot;
            }
            if ( holding == HoldKind.Use && use != focused ) {
                if ( slipTimer < useSlip ) {
                    use = focused;
                    spot = focusedSpot;
                }
                slipTimer += Time.deltaTime;
            } else {
                slipTimer = 0f;
            }
            SetFocus( use, spot, false );
            // The same thing can change what it offers ("Get up" becomes "Sleep" at bedtime); keep the prompt honest.
            if ( focused != null && focused.Prompt != raisedPrompt ) { RaiseFocus(); }
            if ( holding != HoldKind.None ) { TickHold( Time.deltaTime ); }
        }

        private void Look( out IInteractable use, out IHideSpot spot ) {
            use = null;
            spot = null;
            lookingAtOffLimits = false;

            // Tucked away, the only things in reach are the way out and whatever snack came along.
            if ( IsHidden ) {
                spot = hideSpot;
                use = EatIfCarryingFood();
                return;
            }
            // Lying in bed, the bed is all there is.
            if ( IsLyingDown ) { use = restingOn; return; }

            Transform eye = cam.transform;
            if ( !Physics.Raycast( eye.position, eye.forward, out RaycastHit hit, reach, mask ) ) {
                use = EatIfCarryingFood();
                return;
            }
            lastHitPoint = hit.point;

            // Off-limits places count even where there is nothing to use, like the inside of a cabinet.
            lookingAtOffLimits = hit.collider.GetComponentInParent<OffLimits>() != null;

            // The collider is often on a child (a door's panel), so look up the hierarchy for the script.
            IHideSpot hide = hit.collider.GetComponentInParent<IHideSpot>();
            if ( hide != null ) {
                if ( hide.CanHide( this ) ) { spot = hide; }
                return;
            }

            use = BestUsable( hit.collider ) ?? EatIfCarryingFood();
        }

        // Anything with something to eat in the pockets can be eaten where you stand.
        private IInteractable EatIfCarryingFood() {
            foreach ( ItemData item in inventory.Items ) {
                if ( item.HungerRelief > 0f || item.BoredomRelief > 0f ) {
                    eat.Food = item;
                    return eat;
                }
            }
            return null;
        }

        private void Eat( ItemData food ) {
            if ( !inventory.Remove( food ) ) { return; }
            if ( eatSound != null ) { eatSound.PlayAt( transform.position ); }
            itemEaten.Raise( food );
        }

        /// <summary>"Hold Click: Eat Cookie". Not a thing in the world, so it lives here.</summary>
        private sealed class EatAction : IInteractable {
            private readonly PlayerInteractor owner;
            public ItemData Food;

            public EatAction( PlayerInteractor owner ) { this.owner = owner; }

            public string Prompt => Food != null ? $"Eat {Food.DisplayName}" : string.Empty;
            public float HoldTime => owner.eatTime;
            public bool CanInteract( IInteractor who ) { return Food != null && owner.inventory.Has( Food ); }
            public void Interact( IInteractor who ) { owner.Eat( Food ); }
        }

        // An object can carry more than one interactable (the bed: lie down, or make it). Of the ones usable now,
        // the highest priority wins; on a tie, the one closest to the collider.
        private IInteractable BestUsable( Collider collider ) {
            IInteractable best = null;
            int bestPriority = int.MinValue;
            collider.GetComponentsInParent( false, candidates );
            foreach ( IInteractable candidate in candidates ) {
                if ( !candidate.CanInteract( this ) ) { continue; }
                int priority = candidate is IPriorityInteractable p ? p.Priority : 0;
                if ( priority > bestPriority ) {
                    best = candidate;
                    bestPriority = priority;
                }
            }
            return best;
        }

        // Looking at something new cancels whatever was being held.
        private void SetFocus( IInteractable use, IHideSpot spot, bool force ) {
            if ( !force && use == focused && spot == focusedSpot ) { return; }
            focused = use;
            focusedSpot = spot;
            CancelHold();
            RaiseFocus();
        }

        private void RaiseFocus() {
            FocusInfo info = new FocusInfo();
            raisedPrompt = focused != null ? focused.Prompt : null;
            if ( IsHidden && hideSpot != null && focused != null ) {
                // Hidden with a snack: eating is the click, climbing out moves to crouch only.
                info.HasFocus = true;
                info.Prompt = focused.Prompt;
                info.HoldTime = focused.HoldTime;
                info.Input = PromptInput.Use;
                info.AltPrompt = hideSpot.ExitPrompt;
                info.AltInput = PromptInput.Crouch;
            } else if ( IsHidden && hideSpot != null ) {
                info.HasFocus = true;
                info.Prompt = hideSpot.ExitPrompt;
                info.Input = PromptInput.Crouch;
            } else if ( focusedSpot != null ) {
                info.HasFocus = true;
                info.Prompt = focusedSpot.HidePrompt;
                info.HoldTime = focusedSpot.SqueezeTime;
                info.Input = PromptInput.Crouch;
            } else if ( focused != null ) {
                info.HasFocus = true;
                info.Prompt = focused.Prompt;
                info.HoldTime = focused.HoldTime;
                info.Input = PromptInput.Use;
            }
            focusChanged.Raise( info );
        }

        // Use pressed. Hidden, it climbs out (or eats, with a snack). Instant things happen now; timed things start
        // filling the ring.
        private void OnUsePressed() {
            if ( IsHidden && focused == null ) { ExitHide(); return; }
            if ( focused == null ) { return; }
            if ( focused.HoldTime <= 0f ) { Use( focused ); return; }
            StartHold( HoldKind.Use );
        }

        private void OnUseReleased() {
            if ( holding == HoldKind.Use ) { CancelHold(); }
        }

        // Crouch pressed or released. Only the press edge can start a hide; being crouched already does nothing.
        private void OnCrouch( bool pressed ) {
            if ( !pressed ) {
                if ( holding == HoldKind.Hide ) { CancelHold(); }
                return;
            }
            if ( IsHidden ) { ExitHide(); return; }
            if ( focusedSpot == null ) { return; }
            if ( focusedSpot.SqueezeTime <= 0f ) { EnterHide( focusedSpot ); return; }
            squeezePoint = lastHitPoint;
            StartHold( HoldKind.Hide );
        }

        // Still close to and roughly facing the spot the squeeze started on (walking or turning away cancels).
        private bool StillFacingSqueeze() {
            Transform eye = cam.transform;
            Vector3 toSpot = squeezePoint - eye.position;
            return toSpot.magnitude <= reach + squeezeSlack && Vector3.Angle( eye.forward, toSpot ) <= squeezeAngle;
        }

        private void StartHold( HoldKind kind ) {
            holding = kind;
            holdTimer = 0f;
        }

        private void CancelHold() {
            holding = HoldKind.None;
            holdTimer = 0f;
            interactProgress.Raise( 0f );
        }

        private void TickHold( float dt ) {
            float duration = holding == HoldKind.Hide ? focusedSpot.SqueezeTime : focused.HoldTime;
            holdTimer += dt;
            float progress = duration > 0f ? Mathf.Clamp01( holdTimer / duration ) : 1f;
            interactProgress.Raise( progress );
            if ( progress < 1f ) { return; }

            HoldKind done = holding;
            CancelHold();
            if ( done == HoldKind.Hide ) { EnterHide( focusedSpot ); }
            else { Use( focused ); }
        }

        private void Use( IInteractable target ) {
            target.Interact( this );
            // Using something can change its prompt ("Open" becomes "Close") or remove it (a pickup),
            // so look again and tell the UI what is in front of the player now.
            Refocus();
        }

        private void EnterHide( IHideSpot spot ) {
            hideSpot = spot;
            spot.Enter( this );
            Refocus();
        }

        private void ExitHide() {
            if ( hideSpot != null ) { hideSpot.Exit(); }
        }

        private void Refocus() {
            Look( out IInteractable use, out IHideSpot spot );
            SetFocus( use, spot, true );
        }

        public void LieDown( IInteractable on, Transform eyes, Transform getUp ) {
            ExitHide();
            restingOn = on;
            controller.LieDown( eyes, getUp );
            Refocus();
        }

        public void GetUp() { controller.GetUp(); }

        private void OnGotUp() {
            restingOn = null;
            Refocus();
        }

        /// <summary>Out of any hiding spot and out of bed, standing (before being moved somewhere by the day).</summary>
        public void StandUp() {
            ExitHide();
            controller.GetUp( false );
            CancelHold();
        }

        // Called by a hiding spot on the way in and on the way out (including when it pushes the player out).
        public void SetHidden( bool hidden, Transform spot ) {
            IsHidden = hidden;
            controller.SetHidden( hidden, spot );
            if ( !hidden ) {
                hideSpot = null;
                Refocus();
            }
        }
    }
}
