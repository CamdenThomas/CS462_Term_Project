using System;
using UnityEngine;
using TroUble.Data;
using TroUble.Input;

namespace TroUble.Player {
    /// <summary>
    /// Moves the CharacterController and owns MoveMode. Reads only InputReader.
    /// </summary>
    [RequireComponent( typeof( CharacterController ) )]
    public class PlayerController : MonoBehaviour {
        [SerializeField] private InputReader input;
        [SerializeField] private FirstPersonLook look;
        [SerializeField] private PlayerAnchor anchor;

        [Header( "Speeds (m/s)" )]
        [SerializeField] private float walkSpeed = 2.5f;
        [SerializeField] private float sprintSpeed = 4.5f;
        [SerializeField] private float crouchSpeed = 1.2f;
        [SerializeField] private float gravity = -20f;

        [Header( "Body (m)" )]
        [SerializeField] private float standHeight = 1.2f;
        [SerializeField] private float crouchHeight = 0.8f;
        [SerializeField] private float standEye = 1.1f;
        [SerializeField] private float crouchEye = 0.7f;
        [Tooltip( "Shoulder width: what has to fit through a vent. Grows with the stages (not yet)." )]
        [SerializeField] private float bodyWidth = 0.3f;

        [Header( "Bed" )]
        [Tooltip( "Lying on your back: how far up and down you can look (negative is up)." )]
        [SerializeField] private float lyingPitchMin = -85f;
        [SerializeField] private float lyingPitchMax = 10f;
        [Tooltip( "Seconds the eyes take to rise from the pillow to standing height when you get up." )]
        [SerializeField] private float getUpTime = 0.7f;
        [Tooltip( "Seconds the eyes take to settle into a seat (sitting down at dinner)." )]
        [SerializeField] private float sitDownTime = 0.5f;

        private CharacterController body;
        private Vector2 moveInput;
        private bool sprintHeld;
        private bool crouchHeld;
        private bool crouched;
        private bool hidden;
        private bool lying;
        private bool seated;           // at the dinner table: no walking until PlaceAt stands you up somewhere
        private bool moveReleased;     // lying down, moving only gets you up once the keys were let go first
        private Transform getUpPoint;
        private float verticalSpeed;

        public MoveMode Mode { get; private set; }
        public Vector3 Velocity { get; private set; }
        public bool IsLying => lying;
        public bool IsSeated => seated;
        /// <summary>Shoulder width in metres (what a vent has to fit). Growth will raise it.</summary>
        public float BodyWidth { get => bodyWidth; set => bodyWidth = value; }

        /// <summary>Raised when the player gets out of bed, by moving or by GetUp.</summary>
        public event Action GotUp;

        private void Awake() { body = GetComponent<CharacterController>(); }

        private void OnEnable() {
            input.Move += OnMove;
            input.SprintChanged += OnSprint;
            input.CrouchChanged += OnCrouch;
            anchor.Set( this, GetComponent<PlayerInteractor>(), GetComponent<Inventory>() );
        }

        private void OnDisable() {
            input.Move -= OnMove;
            input.SprintChanged -= OnSprint;
            input.CrouchChanged -= OnCrouch;
            anchor.Clear();
        }

        // Input can arrive at any moment; just remember it. Movement happens once per frame in Update.
        private void OnMove( Vector2 value ) { moveInput = value; }
        private void OnSprint( bool held ) { sprintHeld = held; }
        private void OnCrouch( bool held ) { crouchHeld = held; }

        private void Update() {
            if ( lying ) {
                // Lying still counts as Hidden for footsteps and creaks: the body isn't moving.
                Mode = MoveMode.Hidden;
                if ( moveInput.sqrMagnitude < 0.01f ) { moveReleased = true; }
                else if ( moveReleased ) { GetUp(); }
                return;
            }
            if ( seated ) {
                Mode = MoveMode.Hidden;
                Velocity = Vector3.zero;
                return;
            }
            UpdateMode();
            if ( hidden ) { return; }
            // Still getting up: the eyes are on their way to standing height, so the feet wait.
            if ( look.IsBlending ) { Velocity = Vector3.zero; return; }
            ApplyMovement( Time.deltaTime );
        }

        private void UpdateMode() {
            // Tucked into a hiding spot: no walking and no standing up or crouching until the player climbs out.
            if ( hidden ) { Mode = MoveMode.Hidden; return; }

            if ( crouchHeld ) { Mode = MoveMode.Crouch; }
            else if ( sprintHeld && moveInput.y > 0f ) { Mode = MoveMode.Sprint; }
            else { Mode = MoveMode.Walk; }

            bool crouching = Mode == MoveMode.Crouch;
            if ( crouching != crouched ) {
                crouched = crouching;
                body.height = crouching ? crouchHeight : standHeight;
                body.center = new Vector3( 0f, body.height / 2f, 0f );
                look.SetEyeHeight( crouching ? crouchEye : standEye );
            }
        }

