using UnityEngine;
using TroUble.Data;
using TroUble.Events;
using TroUble.Input;
using TroUble.Interaction;

namespace TroUble.Player {
    /// <summary>
    /// Finds what the player is looking at. Use (click) works things: doors, cabinets, pickups, switches.
    /// Crouch works hiding spots, but only a fresh crouch press made while looking at the spot, so walking
    /// past a vent while already crouched never pulls you in. The thing in your hand has its own keys: hold Eat (F)
    /// to eat it (or a snack from a pocket), Pocket (Q) puts it away or takes the last thing back out, Drop (G) puts
    /// it down in front of you. Only what's in your hand can be seen. Talks to the UI only through channels.
    /// </summary>
    public class PlayerInteractor : MonoBehaviour, IInteractor {
        private enum HoldKind { None, Use, Hide, Eat }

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
        [Tooltip( "Where dropped things can land: floors, furniture, walls (to stop at)." )]
        [SerializeField] private LayerMask dropMask = 1;
        [SerializeField] private SfxCue dropSound;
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
        private IHoldFeedback holdFeedback;
        private float holdTimer;
        private float slipTimer;
        private Vector3 lastHitPoint;
        private Vector3 squeezePoint;
        private IInteractable restingOn;    // the bed the player is lying in
        private string raisedPrompt;
        private readonly System.Collections.Generic.List<IInteractable> candidates = new();
        private ItemData eating;

        public Transform Transform => transform;
        public IItemHolder Items => inventory;
        public bool IsHidden { get; private set; }
        public bool IsLyingDown => controller.IsLying;
        public float BodyWidth => controller.BodyWidth;
        public void LimitLook( float yawHalf, float up, float down ) { controller.LimitLook( yawHalf, up, down ); }

        /// <summary>
        /// True while the player is doing something a parent would mind: looking at something off limits from
        /// within reach, holding contraband where it can be seen, or being out of their room after lights out.
        /// Just being around the house is fine, and a cookie in a pocket is invisible.
        /// </summary>
        public bool IsMisbehaving => lookingAtOffLimits || inventory.VisibleContraband() != null || BreakingCurfew;

        /// <summary>Set by the day: past lights out and not in your room.</summary>
        public bool BreakingCurfew { get; set; }
        public IInteractable Focused => focused;

        private void OnEnable() {
            // In a build the InputReader loads with the main menu, and its actions end up switched off by the
            // time the house loads (the editor hides this: it rebuilds them on every Play). The player being here
            // means gameplay is on, so make sure its keys are listening.
            input.EnableGameplay();
            input.InteractStarted += OnUsePressed;
            input.InteractCanceled += OnUseReleased;
            input.CrouchChanged += OnCrouch;
            input.EatStarted += OnEatPressed;
            input.EatCanceled += OnEatReleased;
            input.PocketPressed += OnPocket;
            input.DropPressed += OnDrop;
            controller.GotUp += OnGotUp;
        }

        private void OnDisable() {
            if ( holding != HoldKind.None ) { CancelHold(); }   // frozen behind a card mid-hold: let go
            input.InteractStarted -= OnUsePressed;
            input.InteractCanceled -= OnUseReleased;
            input.CrouchChanged -= OnCrouch;
            input.EatStarted -= OnEatPressed;
            input.EatCanceled -= OnEatReleased;
            input.PocketPressed -= OnPocket;
            input.DropPressed -= OnDrop;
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

            // Tucked away, the only thing in reach is the way out.
            if ( IsHidden ) {
                spot = hideSpot;
                return;
            }
            // Lying in bed, the bed is all there is.
            if ( IsLyingDown ) { use = restingOn; return; }

            Transform eye = cam.transform;
            if ( !Physics.Raycast( eye.position, eye.forward, out RaycastHit hit, reach, mask ) ) { return; }
            lastHitPoint = hit.point;

            // Off-limits places count even where there is nothing to use, like the inside of a cabinet.
            lookingAtOffLimits = hit.collider.GetComponentInParent<OffLimits>() != null;

            // The collider is often on a child (a door's panel), so look up the hierarchy for the script.
            IHideSpot hide = hit.collider.GetComponentInParent<IHideSpot>();
            if ( hide != null ) {
                if ( hide.CanHide( this ) ) { spot = hide; }
                return;
            }

            use = BestUsable( hit.collider );
        }

        // ---- The thing in your hand ----

        private static bool IsFood( ItemData item ) => item != null && ( item.HungerRelief > 0f || item.BoredomRelief > 0f );

        /// <summary>What Eat would eat now: the food in your hand, else the last snack in a pocket.</summary>
        public ItemData FoodToEat() {
            if ( IsFood( inventory.Held ) ) { return inventory.Held; }
            for ( int i = inventory.Pockets.Count - 1; i >= 0; i-- ) {
                if ( IsFood( inventory.Pockets[i] ) ) { return inventory.Pockets[i]; }
            }
            return null;
        }

        private void OnEatPressed() {
            if ( IsLyingDown ) { return; }
            ItemData food = FoodToEat();
            if ( food == null ) {
                inventory.Say( inventory.Held != null ? $"You can't eat the {inventory.Held.DisplayName.ToLower()}" : "Nothing to eat" );
                return;
            }
            eating = food;
            StartHold( HoldKind.Eat );
        }

        private void OnEatReleased() {
            if ( holding == HoldKind.Eat ) { CancelHold(); }
        }

        private void Eat( ItemData food ) {
            if ( !inventory.Remove( food ) ) { return; }
            if ( eatSound != null ) { eatSound.PlayAt( transform.position ); }
            itemEaten.Raise( food );
            Refocus();
        }

