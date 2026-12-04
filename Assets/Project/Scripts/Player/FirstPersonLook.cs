using UnityEngine;
using TroUble.Input;

namespace TroUble.Player {
    /// <summary>
    /// Mouse look with a pitch clamp. Sits on the Player: turning left and right rotates the whole body,
    /// looking up and down tilts only the camera pivot. Eye height rises each stage, so the house shrinks
    /// as the player grows. The pitch range can be narrowed for a while (lying on your back you can't look
    /// down through the mattress), and the eyes can glide from one pose to the next (getting out of bed)
    /// instead of cutting.
    /// </summary>
    public class FirstPersonLook : MonoBehaviour {
        [SerializeField] private InputReader input;
        [SerializeField] private Transform pivot;
        [SerializeField] private float sensitivity = 0.1f;
        [SerializeField] private float pitchLimit = 80f;

        private float pitch = 0f;
        private float minPitch, maxPitch;
        private float yawCenter, yawHalf;      // yawHalf 0 = turn freely

        // A glide: from a world pose to wherever the pivot normally sits, over blendTime seconds.
        private Vector3 blendFromPosition;
        private Quaternion blendFromRotation;
        private float blendTime;
        private float blend = 1f;
        private Vector3 restLocalPosition;     // where the pivot sits on the body (eye height)

        /// <summary>The eyes are still gliding to their place: the player can't look around or walk yet.</summary>
        public bool IsBlending => blend < 1f;

        private void Awake() {
            restLocalPosition = pivot.localPosition;
            ResetPitchRange();
        }

        private void OnEnable() { input.Look += OnLook; Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
        private void OnDisable() { input.Look -= OnLook; Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }

        // Mouse delta is already "how far it moved this frame", so no Time.deltaTime here.
        private void OnLook( Vector2 lookInput ) {
            if ( IsBlending ) { return; }
            float mouseX = lookInput.x * sensitivity;
            float mouseY = lookInput.y * sensitivity;
            pitch -= mouseY;
            pitch = Mathf.Clamp( pitch, minPitch, maxPitch );
            pivot.localRotation = Quaternion.Euler( pitch, 0f, 0f );
            if ( yawHalf <= 0f ) {
                transform.Rotate( Vector3.up * mouseX );
                return;
            }
            float off = Mathf.Clamp( Mathf.DeltaAngle( yawCenter, transform.eulerAngles.y ) + mouseX, -yawHalf, yawHalf );
            transform.rotation = Quaternion.Euler( 0f, yawCenter + off, 0f );
        }

        // After everything else has moved the body this frame, ease the eyes from where they were toward their place.
        private void LateUpdate() {
            if ( !IsBlending ) { return; }
            blend = Mathf.MoveTowards( blend, 1f, Time.deltaTime / blendTime );
            Vector3 restPosition = pivot.parent.TransformPoint( restLocalPosition );
            Quaternion restRotation = pivot.parent.rotation * Quaternion.Euler( pitch, 0f, 0f );
            float t = Mathf.SmoothStep( 0f, 1f, blend );
            pivot.SetPositionAndRotation( Vector3.Lerp( blendFromPosition, restPosition, t ),
                                          Quaternion.Slerp( blendFromRotation, restRotation, t ) );
            if ( !IsBlending ) { ApplyRest(); }
        }

        private void ApplyRest() {
            pivot.localPosition = restLocalPosition;
            pivot.localRotation = Quaternion.Euler( pitch, 0f, 0f );
        }

        public void SetEyeHeight( float height ) {
            restLocalPosition = new Vector3( 0f, height, 0f );
            if ( !IsBlending ) { pivot.localPosition = restLocalPosition; }
        }

        /// <summary>Look up or down by this many degrees right away (0 is level, negative is up). Ends any glide.</summary>
        public void SetPitch( float degrees ) {
            blend = 1f;
            pitch = Mathf.Clamp( degrees, minPitch, maxPitch );
            ApplyRest();
        }

        /// <summary>Only allow looking between these pitches (negative is up) until ResetPitchRange.</summary>
        public void SetPitchRange( float min, float max ) {
            minPitch = Mathf.Max( min, -89f );
            maxPitch = Mathf.Min( max, 89f );
            pitch = Mathf.Clamp( pitch, minPitch, maxPitch );
        }

        /// <summary>Only allow turning this many degrees either side of center (peering out of a vent) until ResetPitchRange.</summary>
        public void SetYawRange( float center, float halfAngle ) {
            yawCenter = center;
            yawHalf = Mathf.Max( 0f, halfAngle );
        }

        /// <summary>Look anywhere again: the full pitch range, and turning is free.</summary>
        public void ResetPitchRange() {
            minPitch = -pitchLimit;
            maxPitch = pitchLimit;
            yawHalf = 0f;
        }

        /// <summary>Where the eyes are right now, in the world.</summary>
        public Pose EyePose => new( pivot.position, pivot.rotation );

        /// <summary>
        /// Call right after moving the body somewhere new: the eyes start at from and glide to their normal place over
        /// the given seconds (getting out of bed rises from the pillow instead of cutting to standing).
        /// </summary>
        public void BlendFrom( Pose from, float seconds ) {
            if ( seconds <= 0f ) { return; }
            blendFromPosition = from.position;
            blendFromRotation = from.rotation;
            blendTime = seconds;
            blend = 0f;
            pivot.SetPositionAndRotation( from.position, from.rotation );
        }
    }
}