        private void ApplyMovement( float dt ) {
            // Relative to where the player faces, and diagonals no faster than straight lines.
            Vector3 direction = transform.right * moveInput.x + transform.forward * moveInput.y;
            direction = Vector3.ClampMagnitude( direction, 1f );

            float speed = Mode switch {
                MoveMode.Sprint => sprintSpeed,
                MoveMode.Crouch => crouchSpeed,
                MoveMode.Hidden => 0f,
                _ => walkSpeed
            };

            // A small constant push keeps the player stuck to the ramp on the way down instead of bouncing.
            if ( body.isGrounded && verticalSpeed < 0f ) { verticalSpeed = -2f; }
            else { verticalSpeed += gravity * dt; }

            Velocity = direction * speed + Vector3.up * verticalSpeed;
            body.Move( Velocity * dt );
        }

        /// <summary>
        /// Tuck into a hiding spot or climb out of one. Going in, spot is where the eyes go and which way they face.
        /// Coming out, spot is where the feet go.
        /// </summary>
        public void SetHidden( bool hide, Transform spot ) {
            hidden = hide;
            // The body is switched off while hidden, so it can sit inside a vent or a box without bumping anything.
            body.enabled = false;
            float eye = crouched ? crouchEye : standEye;
            transform.position = hide ? spot.position - Vector3.up * eye : spot.position;
            transform.rotation = Quaternion.Euler( 0f, spot.eulerAngles.y, 0f );
            look.ResetPitchRange();
            look.SetPitch( 0f );
            body.enabled = !hide;
            verticalSpeed = 0f;
            Velocity = Vector3.zero;
        }

        /// <summary>
        /// While hidden: only turn this many degrees either side of the way in, and look only this far up and down
        /// (peering out through a grate). Climbing out frees the look again.
        /// </summary>
        public void LimitLook( float yawHalf, float up, float down ) {
            look.SetYawRange( transform.eulerAngles.y, yawHalf );
            look.SetPitchRange( -up, down );
        }

        /// <summary>
        /// Lie down (in bed). Eyes is where the eyes go and which way they look. Moving, or GetUp, stands the
        /// player at getUp.
        /// </summary>
        public void LieDown( Transform eyes, Transform getUp ) {
            lying = true;
            getUpPoint = getUp;
            moveReleased = moveInput.sqrMagnitude < 0.01f;
            body.enabled = false;
            float eye = crouched ? crouchEye : standEye;
            transform.position = eyes.position - Vector3.up * eye;
            transform.rotation = Quaternion.Euler( 0f, eyes.eulerAngles.y, 0f );
            // On your back you look up at the ceiling; you can glance down toward your feet but not into the mattress.
            look.SetPitchRange( lyingPitchMin, lyingPitchMax );
            look.SetPitch( Mathf.DeltaAngle( 0f, eyes.eulerAngles.x ) );
            verticalSpeed = 0f;
            Velocity = Vector3.zero;
        }

        /// <summary>
        /// Sit down at a table: the eyes glide to `eyes`, facing its way. You stay put (looking around is fine) until
        /// PlaceAt stands you up somewhere.
        /// </summary>
        public void SitAt( Transform eyes ) {
            if ( lying || hidden ) { return; }
            Pose from = look.EyePose;
            seated = true;
            body.enabled = false;
            float eye = crouched ? crouchEye : standEye;
            transform.position = eyes.position - Vector3.up * eye;
            transform.rotation = Quaternion.Euler( 0f, eyes.eulerAngles.y, 0f );
            look.ResetPitchRange();
            look.SetPitch( Mathf.DeltaAngle( 0f, eyes.eulerAngles.x ) );
            look.BlendFrom( from, sitDownTime );
            verticalSpeed = 0f;
            Velocity = Vector3.zero;
        }

        /// <summary>
        /// Out of bed, standing beside it. Smooth: the eyes rise from the pillow instead of cutting (off for moves that
        /// happen behind a black card, where nobody would see the glide).
        /// </summary>
        public void GetUp( bool smooth = true ) {
            if ( !lying ) { return; }
            lying = false;
            Pose eyes = look.EyePose;
            PlaceAt( getUpPoint );
            if ( smooth ) { look.BlendFrom( eyes, getUpTime ); }
            GotUp?.Invoke();
        }

        /// <summary>Stand the player at a spot, facing the way it faces.</summary>
        public void PlaceAt( Transform spot ) {
            seated = false;
            body.enabled = false;
            transform.position = spot.position;
            transform.rotation = Quaternion.Euler( 0f, spot.eulerAngles.y, 0f );
            look.ResetPitchRange();
            look.SetPitch( 0f );
            body.enabled = !hidden && !lying;
            verticalSpeed = 0f;
            Velocity = Vector3.zero;
        }

        /// <summary>Move the player instantly. CharacterController ignores plain position changes while enabled.</summary>
        public void Teleport( Vector3 position ) {
            body.enabled = false;
            transform.position = position;
            body.enabled = true;
        }
    }
}