        // Hand to pocket, or with an empty hand, the last thing pocketed back out.
        private void OnPocket() {
            if ( IsLyingDown ) { return; }
            if ( inventory.Held != null ) { inventory.Pocket(); }
            else if ( !inventory.TakeFromPocket() ) { inventory.Say( "Your pockets are empty" ); }
            Refocus();
        }

        private void OnDrop() {
            if ( inventory.Held == null ) { inventory.Say( "Nothing in your hand" ); return; }
            if ( IsHidden || IsLyingDown ) { inventory.Say( "Not here" ); return; }
            if ( !DropPoint( out Vector3 point ) ) { inventory.Say( "No room to put it down" ); return; }
            ItemData item = inventory.TakeOutOfHand( out ItemPickup source );
            if ( source == null ) {
                inventory.Add( item );
                inventory.Say( $"You can't put the {item.DisplayName.ToLower()} down" );
                return;
            }
            Quaternion facing = Quaternion.Euler( 0f, cam.transform.eulerAngles.y, 0f );
            source.DropAt( point + Vector3.up * BottomOffset( source.transform, facing ), facing );
            if ( dropSound != null ) { dropSound.PlayAt( point ); }
            Refocus();
        }

        /// <summary>Where Drop would put things: the surface in front of you (stopping short of walls), or the floor.</summary>
        public bool DropPoint( out Vector3 point ) {
            Transform eye = cam.transform;
            Vector3 flat = Vector3.ProjectOnPlane( eye.forward, Vector3.up );
            if ( flat.sqrMagnitude < 0.01f ) { flat = transform.forward; }
            Vector3 aim = eye.forward;
            Vector3 from = eye.position;
            // Aim where you look, but never farther than arm's reach.
            if ( Physics.Raycast( from, aim, out RaycastHit hit, reach, dropMask, QueryTriggerInteraction.Ignore ) ) {
                point = hit.point + hit.normal * 0.12f;
            } else {
                point = from + aim * Mathf.Min( reach, 0.9f );
            }
            // Then let it fall onto whatever is below.
            if ( Physics.Raycast( point + Vector3.up * 0.05f, Vector3.down, out RaycastHit below, 3f, dropMask, QueryTriggerInteraction.Ignore ) ) {
                point = below.point;
                return true;
            }
            point = default;
            return false;
        }

        // How far above its root the item's lowest point is when standing upright, so it sits on the surface.
        private static float BottomOffset( Transform item, Quaternion facing ) {
            float lowest = float.MaxValue;
            Matrix4x4 rootToWorld = Matrix4x4.TRS( Vector3.zero, facing, item.lossyScale );
            foreach ( MeshFilter f in item.GetComponentsInChildren<MeshFilter>( true ) ) {
                if ( f.sharedMesh == null ) { continue; }
                Matrix4x4 m = rootToWorld * item.worldToLocalMatrix * f.transform.localToWorldMatrix;
                Bounds b = f.sharedMesh.bounds;
                for ( int i = 0; i < 8; i++ ) {
                    Vector3 c = new( ( i & 1 ) == 0 ? b.min.x : b.max.x, ( i & 2 ) == 0 ? b.min.y : b.max.y, ( i & 4 ) == 0 ? b.min.z : b.max.z );
                    lowest = Mathf.Min( lowest, m.MultiplyPoint3x4( c ).y );
                }
            }
            return lowest == float.MaxValue ? 0f : -lowest + 0.002f;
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

        // Looking at something new cancels whatever was being held (but you can look around while you eat).
        private void SetFocus( IInteractable use, IHideSpot spot, bool force ) {
            if ( !force && use == focused && spot == focusedSpot ) { return; }
            focused = use;
            focusedSpot = spot;
            if ( holding != HoldKind.Eat ) { CancelHold(); }
            RaiseFocus();
        }

        private void RaiseFocus() {
            FocusInfo info = new FocusInfo();
            raisedPrompt = focused != null ? focused.Prompt : null;
            if ( IsHidden && hideSpot != null ) {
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
            if ( kind == HoldKind.Use && focused is IHoldFeedback fb ) {
                holdFeedback = fb;
                fb.HoldStarted( this );
            }
        }

        private void CancelHold( bool finished = false ) {
            holding = HoldKind.None;
            holdTimer = 0f;
            interactProgress.Raise( 0f );
            if ( holdFeedback != null ) {
                IHoldFeedback fb = holdFeedback;
                holdFeedback = null;
                fb.HoldStopped( this, finished );
            }
        }

        private void TickHold( float dt ) {
            if ( holding == HoldKind.Eat && !inventory.Has( eating ) ) { CancelHold(); return; }
            float duration = holding switch {
                HoldKind.Hide => focusedSpot.SqueezeTime,
                HoldKind.Eat => eatTime,
                _ => focused.HoldTime
            };
            holdTimer += dt;
            float progress = duration > 0f ? Mathf.Clamp01( holdTimer / duration ) : 1f;
            interactProgress.Raise( progress );
            if ( progress < 1f ) { return; }

            HoldKind done = holding;
            CancelHold( true );
            if ( done == HoldKind.Hide ) { EnterHide( focusedSpot ); }
            else if ( done == HoldKind.Eat ) { Eat( eating ); }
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

        /// <summary>Sit down at the dinner table (eyes at `eyes`): no walking until the day stands you up.</summary>
        public void SitAt( Transform eyes ) {
            ExitHide();
            CancelHold();
            controller.SitAt( eyes );
            Refocus();
        }

        public bool IsSeated => controller.IsSeated;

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
